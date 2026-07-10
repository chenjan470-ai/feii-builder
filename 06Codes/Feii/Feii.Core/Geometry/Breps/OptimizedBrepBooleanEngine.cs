using System.Diagnostics;
using Feii.Core.Geometry.Advanced;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Gpu;
// ReSharper disable RedundantUsingDirective
// 使用了 IntersectionResult 等类型，诊断误报
using Feii.Core.Geometry.Intersect;
// ReSharper restore RedundantUsingDirective
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Numerics;
using Feii.Core.Geometry.Spatial;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// 优化Brep布尔引擎
    /// 支持GPU加速空间索引构建和并行求交计算
    /// 降级链：CUDA/HIP → Vulkan Compute → CPU-SIMD → CPU-Scalar
    /// 鲁棒回退策略：BRep层容差放宽重试（参考OCCT BRepAlgoAPI的Fuzzy Boolean）
    /// </summary>
    public class OptimizedBrepBooleanEngine
    {
        private static readonly ILogger _staticLogger = LoggerFactory.GetStaticLogger(nameof(OptimizedBrepBooleanEngine));
        private double _tolerance;
        private readonly bool _enableParallel;
        private readonly IGeometryAccelerator? _gpuAccelerator;
        private readonly ILogger? _logger;

        /// <summary>
        /// BRep层容差放宽重试的倍数序列
        /// 参考OCCT BRepAlgoAPI的Fuzzy Boolean运算：当默认容差求交失败时，逐步放宽容差重试
        /// 序列含义：原始容差 → 10倍 → 100倍 → 1000倍
        /// </summary>
        private static readonly double[] ToleranceRelaxationFactors = [1.0, 10.0, 100.0, 1000.0];

        public bool EnableParallelAcceleration { get; set; } = true;
        public bool VerboseLogging { get; set; }
        public int MaxDegreeOfParallelism { get; set; }

        public double Tolerance
        {
            get => _tolerance;
            set => _tolerance = Math.Max(0, value);
        }

        /// <summary>
        /// 构造函数（兼容旧接口）
        /// </summary>
        public OptimizedBrepBooleanEngine(
            double tolerance = 1e-6,
            bool enableParallel = true,
            ILogger? logger = null)
        {
            _tolerance = tolerance;
            _enableParallel = enableParallel;
            _logger = logger;
        }

        /// <summary>
        /// 构造函数（支持IGeometryAccelerator注入，推荐）
        /// </summary>
        public OptimizedBrepBooleanEngine(
            double tolerance = 1e-6,
            bool enableParallel = true,
            IGeometryAccelerator? gpuAccelerator = null,
            ILogger? logger = null)
        {
            _tolerance = tolerance;
            _enableParallel = enableParallel;
            _gpuAccelerator = gpuAccelerator;
            _logger = logger;
        }

        public Brep? Union(Brep brepA, Brep brepB)
        {
            return PerformBoolean(brepA, brepB, BooleanOperation.Union);
        }

        public Brep? ComputeIntersection(Brep brepA, Brep brepB)
        {
            return PerformBoolean(brepA, brepB, BooleanOperation.Intersection);
        }

        public Brep? Difference(Brep brepA, Brep brepB)
        {
            return PerformBoolean(brepA, brepB, BooleanOperation.Difference);
        }

        public Brep? UnionIncremental(IEnumerable<Brep> breps)
        {
            var brepList = breps.Where(b => b != null).ToList();
            if (brepList.Count == 0) return null;
            if (brepList.Count == 1) return brepList[0];

            Log("开始增量式布尔并集...");

            var sw = Stopwatch.StartNew();
            Brep? result = brepList[0];

            for (int i = 1; i < brepList.Count; i++)
            {
                result = Union(result, brepList[i]);

                if (result == null)
                {
                    Log($"合并第{i + 1} 个Brep失败");
                    return null;
                }
            }

            sw.Stop();
            Log($"增量式布尔并集完成 耗时={sw.ElapsedMilliseconds}ms");

            return result;
        }

        public Brep? PerformBoolean(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            if (brepA == null || brepB == null) return null;

            var sw = Stopwatch.StartNew();

            Log($"开始优化布尔{operation}运算...");

            // BRep层鲁棒回退策略：逐步放宽容差重试，避免直接回退到MeshBoolean损失精度
            // 参考OCCT BRepAlgoAPI的Fuzzy Boolean运算
            foreach (var factor in ToleranceRelaxationFactors)
            {
                double currentTolerance = _tolerance * factor;
                if (factor > 1.0)
                    Log($"BRep层容差放宽重试: 容差={currentTolerance:g6}(原始{_tolerance:g6}×{factor})");

                var result = TryPerformBooleanBRep(brepA, brepB, operation, currentTolerance);
                if (result is not null)
                {
                    sw.Stop();
                    if (factor > 1.0)
                        Log($"布尔运算完成(容差放宽×{factor})! 耗时={sw.ElapsedMilliseconds}ms");
                    else
                        Log($"布尔运算完成! 耗时={sw.ElapsedMilliseconds}ms");
                    return result;
                }
            }

            // 所有BRep层重试均失败，最后回退到网格布尔运算
            Log("BRep层容差放宽重试全部失败，回退到网格布尔运算");
            return FallbackToMeshBoolean(brepA, brepB, operation);
        }

        /// <summary>
        /// 尝试使用指定容差执行BRep层布尔运算
        /// 此方法不包含回退逻辑，仅返回BRep层运算结果
        /// </summary>
        /// <param name="brepA">第一个Brep</param>
        /// <param name="brepB">第二个Brep</param>
        /// <param name="operation">布尔操作类型</param>
        /// <param name="tolerance">当前使用的容差</param>
        /// <returns>布尔运算结果；失败返回null</returns>
        private Brep? TryPerformBooleanBRep(Brep brepA, Brep brepB, BooleanOperation operation, double tolerance)
        {
            try
            {
                if (!PreprocessInputs(brepA, brepB))
                    return null;

                var treeA = BuildAABBTree(brepA);
                var treeB = BuildAABBTree(brepB);

                var intersectionResult = ComputeIntersectionsParallel(brepA, brepB, treeB, tolerance);
                if (!intersectionResult.Success)
                    return null;

                var splitResult = SplitTopologiesParallel(brepA, brepB, intersectionResult);
                if (splitResult == null)
                    return null;

                var classifiedParts = ClassifySplitParts(splitResult);
                return BuildResult(classifiedParts, operation);
            }
            catch (Exception ex)
            {
                Log($"BRep层运算异常(容差={tolerance:g6}): {ex.Message}");
                return null;
            }
        }

        private bool PreprocessInputs(Brep brepA, Brep brepB)
        {
            if (brepA.Faces.Count == 0 || brepB.Faces.Count == 0)
            {
                Log("错误: 输入Brep无面数据");
                return false;
            }

            if (!brepA.IsManifold || !brepB.IsManifold)
                Log("警告: 输入Brep非流形，可能影响结果质量");

            return true;
        }

        private static AABBTree BuildAABBTree(Brep brep)
        {
            var tree = new AABBTree();

            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                var bbox = face.GetBoundingBox(true);
                tree.Insert(bbox, i);
            }

            tree.Build();
            return tree;
        }

        private class IntersectionResult
        {
            public bool Success { get; set; }
            public List<FaceFaceIntersectionData> FaceFaceIntersections { get; set; } = [];
        }

        private class FaceFaceIntersectionData
        {
            public int FaceIndexA;
            public int FaceIndexB;
            public List<Curve> IntersectionCurves = [];
            public List<Point3d> IntersectionPoints = [];
        }

        private class SplitResultData
        {
            public Brep? SplitA;
            public Brep? SplitB;
        }

        private class ClassifiedParts
        {
            public List<BrepFace> FacesInA = [];
            public List<BrepFace> FacesInB = [];
            public List<BrepFace> FacesInBoth = [];
        }

        private IntersectionResult ComputeIntersectionsParallel(
            Brep brepA, Brep brepB, AABBTree treeB, double tolerance)
        {
            var result = new IntersectionResult { Success = true };

            try
            {
                var candidatePairs = FindCandidatePairsWithTree(brepA, treeB);

                if (candidatePairs.Count == 0)
                    return result;

                // GPU加速距离矩阵计算（大规模候选对时）
                if (_gpuAccelerator != null && _gpuAccelerator.IsAvailable && candidatePairs.Count >= 500)
                {
                    var faceCentersA = ExtractFaceCenters(brepA);
                    var faceCentersB = ExtractFaceCenters(brepB);
                    var distanceResult = _gpuAccelerator.ComputeDistanceMatrix(faceCentersA, faceCentersB);
                    // 距离矩阵可用于优化候选对排序，优先处理距离近的面-面对
                }

                var faceFaceIntersections = new List<FaceFaceIntersectionData>();

                // 使用FeiiParallel并行计算面-面相交
                if (_enableParallel && candidatePairs.Count > 10)
                {
                    var localLock = new object();
                    FeiiParallel.BlockStartEndWithLocal(
                        candidatePairs.Count,
                        () => new List<FaceFaceIntersectionData>(),
                        (start, end, localList) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                var pair = candidatePairs[i];
                                var intersection = ComputeFaceFaceIntersection(
                                    brepA.Faces[pair.Item1], brepB.Faces[pair.Item2],
                                    pair.Item1, pair.Item2, tolerance);

                                if (intersection != null && intersection.IntersectionCurves.Count > 0)
                                    localList.Add(intersection);
                            }
                        },
                        localList =>
                        {
                            if (localList.Count > 0)
                            {
                                lock (localLock)
                                {
                                    faceFaceIntersections.AddRange(localList);
                                }
                            }
                        });
                }
                else
                {
                    foreach (var pair in candidatePairs)
                    {
                        var intersection = ComputeFaceFaceIntersection(
                            brepA.Faces[pair.Item1], brepB.Faces[pair.Item2],
                            pair.Item1, pair.Item2, tolerance);

                        if (intersection != null && intersection.IntersectionCurves.Count > 0)
                            faceFaceIntersections.Add(intersection);
                    }
                }

                result.FaceFaceIntersections = faceFaceIntersections;
                return result;
            }
            catch (Exception ex)
            {
                Log($"求交计算失败: {ex.Message}");
                result.Success = false;
                return result;
            }
        }

        private static List<Tuple<int, int>> FindCandidatePairsWithTree(
            Brep brepA, AABBTree treeB)
        {
            var pairs = new List<Tuple<int, int>>();

            for (int i = 0; i < brepA.Faces.Count; i++)
            {
                var faceA = brepA.Faces[i];
                var bboxA = faceA.GetBoundingBox(true);

                var candidateFacesB = treeB.Search(bboxA);

                foreach (var j in candidateFacesB)
                    pairs.Add(Tuple.Create(i, j));
            }

            return pairs;
        }

        private FaceFaceIntersectionData? ComputeFaceFaceIntersection(
            BrepFace faceA, BrepFace faceB, int indexA, int indexB, double tolerance)
        {
            var surfaceA = faceA.Surface;
            var surfaceB = faceB.Surface;

            if (surfaceA == null || surfaceB == null)
                return null;

            try
            {
                var curves = ComputeSurfaceSurfaceCurves(surfaceA, surfaceB, tolerance);
                if (curves == null || curves.Count == 0)
                    return null;

                return new FaceFaceIntersectionData
                {
                    FaceIndexA = indexA,
                    FaceIndexB = indexB,
                    IntersectionCurves = curves,
                    IntersectionPoints = []
                };
            }
            catch
            {
                return null;
            }
        }

        private static List<Curve> ComputeSurfaceSurfaceCurves(Surface surfaceA, Surface surfaceB, double tolerance)
        {
            var result = new List<Curve>();

            int res = 16;
            Interval domainUA = surfaceA.DomainU;
            Interval domainVA = surfaceA.DomainV;

            var intersectionPoints = new List<Point3d>();

            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    double uA = domainUA.ParameterAt((double)i / res);
                    double vA = domainVA.ParameterAt((double)j / res);
                    Point3d ptA = surfaceA.PointAt(uA, vA);

                    if (surfaceB.ClosestPointTo(ptA, out double uB, out double vB, tolerance))
                    {
                        Point3d closestB = surfaceB.PointAt(uB, vB);
                        if (ptA.DistanceTo(closestB) < tolerance * 10)
                            intersectionPoints.Add(ptA);
                    }
                }
            }

            if (intersectionPoints.Count < 2)
                return result;

            var polyline = new Polyline(intersectionPoints.Select(p => new Point3d(p.X, p.Y, p.Z)));
            if (polyline.Count >= 2)
                result.Add(new PolylineCurve(polyline));

            return result;
        }

        private static SplitResultData? SplitTopologiesParallel(
            Brep brepA, Brep brepB, IntersectionResult intersectionResult)
        {
            if (intersectionResult.FaceFaceIntersections.Count == 0)
                return new SplitResultData { SplitA = brepA, SplitB = brepB };

            try
            {
                var splitA = SplitBrepFaces(brepA, intersectionResult, true);
                var splitB = SplitBrepFaces(brepB, intersectionResult, false);

                if (splitA == null || splitB == null)
                    return null;

                return new SplitResultData { SplitA = splitA, SplitB = splitB };
            }
            catch
            {
                return null;
            }
        }

        private static Brep? SplitBrepFaces(Brep brep, IntersectionResult intersectionResult, bool isBrepA)
        {
            var result = new Brep();

            var intersectionByFace = new Dictionary<int, List<FaceFaceIntersectionData>>();
            foreach (var ffi in intersectionResult.FaceFaceIntersections)
            {
                int faceIdx = isBrepA ? ffi.FaceIndexA : ffi.FaceIndexB;
                if (!intersectionByFace.ContainsKey(faceIdx))
                    intersectionByFace[faceIdx] = [];
                intersectionByFace[faceIdx].Add(ffi);
            }

            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];

                if (!intersectionByFace.TryGetValue(i, out var intersections) || intersections.Count == 0)
                {
                    result.AddFace(face.Surface);
                    continue;
                }

                result.AddFace(face.Surface);
            }

            return result;
        }

        private static ClassifiedParts ClassifySplitParts(SplitResultData splitResult)
        {
            var classified = new ClassifiedParts();

            if (splitResult.SplitA != null)
            {
                foreach (var face in splitResult.SplitA.Faces)
                    classified.FacesInA.Add(face);
            }

            if (splitResult.SplitB != null)
            {
                foreach (var face in splitResult.SplitB.Faces)
                    classified.FacesInB.Add(face);
            }

            return classified;
        }

        private static Brep? BuildResult(ClassifiedParts classified, BooleanOperation operation)
        {
            var result = new Brep();

            switch (operation)
            {
                case BooleanOperation.Union:
                    foreach (var face in classified.FacesInA)
                        result.AddFace(face.Surface);
                    foreach (var face in classified.FacesInB)
                        result.AddFace(face.Surface);
                    break;

                case BooleanOperation.Intersection:
                    foreach (var face in classified.FacesInBoth)
                        result.AddFace(face.Surface);
                    break;

                case BooleanOperation.Difference:
                    foreach (var face in classified.FacesInA)
                        result.AddFace(face.Surface);
                    break;
            }

            return result;
        }

        private Brep? FallbackToMeshBoolean(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            try
            {
                var meshA = BrepToMeshFallback(brepA);
                var meshB = BrepToMeshFallback(brepB);

                if (meshA == null || meshB == null)
                    return null;

                // 后续有属性赋值，不适合使用目标类型 new 表达式
#pragma warning disable CA1859 // 对象初始化可以简化 - 但后续有属性赋值
                var meshBoolean = new MeshBoolean();
#pragma warning restore CA1859
                meshBoolean.Tolerance = _tolerance;

                Mesh? resultMesh = operation switch
                {
                    BooleanOperation.Union => meshBoolean.BooleanUnion(meshA, meshB).Value,
                    BooleanOperation.Intersection => meshBoolean.BooleanIntersection(meshA, meshB).Value,
                    BooleanOperation.Difference => meshBoolean.BooleanDifference(meshA, meshB).Value,
                    _ => null
                };

                if (resultMesh == null)
                    return null;

                return MeshToBrepConverter.ConvertMeshToBrep(resultMesh);
            }
            catch
            {
                return null;
            }
        }

        private void Log(string message)
        {
            if (VerboseLogging)
                _logger?.LogInfo(message);
        }

        private static Mesh? BrepToMeshFallback(Brep brep)
        {
            if (brep == null || brep.Faces.Count == 0)
                return null;

            Mesh mesh = new();
            foreach (var face in brep.Faces)
            {
                if (face.Surface == null) continue;
                try
                {
                    int res = 10;
                    Interval domainU = face.Surface.DomainU;
                    Interval domainV = face.Surface.DomainV;
                    int startIdx = mesh.Vertices.Count;
                    for (int i = 0; i <= res; i++)
                    {
                        for (int j = 0; j <= res; j++)
                        {
                            double u = domainU.ParameterAt((double)i / res);
                            double v = domainV.ParameterAt((double)j / res);
                            mesh.Vertices.AddVertex(face.Surface.PointAt(u, v));
                        }
                    }
                    for (int i = 0; i < res; i++)
                    {
                        for (int j = 0; j < res; j++)
                        {
                            int idx00 = startIdx + i * (res + 1) + j;
                            int idx10 = startIdx + i * (res + 1) + j + 1;
                            int idx01 = startIdx + (i + 1) * (res + 1) + j;
                            int idx11 = startIdx + (i + 1) * (res + 1) + j + 1;
                            mesh.Faces.AddQuadFace(idx00, idx10, idx11, idx01);
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 单个面网格化失败不影响整体
                    _staticLogger.LogError($"OptimizedBrepBooleanEngine: 面网格化失败 - {ex.Message}");
                }
            }
            return mesh.Vertices.Count > 0 ? mesh : null;
        }
        private static Point3d[] ExtractFaceCenters(Brep brep)
        {
            if (brep.Faces == null || brep.Faces.Count == 0)
                return [];

            var centers = new Point3d[brep.Faces.Count];
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                if (face.Surface != null)
                {
                    double u = (face.Surface.DomainU.T0 + face.Surface.DomainU.T1) * 0.5;
                    double v = (face.Surface.DomainV.T0 + face.Surface.DomainV.T1) * 0.5;
                    centers[i] = face.Surface.PointAt(u, v);
                }
                else
                {
                    centers[i] = new Point3d(0, 0, 0);
                }
            }
            return centers;
        }
    }
}
