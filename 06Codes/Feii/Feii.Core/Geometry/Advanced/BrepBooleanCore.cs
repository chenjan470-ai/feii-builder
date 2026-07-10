using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Logging;

#pragma warning disable CS8603 // 可能返回null引用 - 布尔运算失败时返回null是设计意图
#pragma warning disable CS8604 // 可能传入null引用 - 参数已验证
#pragma warning disable CS8600 // 将null转换为不可为null类型 - 返回null表示运算失败

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep布尔运算核心实现
    /// 位于Advanced命名空间，提供完整的布尔运算算法
    /// 包含：AutoFuzzy自动容差、网格回退、多策略面分类、完整拓扑复制
    /// </summary>
    internal class BrepBooleanCore
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(BrepBooleanCore));
        private double _tolerance = 1e-6;
        private readonly BrepIntersectionCalculator _intersectionCalculator;
        private readonly BrepSplitter _splitter;
        private readonly MeshBoolean _meshBoolean;
        private BooleanOperationOptions _options;

        public BrepBooleanCore()
        {
            _intersectionCalculator = new BrepIntersectionCalculator();
            _splitter = new BrepSplitter();
            _meshBoolean = new MeshBoolean();
            _options = BooleanOperationOptions.Default;
        }

        public double Tolerance
        {
            get => _tolerance;
            set
            {
                _tolerance = value;
                _intersectionCalculator.Tolerance = value;
                _splitter.Tolerance = value;
                _meshBoolean.Tolerance = value;
            }
        }

        public BooleanOperationOptions Options
        {
            get => _options;
            set => _options = value ?? BooleanOperationOptions.Default;
        }

        public Brep PerformBooleanOperation(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            return PerformBooleanOperation(brepA, brepB, operation, _options);
        }

        public Brep PerformBooleanOperation(Brep brepA, Brep brepB, BooleanOperation operation, BooleanOperationOptions options)
        {
            if (brepA == null || brepB == null)
                return null;

            _options = options ?? BooleanOperationOptions.Default;

            // AutoFuzzy：根据包围盒自动调整容差
            double savedTolerance = _tolerance;
            if (_options.AutoFuzzy)
            {
                double autoFuzzyTolerance = ComputeAutoFuzzyTolerance(brepA, brepB);
                Tolerance = autoFuzzyTolerance;
                Log("Info", $"AutoFuzzy 自动容差: {autoFuzzyTolerance:E3}");
            }

            try
            {
                Log("Info", $"开始布尔{GetOperationName(operation)}运算...");

                try
                {
                    Brep preciseResult = PerformPreciseBooleanOperation(brepA, brepB, operation);
                    if (preciseResult != null)
                    {
                        // 退化后处理：折叠退化边、移除退化面
                        preciseResult = RemoveDegenerateTopology(preciseResult);
                        Log("Info", "精确布尔运算成功完成");
                        return preciseResult;
                    }
                }
                catch (Exception ex)
                {
                    Log("Warn", $"精确布尔运算失败: {ex.Message}");
                }

                if (!_options.AllowMeshFallback)
                {
                    Log("Error", "精确布尔运算失败，且不允许回退到网格运算");
                    return null;
                }

                Log("Warn", "精确布尔运算失败，准备回退到网格布尔运算");

                if (_options.RequireUserConfirmation && _options.UserConfirmationCallback != null)
                {
                    string message = "精确布尔运算失败。是否使用网格布尔运算作为替代方案？";
                    bool confirmed = _options.UserConfirmationCallback(message);
                    if (!confirmed)
                    {
                        Log("Info", "用户取消网格布尔运算回退");
                        return null;
                    }
                    Log("Info", "用户确认使用网格布尔运算");
                }

                var meshResult = PerformMeshBooleanOperation(brepA, brepB, operation);
                if (meshResult != null)
                    meshResult = RemoveDegenerateTopology(meshResult);
                return meshResult;
            }
            finally
            {
                // 恢复原始容差
                Tolerance = savedTolerance;
            }
        }

        /// <summary>
        /// 根据包围盒计算自动模糊容差
        /// 公式：fuzzy = sqrt(SquareExtent) * 1e-10
        /// 参考 FreeCAD setAutoFuzzy()
        /// </summary>
        private static double ComputeAutoFuzzyTolerance(Brep brepA, Brep brepB)
        {
            var bboxA = brepA.GetBoundingBox(true);
            var bboxB = brepB.GetBoundingBox(true);
            var combined = bboxA.Union(bboxB);

            double dx = combined.Max.X - combined.Min.X;
            double dy = combined.Max.Y - combined.Min.Y;
            double dz = combined.Max.Z - combined.Min.Z;
            double squareExtent = dx * dx + dy * dy + dz * dz;

            return Math.Sqrt(squareExtent) * 1e-10;
        }

        private Brep PerformPreciseBooleanOperation(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            _intersectionCalculator.CalculateIntersections(brepA, brepB);

            if (!_intersectionCalculator.HasAnyIntersection())
                return HandleNonIntersectingBreps(brepA, brepB, operation);

            Brep splitA = _splitter.SplitBrep(brepA, _intersectionCalculator);
            Brep splitB = _splitter.SplitBrep(brepB, _intersectionCalculator);

            Brep result = BuildBooleanResult(splitA, splitB, operation);

            return result;
        }

        private Brep HandleNonIntersectingBreps(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            switch (operation)
            {
                case BooleanOperation.Union:
                    Log("Info", "Brep 不相交，直接合并");
                    return CombineBreps(brepA, brepB);

                case BooleanOperation.Intersection:
                    Log("Info", "Brep 不相交，交集为空");
                    return null;

                case BooleanOperation.Difference:
                    Log("Info", "Brep 不相交，差集等于第一个 Brep");
                    return brepA.Duplicate() as Brep;

                case BooleanOperation.SymmetricDifference:
                    Log("Info", "Brep 不相交，对称差集等于两个 Brep 的合并");
                    return CombineBreps(brepA, brepB);

                default:
                    return null;
            }
        }

        private static Brep CombineBreps(Brep brepA, Brep brepB)
        {
            Brep result = new();

            var vertexMapA = new Dictionary<int, int>();
            var vertexMapB = new Dictionary<int, int>();
            var edgeMapA = new Dictionary<int, int>();
            var edgeMapB = new Dictionary<int, int>();

            for (int i = 0; i < brepA.Vertices.Count; i++)
            {
                var v = brepA.Vertices[i];
                var newV = result.AddVertex(v.Location);
                vertexMapA[i] = newV.VertexIndex;
            }

            for (int i = 0; i < brepB.Vertices.Count; i++)
            {
                var v = brepB.Vertices[i];
                var newV = result.AddVertex(v.Location);
                vertexMapB[i] = newV.VertexIndex;
            }

            for (int i = 0; i < brepA.Edges.Count; i++)
            {
                var edge = brepA.Edges[i];
                int newStartV = vertexMapA.TryGetValue(edge.StartVertex, out int svA) ? svA : -1;
                int newEndV = vertexMapA.TryGetValue(edge.EndVertex, out int evA) ? evA : -1;
                var newEdge = result.AddEdge(edge.Curve, newStartV, newEndV, edge.Domain);
                edgeMapA[i] = newEdge.EdgeIndex;
            }

            for (int i = 0; i < brepB.Edges.Count; i++)
            {
                var edge = brepB.Edges[i];
                int newStartV = vertexMapB.TryGetValue(edge.StartVertex, out int svB) ? svB : -1;
                int newEndV = vertexMapB.TryGetValue(edge.EndVertex, out int evB) ? evB : -1;
                var newEdge = result.AddEdge(edge.Curve, newStartV, newEndV, edge.Domain);
                edgeMapB[i] = newEdge.EdgeIndex;
            }

            CopyFacesWithTopology(result, brepA, edgeMapA);
            CopyFacesWithTopology(result, brepB, edgeMapB);

            return result;
        }

        private static void CopyFacesWithTopology(Brep result, Brep source, Dictionary<int, int> edgeMap)
        {
            for (int i = 0; i < source.Faces.Count; i++)
            {
                var face = source.Faces[i];
                var newFace = result.AddFace(face.Surface);

                for (int li = 0; li < face.LoopIndices.Count; li++)
                {
                    int loopIdx = face.LoopIndices[li];
                    if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;

                    var loop = source.Loops[loopIdx];
                    var newLoop = result.AddLoop(newFace.FaceIndex);

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                        var trim = source.Trims[trimIdx];
                        int newEdgeIdx = edgeMap.TryGetValue(trim.EdgeIndex, out int mappedEdge) ? mappedEdge : -1;
                        result.AddTrim(newEdgeIdx, newLoop.LoopIndex, trim.TrimCurve2d, trim.IsReversed);
                    }
                }
            }
        }

        private Brep BuildBooleanResult(Brep splitA, Brep splitB, BooleanOperation operation)
        {
            return operation switch
            {
                BooleanOperation.Union => BuildUnionResult(splitA, splitB),
                BooleanOperation.Intersection => BuildIntersectionResult(splitA, splitB),
                BooleanOperation.Difference => BuildDifferenceResult(splitA, splitB),
                BooleanOperation.SymmetricDifference => BuildSymmetricDifferenceResult(splitA, splitB),
                _ => null
            };
        }

        private Brep BuildUnionResult(Brep splitA, Brep splitB)
        {
            var faceClassificationA = ClassifyFaces(splitA, splitB);
            var faceClassificationB = ClassifyFaces(splitB, splitA);

            var facesToKeep = new List<int>();

            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                var cls = faceClassificationA[i];
                if (cls == FaceClassification.Outside ||
                    cls == FaceClassification.Same ||
                    cls == FaceClassification.OnBoundary)
                    facesToKeep.Add(i);
            }

            for (int i = 0; i < splitB.Faces.Count; i++)
            {
                var cls = faceClassificationB[i];
                if (cls == FaceClassification.Outside ||
                    ((cls == FaceClassification.Same || cls == FaceClassification.OnBoundary) && !IsFaceAlreadyIncluded(facesToKeep, splitA, splitB, i)))
                    facesToKeep.Add(~i);
            }

            return BuildResultFromClassifiedFaces(splitA, splitB, facesToKeep);
        }

        private Brep BuildIntersectionResult(Brep splitA, Brep splitB)
        {
            var faceClassificationA = ClassifyFaces(splitA, splitB);
            var faceClassificationB = ClassifyFaces(splitB, splitA);

            var facesToKeep = new List<int>();

            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                if (faceClassificationA[i] == FaceClassification.Inside)
                    facesToKeep.Add(i);
            }

            for (int i = 0; i < splitB.Faces.Count; i++)
            {
                if (faceClassificationB[i] == FaceClassification.Inside)
                    facesToKeep.Add(~i);
            }

            return BuildResultFromClassifiedFaces(splitA, splitB, facesToKeep);
        }

        private Brep BuildDifferenceResult(Brep splitA, Brep splitB)
        {
            var faceClassificationA = ClassifyFaces(splitA, splitB);
            var faceClassificationB = ClassifyFaces(splitB, splitA);

            var facesToKeep = new List<int>();

            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                if (faceClassificationA[i] == FaceClassification.Outside)
                    facesToKeep.Add(i);
            }

            for (int i = 0; i < splitB.Faces.Count; i++)
            {
                if (faceClassificationB[i] == FaceClassification.Inside)
                    facesToKeep.Add(~i);
            }

            return BuildResultFromClassifiedFaces(splitA, splitB, facesToKeep);
        }

        /// <summary>
        /// 对称差集（XOR）：(A - B) ∪ (B - A)
        /// 保留A中在B外部的面 + B中在A外部的面
        /// 等价于 (A ∪ B) - (A ∩ B)
        /// </summary>
        private Brep BuildSymmetricDifferenceResult(Brep splitA, Brep splitB)
        {
            var faceClassificationA = ClassifyFaces(splitA, splitB);
            var faceClassificationB = ClassifyFaces(splitB, splitA);

            var facesToKeep = new List<int>();

            // A中在B外部的面
            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                if (faceClassificationA[i] == FaceClassification.Outside)
                    facesToKeep.Add(i);
            }

            // B中在A外部的面
            for (int i = 0; i < splitB.Faces.Count; i++)
            {
                if (faceClassificationB[i] == FaceClassification.Outside)
                    facesToKeep.Add(~i);
            }

            return BuildResultFromClassifiedFaces(splitA, splitB, facesToKeep);
        }

        /// <summary>
        /// 面分类：判断源Brep的每个面相对于参考Brep的位置
        /// 使用4x4=16个采样点，60%/40%阈值，新增OnBoundary分类
        /// 当分类为Same时，使用面法线+Orient3D检查是否在参考Brep的边界平面上
        /// </summary>
        private List<FaceClassification> ClassifyFaces(Brep source, Brep reference)
        {
            var classifications = new List<FaceClassification>();

            for (int i = 0; i < source.Faces.Count; i++)
            {
                var face = source.Faces[i];
                if (face.Surface is null)
                {
                    classifications.Add(FaceClassification.Uncertain);
                    continue;
                }

                // 4x4 网格采样，共16个采样点
                var samplePoints = SampleFacePoints(face, 16);
                int insideCount = 0;
                int outsideCount = 0;

                foreach (var pt in samplePoints)
                {
                    if (IsPointInsideBrep(pt, reference))
                        insideCount++;
                    else
                        outsideCount++;
                }

                double insideRatio = samplePoints.Count > 0 ? (double)insideCount / samplePoints.Count : 0;

                if (insideRatio >= 0.6)
                    classifications.Add(FaceClassification.Inside);
                else if (insideRatio <= 0.4)
                    classifications.Add(FaceClassification.Outside);
                else if (insideRatio is > 0.3 and < 0.7)
                {
                    // 30%-70%之间：面在边界上
                    classifications.Add(FaceClassification.OnBoundary);
                }
                else
                {
                    // 40%-60%之间：使用面法线+Orient3D检查是否在参考Brep的边界平面上
                    if (IsFaceOnBoundaryPlane(face, reference))
                        classifications.Add(FaceClassification.OnBoundary);
                    else
                        classifications.Add(FaceClassification.Same);
                }
            }

            return classifications;
        }

        /// <summary>
        /// 使用面法线+Orient3D检查面中心是否在参考Brep的边界平面上
        /// 遍历参考Brep的面，用Orient3D判断源面中心相对于参考面的平面位置
        /// 如果Orient3D返回0（共面），则认为面在边界上
        /// </summary>
        private bool IsFaceOnBoundaryPlane(BrepFace face, Brep reference)
        {
            if (face.Surface is null) return false;

            // 计算面中心点
            double uMid = (face.Surface.DomainU.T0 + face.Surface.DomainU.T1) * 0.5;
            double vMid = (face.Surface.DomainV.T0 + face.Surface.DomainV.T1) * 0.5;
            Point3d center = face.Surface.PointAt(uMid, vMid);

            for (int i = 0; i < reference.Faces.Count; i++)
            {
                var refFace = reference.Faces[i];
                if (refFace.Surface is null) continue;

                // 在参考面上取三个点构成平面
                double u0 = refFace.Surface.DomainU.T0;
                double u1 = refFace.Surface.DomainU.T1;
                double v0 = refFace.Surface.DomainV.T0;
                double v1 = refFace.Surface.DomainV.T1;

                Point3d rp0 = refFace.Surface.PointAt(u0, v0);
                Point3d rp1 = refFace.Surface.PointAt(u1, v0);
                Point3d rp2 = refFace.Surface.PointAt(u0, v1);

                // 使用Orient3D检查面中心是否在参考面的平面上
                int orient = RobustPredicates.Orient3D(rp0, rp1, rp2, center);
                if (orient == 0)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 在面的参数域上采样点
        /// sampleCount <= 5 时使用十字采样，否则使用网格采样（sqrt为每边数量）
        /// </summary>
        private static List<Point3d> SampleFacePoints(BrepFace face, int sampleCount)
        {
            var points = new List<Point3d>();
            if (face.Surface is null) return points;

            double uMin = face.Surface.DomainU.T0;
            double uMax = face.Surface.DomainU.T1;
            double vMin = face.Surface.DomainV.T0;
            double vMax = face.Surface.DomainV.T1;

            if (sampleCount <= 5)
            {
                // 十字采样：中心+上下左右
                double uMid = (uMin + uMax) * 0.5;
                double vMid = (vMin + vMax) * 0.5;
                points.Add(face.Surface.PointAt(uMid, vMid));

                double uRange = (uMax - uMin) * 0.25;
                double vRange = (vMax - vMin) * 0.25;

                double[] uOffsets = [-1, 1, 0, 0];
                double[] vOffsets = [0, 0, -1, 1];

                for (int i = 0; i < Math.Min(sampleCount - 1, 4); i++)
                {
                    double u = Math.Clamp(uMid + uOffsets[i] * uRange, uMin, uMax);
                    double v = Math.Clamp(vMid + vOffsets[i] * vRange, vMin, vMax);
                    points.Add(face.Surface.PointAt(u, v));
                }
            }
            else
            {
                // 网格采样：每边 gridSize 个点
                int gridSize = (int)Math.Ceiling(Math.Sqrt(sampleCount));
                for (int i = 0; i < gridSize; i++)
                {
                    for (int j = 0; j < gridSize; j++)
                    {
                        double u = uMin + (uMax - uMin) * (i + 0.5) / gridSize;
                        double v = vMin + (vMax - vMin) * (j + 0.5) / gridSize;
                        points.Add(face.Surface.PointAt(u, v));
                    }
                }
            }

            return points;
        }

        /// <summary>
        /// 判断点是否在Brep内部
        /// 使用随机扰动射线 + RobustPredicates.Orient3D 共面检测，提高数值鲁棒性
        /// 当主射线结果不确定时，回退到多方向投票策略
        /// </summary>
        private bool IsPointInsideBrep(Point3d point, Brep brep)
        {
            if (brep.Faces.Count == 0)
                return false;

            // 主射线方向：添加微小随机扰动，避免恰好命中边/顶点
            double eps = _tolerance * 1e-3;
            var rng = new Random(point.GetHashCode() ^ brep.Faces.Count);
            Vector3d primaryDir = new(
                1.0 + (rng.NextDouble() - 0.5) * eps,
                (rng.NextDouble() - 0.5) * eps,
                (rng.NextDouble() - 0.5) * eps);
            primaryDir.Unitize();

            // 主射线判定
            int primaryCount = 0;
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                if (face.Surface is null) continue;
                primaryCount += CountRaySurfaceIntersections(point, primaryDir, face.Surface);
            }
            bool primaryInside = (primaryCount % 2) == 1;

            // 检查主射线是否存在不确定的共面情况
            bool hasUncertain = HasUncertainCoplanarIntersections(point, brep);

            if (!hasUncertain)
                return primaryInside;

            // 主射线不确定时，回退到多方向投票
            Vector3d[] fallbackDirs = [
                new Vector3d(0.0, 1.0, 0.0),
                new Vector3d(0.0, 0.0, 1.0),
                new Vector3d(0.7071, 0.7071, 0.0)
            ];

            int insideVotes = primaryInside ? 1 : 0;
            int outsideVotes = primaryInside ? 0 : 1;

            foreach (var dir in fallbackDirs)
            {
                // 对回退方向也添加微小扰动
                Vector3d perturbedDir = new(
                    dir.X + (rng.NextDouble() - 0.5) * eps,
                    dir.Y + (rng.NextDouble() - 0.5) * eps,
                    dir.Z + (rng.NextDouble() - 0.5) * eps);
                perturbedDir.Unitize();

                int count = 0;
                for (int i = 0; i < brep.Faces.Count; i++)
                {
                    var face = brep.Faces[i];
                    if (face.Surface is null) continue;
                    count += CountRaySurfaceIntersections(point, perturbedDir, face.Surface);
                }

                if ((count % 2) == 1)
                    insideVotes++;
                else
                    outsideVotes++;
            }

            return insideVotes > outsideVotes;
        }

        /// <summary>
        /// 检查射线是否与Brep面存在不确定的共面交叉
        /// 使用 RobustPredicates.Orient3D 判定射线起点相对于三角形平面的位置
        /// 当Orient3D返回0（共面）时，认为该交叉是不确定的
        /// </summary>
        private bool HasUncertainCoplanarIntersections(Point3d origin, Brep brep)
        {
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                if (face.Surface is null) continue;

                int res = 16;
                Interval domainU = face.Surface.DomainU;
                Interval domainV = face.Surface.DomainV;

                for (int ui = 0; ui < res; ui++)
                {
                    for (int vi = 0; vi < res; vi++)
                    {
                        double u0 = domainU.ParameterAt((double)ui / res);
                        double u1 = domainU.ParameterAt((double)(ui + 1) / res);
                        double v0 = domainV.ParameterAt((double)vi / res);
                        double v1 = domainV.ParameterAt((double)(vi + 1) / res);

                        Point3d p00 = face.Surface.PointAt(u0, v0);
                        Point3d p10 = face.Surface.PointAt(u1, v0);
                        Point3d p01 = face.Surface.PointAt(u0, v1);

                        // 使用 Orient3D 检测射线起点是否与三角形共面
                        int orient1 = RobustPredicates.Orient3D(p00, p10, p01, origin);
                        if (orient1 == 0)
                            return true;

                        // 第二个三角形
                        if (ui + 1 < res && vi + 1 < res)
                        {
                            Point3d p11 = face.Surface.PointAt(u1, v1);
                            int orient2 = RobustPredicates.Orient3D(p10, p11, p01, origin);
                            if (orient2 == 0)
                                return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 计算射线与曲面网格的交叉数
        /// 使用16x16网格细分，对共面情况使用 TriangleTriangleIntersection3D 进行精确判定
        /// </summary>
        private int CountRaySurfaceIntersections(Point3d origin, Vector3d direction, Surfaces.Surface surface)
        {
            int count = 0;
            int res = 16;

            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;

            // 构造射线段：从origin出发，沿direction方向足够远
            double rayLength = surface.GetBoundingBox(true).Diagonal.Length * 2.0 + 1.0;
            Point3d rayEnd = origin + direction * rayLength;

            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    double u0 = domainU.ParameterAt((double)i / res);
                    double u1 = domainU.ParameterAt((double)(i + 1) / res);
                    double v0 = domainV.ParameterAt((double)j / res);
                    double v1 = domainV.ParameterAt((double)(j + 1) / res);

                    Point3d p00 = surface.PointAt(u0, v0);
                    Point3d p10 = surface.PointAt(u1, v0);
                    Point3d p01 = surface.PointAt(u0, v1);

                    // 第一个三角形：p00-p10-p01
                    if (RayTriangleIntersect(origin, direction, p00, p10, p01, out double t1) && t1 > _tolerance)
                    {
                        count++;
                    }
                    else
                    {
                        // 射线未命中时，检查是否共面，使用 TriangleTriangleIntersection3D 精确判定
                        int orient = RobustPredicates.Orient3D(p00, p10, p01, origin);
                        if (orient == 0)
                        {
                            // 共面：将射线视为退化三角形，检测是否与面三角形相交
                            if (RobustPredicates.TriangleTriangleIntersection3D(p00, p10, p01, origin, rayEnd, rayEnd))
                                count++;
                        }
                    }

                    // 第二个三角形：p10-p11-p01
                    if (i + 1 < res && j + 1 < res)
                    {
                        Point3d p11 = surface.PointAt(u1, v1);

                        if (RayTriangleIntersect(origin, direction, p10, p11, p01, out double t2) && t2 > _tolerance)
                        {
                            count++;
                        }
                        else
                        {
                            int orient = RobustPredicates.Orient3D(p10, p11, p01, origin);
                            if (orient == 0)
                            {
                                if (RobustPredicates.TriangleTriangleIntersection3D(p10, p11, p01, origin, rayEnd, rayEnd))
                                    count++;
                            }
                        }
                    }
                }
            }

            return count;
        }

        /// <summary>
        /// 射线-三角形相交检测
        /// 委托给 RobustPredicates.RayTriangleIntersection，内部使用 Shewchuk 自适应精度算法
        /// </summary>
        private bool RayTriangleIntersect(Point3d origin, Vector3d direction, Point3d v0, Point3d v1, Point3d v2, out double t)
        {
            if (RobustPredicates.RayTriangleIntersection(origin, direction, v0, v1, v2, out t, out _))
                return t > _tolerance;
            return false;
        }

        private Brep PerformMeshBooleanOperation(Brep brepA, Brep brepB, BooleanOperation operation)
        {
            Log("Info", "开始网格布尔运算...");

            Mesh meshA = BrepToMesh(brepA);
            Mesh meshB = BrepToMesh(brepB);

            if (meshA == null || meshB == null)
            {
                Log("Error", "Brep 转网格失败");
                return null;
            }

            Mesh? resultMesh = operation switch
            {
                BooleanOperation.Union => _meshBoolean.BooleanUnion(meshA, meshB).Value,
                BooleanOperation.Intersection => _meshBoolean.BooleanIntersection(meshA, meshB).Value,
                BooleanOperation.Difference => _meshBoolean.BooleanDifference(meshA, meshB).Value,
                BooleanOperation.SymmetricDifference => _meshBoolean.BooleanSymmetricDifference(meshA, meshB).Value,
                _ => null
            };

            if (resultMesh == null)
            {
                Log("Error", "网格布尔运算失败");
                return null;
            }

            Log("Info", "网格布尔运算成功，转换回 Brep...");
            return MeshToBrepConverter.ConvertMeshToBrep(resultMesh);
        }

        private static Mesh BrepToMesh(Brep brep)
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
                    _logger.LogError($"CreateMeshFromFaces: 面网格化失败 - {ex.Message}");
                }
            }

            return mesh.Vertices.Count > 0 ? mesh : null;
        }

        public Brep BooleanUnion(Brep brepA, Brep brepB)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Union);
        }

        public Brep BooleanUnion(Brep brepA, Brep brepB, BooleanOperationOptions options)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Union, options);
        }

        public Brep BooleanIntersection(Brep brepA, Brep brepB)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Intersection);
        }

        public Brep BooleanIntersection(Brep brepA, Brep brepB, BooleanOperationOptions options)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Intersection, options);
        }

        public Brep BooleanDifference(Brep brepA, Brep brepB)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Difference);
        }

        public Brep BooleanDifference(Brep brepA, Brep brepB, BooleanOperationOptions options)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.Difference, options);
        }

        public Brep BooleanSymmetricDifference(Brep brepA, Brep brepB)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.SymmetricDifference);
        }

        public Brep BooleanSymmetricDifference(Brep brepA, Brep brepB, BooleanOperationOptions options)
        {
            return PerformBooleanOperation(brepA, brepB, BooleanOperation.SymmetricDifference, options);
        }

        /// <summary>
        /// 分割运算：将brepA用brepB分割，返回所有片段
        /// 片段1 = A中在B外部的部分（等价于 A - B）
        /// 片段2 = A中在B内部的部分（等价于 A ∩ B）
        /// </summary>
        public Brep[] SplitBrep(Brep brepA, Brep brepB)
        {
            if (brepA == null || brepB == null)
                return [];

            _intersectionCalculator.CalculateIntersections(brepA, brepB);

            if (!_intersectionCalculator.HasAnyIntersection())
            {
                // 不相交时，A保持完整，无分割
                Log("Info", "Brep 不相交，无法分割");
                return [(Brep)brepA.Duplicate()!];
            }

            Brep splitA = _splitter.SplitBrep(brepA, _intersectionCalculator);
            Brep splitB = _splitter.SplitBrep(brepB, _intersectionCalculator);

            var faceClassificationA = ClassifyFaces(splitA, splitB);

            // 片段1：A中在B外部的面
            var outsideFaces = new List<int>();
            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                var cls = faceClassificationA[i];
                if (cls == FaceClassification.Outside || cls == FaceClassification.OnBoundary)
                    outsideFaces.Add(i);
            }

            // 片段2：A中在B内部的面
            var insideFaces = new List<int>();
            for (int i = 0; i < splitA.Faces.Count; i++)
            {
                if (faceClassificationA[i] == FaceClassification.Inside)
                    insideFaces.Add(i);
            }

            var results = new List<Brep>();

            Brep outsideResult = BuildResultFromClassifiedFaces(splitA, splitB, outsideFaces);
            if (outsideResult != null)
                results.Add(outsideResult);

            Brep insideResult = BuildResultFromClassifiedFaces(splitA, splitB, insideFaces);
            if (insideResult != null)
                results.Add(insideResult);

            return results.ToArray();
        }

        private static Brep BuildResultFromClassifiedFaces(Brep splitA, Brep splitB, List<int> facesToKeep)
        {
            if (facesToKeep.Count == 0)
                return null;

            Brep result = new();
            var processedFacesA = new HashSet<int>();
            var processedFacesB = new HashSet<int>();

            foreach (int faceIndex in facesToKeep)
            {
                bool fromB = faceIndex < 0;
                int actualIndex = fromB ? ~faceIndex : faceIndex;

                if (fromB)
                {
                    if (processedFacesB.Contains(actualIndex)) continue;
                    if (actualIndex >= 0 && actualIndex < splitB.Faces.Count)
                    {
                        CopySingleFaceWithTopology(result, splitB, actualIndex, true);
                        processedFacesB.Add(actualIndex);
                    }
                }
                else
                {
                    if (processedFacesA.Contains(actualIndex)) continue;
                    if (actualIndex >= 0 && actualIndex < splitA.Faces.Count)
                    {
                        CopySingleFaceWithTopology(result, splitA, actualIndex, false);
                        processedFacesA.Add(actualIndex);
                    }
                }
            }

            return result.FaceCount > 0 ? result : null;
        }

        private static void CopySingleFaceWithTopology(Brep result, Brep source, int faceIndex, bool reverseOrientation)
        {
            if (faceIndex < 0 || faceIndex >= source.Faces.Count) return;

            var face = source.Faces[faceIndex];
            if (face.Surface == null) return;

            var vertexMap = new Dictionary<int, int>();
            var edgeMap = new Dictionary<int, int>();

            foreach (int loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;
                var loop = source.Loops[loopIdx];

                foreach (int trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                    var trim = source.Trims[trimIdx];

                    if (trim.EdgeIndex >= 0 && trim.EdgeIndex < source.Edges.Count)
                    {
                        var edge = source.Edges[trim.EdgeIndex];
                        MapVertexIfNeeded(source, result, edge.StartVertex, vertexMap);
                        MapVertexIfNeeded(source, result, edge.EndVertex, vertexMap);

                        if (!edgeMap.ContainsKey(trim.EdgeIndex))
                        {
                            int newStartV = vertexMap.TryGetValue(edge.StartVertex, out int sv) ? sv : -1;
                            int newEndV = vertexMap.TryGetValue(edge.EndVertex, out int ev) ? ev : -1;
                            var newEdge = result.AddEdge(edge.Curve, newStartV, newEndV, edge.Domain);
                            edgeMap[trim.EdgeIndex] = newEdge.EdgeIndex;
                        }
                    }
                }
            }

            var newFace = result.AddFace(face.Surface);
            newFace.IsReversed = reverseOrientation ? !face.IsReversed : face.IsReversed;

            foreach (int loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= source.Loops.Count) continue;
                var loop = source.Loops[loopIdx];
                var newLoop = result.AddLoop(newFace.FaceIndex);

                foreach (int trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= source.Trims.Count) continue;
                    var trim = source.Trims[trimIdx];
                    int newEdgeIdx = edgeMap.TryGetValue(trim.EdgeIndex, out int mapped) ? mapped : -1;
                    bool isReversed = reverseOrientation ? !trim.IsReversed : trim.IsReversed;
                    result.AddTrim(newEdgeIdx, newLoop.LoopIndex, trim.TrimCurve2d, isReversed);
                }
            }
        }

        private static void MapVertexIfNeeded(Brep source, Brep result, int vertexIndex, Dictionary<int, int> vertexMap)
        {
            if (vertexIndex < 0 || vertexIndex >= source.Vertices.Count) return;
            if (vertexMap.ContainsKey(vertexIndex)) return;

            var v = source.Vertices[vertexIndex];
            var newV = result.AddVertex(v.Location);
            vertexMap[vertexIndex] = newV.VertexIndex;
        }

        private bool IsFaceAlreadyIncluded(List<int> includedFaces, Brep splitA, Brep splitB, int faceIndexB)
        {
            if (faceIndexB < 0 || faceIndexB >= splitB.Faces.Count) return false;

            var faceB = splitB.Faces[faceIndexB];
            if (faceB.Surface == null) return false;

            var bboxB = faceB.Surface.GetBoundingBox(true);

            foreach (int faceIndexA in includedFaces)
            {
                if (faceIndexA < 0) continue;
                if (faceIndexA >= splitA.Faces.Count) continue;

                var faceA = splitA.Faces[faceIndexA];
                if (faceA.Surface == null) continue;

                var bboxA = faceA.Surface.GetBoundingBox(true);

                if (bboxA.Intersects(bboxB))
                {
                    double uA = (faceA.Surface.DomainU.T0 + faceA.Surface.DomainU.T1) * 0.5;
                    double vA = (faceA.Surface.DomainV.T0 + faceA.Surface.DomainV.T1) * 0.5;
                    Point3d centerA = faceA.Surface.PointAt(uA, vA);

                    double uB = (faceB.Surface.DomainU.T0 + faceB.Surface.DomainU.T1) * 0.5;
                    double vB = (faceB.Surface.DomainV.T0 + faceB.Surface.DomainV.T1) * 0.5;
                    Point3d centerB = faceB.Surface.PointAt(uB, vB);

                    double dist = centerA.DistanceTo(centerB);
                    if (dist < _tolerance * 10)
                        return true;
                }
            }

            return false;
        }

        private void Log(string level, string message)
        {
            _options.LogCallback?.Invoke(level, message);
        }

        private static string GetOperationName(BooleanOperation operation)
        {
            return operation switch
            {
                BooleanOperation.Union => "并集",
                BooleanOperation.Intersection => "交集",
                BooleanOperation.Difference => "差集",
                BooleanOperation.SymmetricDifference => "对称差集",
                _ => "未知"
            };
        }

        #region 退化后处理

        /// <summary>
        /// 移除退化拓扑：折叠退化边、移除退化面
        /// 在布尔运算完成后调用，清理因数值误差产生的退化几何
        /// </summary>
        private Brep RemoveDegenerateTopology(Brep brep)
        {
            if (brep == null) return null;

            // 先折叠退化边，再移除退化面（顺序重要：折叠边可能产生退化面）
            brep = CollapseDegenerateEdges(brep);
            brep = RemoveDegenerateFaces(brep);

            return brep;
        }

        /// <summary>
        /// 折叠退化边
        /// 查找长度小于 Precision.Confusion 的边，将两个端点合并为一个，更新所有引用
        /// </summary>
        private Brep CollapseDegenerateEdges(Brep brep)
        {
            if (brep == null) return null;

            // 收集退化边
            var degenerateEdges = new List<int>();
            for (int i = 0; i < brep.Edges.Count; i++)
            {
                var edge = brep.Edges[i];
                if (edge.Curve is null) continue;

                // 计算边的长度
                double edgeLength = ComputeEdgeLength(edge);
                if (edgeLength < Precision.Confusion)
                {
                    degenerateEdges.Add(i);
                }
            }

            if (degenerateEdges.Count == 0)
                return brep;

            Log("Info", $"发现 {degenerateEdges.Count} 条退化边，开始折叠");

            // 构建顶点合并映射：退化边的两个端点合并为一个
            var vertexMergeMap = new Dictionary<int, int>();

            foreach (int edgeIdx in degenerateEdges)
            {
                var edge = brep.Edges[edgeIdx];
                int startV = edge.StartVertex;
                int endV = edge.EndVertex;

                if (startV < 0 || endV < 0 || startV >= brep.Vertices.Count || endV >= brep.Vertices.Count)
                    continue;

                // 保留索引较小的顶点，合并到该顶点
                int keepVertex = Math.Min(startV, endV);
                int removeVertex = Math.Max(startV, endV);

                // 传递性合并：如果removeVertex已经被映射到其他顶点，跟随映射
                while (vertexMergeMap.TryGetValue(removeVertex, out int mappedVertex))
                {
                    removeVertex = mappedVertex;
                }
                while (vertexMergeMap.TryGetValue(keepVertex, out int mappedVertex))
                {
                    keepVertex = mappedVertex;
                }

                if (keepVertex != removeVertex)
                {
                    // 使用两个端点的中点作为合并后的顶点位置
                    var keepPt = brep.Vertices[keepVertex].Location;
                    var removePt = brep.Vertices[removeVertex].Location;
                    brep.Vertices[keepVertex].Location = new Point3d(
                        (keepPt.X + removePt.X) / 2,
                        (keepPt.Y + removePt.Y) / 2,
                        (keepPt.Z + removePt.Z) / 2);

                    vertexMergeMap[removeVertex] = keepVertex;
                }
            }

            // 更新所有边中的顶点引用
            foreach (var edge in brep.Edges)
            {
                if (vertexMergeMap.TryGetValue(edge.StartVertex, out int newStart))
                    edge.StartVertex = newStart;
                if (vertexMergeMap.TryGetValue(edge.EndVertex, out int newEnd))
                    edge.EndVertex = newEnd;
            }

            // 更新顶点的边引用
            foreach (var vertex in brep.Vertices)
            {
                var updatedEdgeIndices = new List<int>();
                foreach (int ei in vertex.EdgeIndices)
                {
                    if (ei >= 0 && ei < brep.Edges.Count)
                        updatedEdgeIndices.Add(ei);
                }
                vertex.EdgeIndices.Clear();
                vertex.EdgeIndices.AddRange(updatedEdgeIndices);
            }

            return brep;
        }

        /// <summary>
        /// 移除退化面
        /// 查找面积小于 Precision.SquareConfusion 的面，移除退化面并更新拓扑
        /// </summary>
        private Brep RemoveDegenerateFaces(Brep brep)
        {
            if (brep == null) return null;

            // 收集退化面的索引
            var degenerateFaceIndices = new HashSet<int>();
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                if (face.Surface is null)
                {
                    degenerateFaceIndices.Add(i);
                    continue;
                }

                // 计算面的面积
                double area = ComputeFaceArea(face);
                if (area < Precision.SquareConfusion)
                {
                    degenerateFaceIndices.Add(i);
                }
            }

            if (degenerateFaceIndices.Count == 0)
                return brep;

            Log("Info", $"发现 {degenerateFaceIndices.Count} 个退化面，开始移除");

            // 构建新的Brep，跳过退化面
            Brep result = new();
            var vertexMap = new Dictionary<int, int>();
            var edgeMap = new Dictionary<int, int>();

            // 收集非退化面引用的顶点和边
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                if (degenerateFaceIndices.Contains(i)) continue;

                var face = brep.Faces[i];
                foreach (int loopIdx in face.LoopIndices)
                {
                    if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                    var loop = brep.Loops[loopIdx];

                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        var trim = brep.Trims[trimIdx];

                        if (trim.EdgeIndex >= 0 && trim.EdgeIndex < brep.Edges.Count)
                        {
                            var edge = brep.Edges[trim.EdgeIndex];
                            MapVertexIfNeededDegenerate(brep, result, edge.StartVertex, vertexMap);
                            MapVertexIfNeededDegenerate(brep, result, edge.EndVertex, vertexMap);

                            if (!edgeMap.ContainsKey(trim.EdgeIndex))
                            {
                                int newStartV = vertexMap.TryGetValue(edge.StartVertex, out int sv) ? sv : -1;
                                int newEndV = vertexMap.TryGetValue(edge.EndVertex, out int ev) ? ev : -1;
                                var newEdge = result.AddEdge(edge.Curve, newStartV, newEndV, edge.Domain);
                                edgeMap[trim.EdgeIndex] = newEdge.EdgeIndex;
                            }
                        }
                    }
                }
            }

            // 复制非退化面及其拓扑
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                if (degenerateFaceIndices.Contains(i)) continue;
                CopySingleFaceWithTopology(result, brep, i, false);
            }

            return result.FaceCount > 0 ? result : null;
        }

        /// <summary>
        /// 计算边的近似长度
        /// </summary>
        private static double ComputeEdgeLength(BrepEdge edge)
        {
            if (edge.Curve is null) return 0;

            int samples = 10;
            double length = 0;
            Point3d prevPt = edge.Curve.PointAt(edge.Domain.T0);

            for (int i = 1; i <= samples; i++)
            {
                double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * i / samples;
                Point3d pt = edge.Curve.PointAt(t);
                length += prevPt.DistanceTo(pt);
                prevPt = pt;
            }

            return length;
        }

        /// <summary>
        /// 计算面的近似面积
        /// 使用参数域网格采样计算
        /// </summary>
        private static double ComputeFaceArea(BrepFace face)
        {
            if (face.Surface is null) return 0;

            int res = 8;
            double area = 0;
            Interval domainU = face.Surface.DomainU;
            Interval domainV = face.Surface.DomainV;

            for (int i = 0; i < res; i++)
            {
                for (int j = 0; j < res; j++)
                {
                    double u0 = domainU.ParameterAt((double)i / res);
                    double u1 = domainU.ParameterAt((double)(i + 1) / res);
                    double v0 = domainV.ParameterAt((double)j / res);
                    double v1 = domainV.ParameterAt((double)(j + 1) / res);

                    Point3d p00 = face.Surface.PointAt(u0, v0);
                    Point3d p10 = face.Surface.PointAt(u1, v0);
                    Point3d p01 = face.Surface.PointAt(u0, v1);

                    // 两个三角形面积之和
                    Vector3d cross1 = Vector3d.CrossProduct(p10 - p00, p01 - p00);
                    area += cross1.Length * 0.5;

                    if (i + 1 < res && j + 1 < res)
                    {
                        Point3d p11 = face.Surface.PointAt(u1, v1);
                        Vector3d cross2 = Vector3d.CrossProduct(p11 - p10, p01 - p10);
                        area += cross2.Length * 0.5;
                    }
                }
            }

            return area;
        }

        /// <summary>
        /// 退化处理中的顶点映射辅助方法
        /// </summary>
        private static void MapVertexIfNeededDegenerate(Brep source, Brep result, int vertexIndex, Dictionary<int, int> vertexMap)
        {
            if (vertexIndex < 0 || vertexIndex >= source.Vertices.Count) return;
            if (vertexMap.ContainsKey(vertexIndex)) return;

            var v = source.Vertices[vertexIndex];
            var newV = result.AddVertex(v.Location);
            vertexMap[vertexIndex] = newV.VertexIndex;
        }

        #endregion
    }
}
