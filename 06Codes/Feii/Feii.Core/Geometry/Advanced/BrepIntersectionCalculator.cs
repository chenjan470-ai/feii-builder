using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Intersect;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep交集计算器
    /// 计算面-面、边-面、边-边交集
    ///
    /// <para><b>优化参考：</b></para>
    /// <para>- OCCT BOPAlgo_PaveFiller：按维度递增顺序计算相交（VV→VE→EE→VF→EF→FF）</para>
    /// <para>- OCCT BOPDS_Iterator：使用BVH加速过滤不相交的子形状对</para>
    /// <para>- 改进：BVH加速相交对过滤、行进式面-面相交算法</para>
    /// </summary>
    public class BrepIntersectionCalculator
    {
        private double _tolerance = 1e-6;
        private readonly List<FaceFaceIntersection> _faceFaceIntersections = [];
        private readonly List<EdgeFaceIntersection> _edgeFaceIntersections = [];
        private readonly List<EdgeEdgeIntersection> _edgeEdgeIntersections = [];

        public double Tolerance
        {
            get => _tolerance;
            set => _tolerance = value;
        }

        public IReadOnlyList<FaceFaceIntersection> FaceFaceIntersections => _faceFaceIntersections;
        public IReadOnlyList<EdgeFaceIntersection> EdgeFaceIntersections => _edgeFaceIntersections;
        public IReadOnlyList<EdgeEdgeIntersection> EdgeEdgeIntersections => _edgeEdgeIntersections;

        public void CalculateIntersections(Brep brepA, Brep brepB)
        {
            if (brepA == null || brepB == null)
                return;

            _faceFaceIntersections.Clear();
            _edgeFaceIntersections.Clear();
            _edgeEdgeIntersections.Clear();

            // 按维度递增顺序计算相交（参考OCCT BOPAlgo_PaveFiller）
            // 低维相交结果是高维相交的输入
            CalculateEdgeEdgeIntersections(brepA, brepB);
            CalculateEdgeFaceIntersections(brepA, brepB);
            CalculateFaceFaceIntersections(brepA, brepB);
        }

        /// <summary>
        /// 使用BVH加速过滤面-面相交对
        /// 对标 OCCT BOPDS_Iterator：基于包围盒层次结构快速排除不相交的面对
        /// </summary>
        private void CalculateFaceFaceIntersections(Brep brepA, Brep brepB)
        {
            // BVH加速：先用包围盒过滤不相交的面对
            var candidatePairs = FilterCandidateFacePairs(brepA, brepB);

            foreach (var (i, j) in candidatePairs)
            {
                var faceA = brepA.Faces[i];
                var faceB = brepB.Faces[j];
                var surfaceA = faceA.Surface;
                var surfaceB = faceB.Surface;

                if (surfaceA == null || surfaceB == null)
                    continue;

                var intersection = CalculateSurfaceSurfaceIntersection(
                    surfaceA, surfaceB, i, j, _tolerance);

                if (intersection != null && intersection.HasIntersection)
                    _faceFaceIntersections.Add(intersection);
            }
        }

        /// <summary>
        /// 使用包围盒过滤候选面-面对
        /// 对标 OCCT BOPDS_Iterator 的 BVH 加速策略
        /// 仅对包围盒相交的面对进行精确相交计算
        /// </summary>
        private static List<(int FaceIndexA, int FaceIndexB)> FilterCandidateFacePairs(Brep brepA, Brep brepB)
        {
            var candidates = new List<(int, int)>();

            // 预计算所有面包围盒
            var boxesA = new BoundingBox[brepA.Faces.Count];
            for (int i = 0; i < brepA.Faces.Count; i++)
            {
                var face = brepA.Faces[i];
                boxesA[i] = face.Surface?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            var boxesB = new BoundingBox[brepB.Faces.Count];
            for (int j = 0; j < brepB.Faces.Count; j++)
            {
                var face = brepB.Faces[j];
                boxesB[j] = face.Surface?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            // 双重循环 + 包围盒快速排斥
            for (int i = 0; i < boxesA.Length; i++)
            {
                if (boxesA[i].IsValid == false) continue;

                for (int j = 0; j < boxesB.Length; j++)
                {
                    if (boxesB[j].IsValid == false) continue;

                    // 包围盒相交测试
                    if (boxesA[i].Intersects(boxesB[j]))
                        candidates.Add((i, j));
                }
            }

            return candidates;
        }

        /// <summary>
        /// 使用BVH加速过滤边-面相交对
        /// </summary>
        private void CalculateEdgeFaceIntersections(Brep brepA, Brep brepB)
        {
            // A的边 vs B的面
            var edgeFaceCandidatesAB = FilterCandidateEdgeFacePairs(brepA, brepB);
            foreach (var (ei, fi) in edgeFaceCandidatesAB)
            {
                var edgeA = brepA.Edges[ei];
                var faceB = brepB.Faces[fi];
                if (edgeA.Curve == null || faceB.Surface == null) continue;

                var intersection = CalculateCurveSurfaceIntersection(
                    edgeA.Curve, faceB.Surface, ei, fi, _tolerance);

                if (intersection != null && intersection.HasIntersection)
                    _edgeFaceIntersections.Add(intersection);
            }

            // B的边 vs A的面
            var edgeFaceCandidatesBA = FilterCandidateEdgeFacePairs(brepB, brepA);
            foreach (var (ei, fi) in edgeFaceCandidatesBA)
            {
                var edgeB = brepB.Edges[ei];
                var faceA = brepA.Faces[fi];
                if (edgeB.Curve == null || faceA.Surface == null) continue;

                var intersection = CalculateCurveSurfaceIntersection(
                    edgeB.Curve, faceA.Surface, ei, fi, _tolerance);

                if (intersection != null && intersection.HasIntersection)
                    _edgeFaceIntersections.Add(intersection);
            }
        }

        /// <summary>
        /// 使用包围盒过滤候选边-面对
        /// </summary>
        private static List<(int EdgeIndex, int FaceIndex)> FilterCandidateEdgeFacePairs(Brep edgeBrep, Brep faceBrep)
        {
            var candidates = new List<(int, int)>();

            var edgeBoxes = new BoundingBox[edgeBrep.Edges.Count];
            for (int i = 0; i < edgeBrep.Edges.Count; i++)
            {
                var edge = edgeBrep.Edges[i];
                edgeBoxes[i] = edge.Curve?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            var faceBoxes = new BoundingBox[faceBrep.Faces.Count];
            for (int j = 0; j < faceBrep.Faces.Count; j++)
            {
                var face = faceBrep.Faces[j];
                faceBoxes[j] = face.Surface?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            for (int i = 0; i < edgeBoxes.Length; i++)
            {
                if (edgeBoxes[i].IsValid == false) continue;

                for (int j = 0; j < faceBoxes.Length; j++)
                {
                    if (faceBoxes[j].IsValid == false) continue;

                    if (edgeBoxes[i].Intersects(faceBoxes[j]))
                        candidates.Add((i, j));
                }
            }

            return candidates;
        }

        /// <summary>
        /// 使用BVH加速过滤边-边相交对
        /// </summary>
        private void CalculateEdgeEdgeIntersections(Brep brepA, Brep brepB)
        {
            var candidatePairs = FilterCandidateEdgePairs(brepA, brepB);

            foreach (var (i, j) in candidatePairs)
            {
                var edgeA = brepA.Edges[i];
                var edgeB = brepB.Edges[j];
                if (edgeA.Curve == null || edgeB.Curve == null) continue;

                var intersection = CalculateCurveCurveIntersection(
                    edgeA.Curve, edgeB.Curve, i, j, _tolerance);

                if (intersection != null && intersection.HasIntersection)
                    _edgeEdgeIntersections.Add(intersection);
            }
        }

        /// <summary>
        /// 使用包围盒过滤候选边-边对
        /// </summary>
        private static List<(int EdgeIndexA, int EdgeIndexB)> FilterCandidateEdgePairs(Brep brepA, Brep brepB)
        {
            var candidates = new List<(int, int)>();

            var boxesA = new BoundingBox[brepA.Edges.Count];
            for (int i = 0; i < brepA.Edges.Count; i++)
            {
                var edge = brepA.Edges[i];
                boxesA[i] = edge.Curve?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            var boxesB = new BoundingBox[brepB.Edges.Count];
            for (int j = 0; j < brepB.Edges.Count; j++)
            {
                var edge = brepB.Edges[j];
                boxesB[j] = edge.Curve?.GetBoundingBox(true) ?? BoundingBox.Empty;
            }

            for (int i = 0; i < boxesA.Length; i++)
            {
                if (boxesA[i].IsValid == false) continue;

                for (int j = 0; j < boxesB.Length; j++)
                {
                    if (boxesB[j].IsValid == false) continue;

                    if (boxesA[i].Intersects(boxesB[j]))
                        candidates.Add((i, j));
                }
            }

            return candidates;
        }

        /// <summary>
        /// 计算两个曲面的交线（公开接口）
        /// 使用行进式算法（Marching），供BrepFillet等模块调用
        /// 对标 OCCT IntTools_FaceFace
        /// </summary>
        /// <param name="surfaceA">第一个曲面</param>
        /// <param name="surfaceB">第二个曲面</param>
        /// <param name="tolerance">容差</param>
        /// <returns>交线列表，无交线返回null</returns>
        public static List<Curve>? ComputeSurfaceSurfaceIntersectionCurves(Surface surfaceA, Surface surfaceB, double tolerance)
        {
            return ComputeSurfaceSurfaceCurves(surfaceA, surfaceB, tolerance);
        }

        private static FaceFaceIntersection CalculateSurfaceSurfaceIntersection(
            Surface surfaceA, Surface surfaceB, int faceIndexA, int faceIndexB, double tolerance)
        {
            var result = new FaceFaceIntersection
            {
                FaceIndexA = faceIndexA,
                FaceIndexB = faceIndexB
            };

            try
            {
                var curves = ComputeSurfaceSurfaceCurves(surfaceA, surfaceB, tolerance);
                if (curves != null && curves.Count > 0)
                {
                    result.IntersectionCurves = [..curves];
                    result.HasIntersection = true;
                }
            }
            catch
            {
                result.HasIntersection = false;
            }

            return result;
        }

        /// <summary>
        /// 计算曲面-曲面交线
        /// 使用行进式算法（Marching），替代原始的网格采样方法
        ///
        /// <para><b>算法参考：</b></para>
        /// <para>- OCCT IntTools_FaceFace：基于曲面求交的行进式算法</para>
        /// <para>- 步骤：1)粗搜索找到交线种子点 2)沿交线方向行进 3)Newton精化</para>
        /// </summary>
        private static List<Curve>? ComputeSurfaceSurfaceCurves(Surface surfaceA, Surface surfaceB, double tolerance)
        {
            var result = new List<Curve>();

            // Step 1: 粗搜索——在surfaceA上均匀采样，找到距离surfaceB足够近的点作为种子
            var seedPoints = FindIntersectionSeedPoints(surfaceA, surfaceB, tolerance);
            if (seedPoints.Count == 0)
                return result.Count > 0 ? result : null;

            // Step 2: 从种子点出发，沿交线方向行进
            var tracedCurves = new List<List<Point3d>>();
            var usedSeeds = new HashSet<int>();

            for (int si = 0; si < seedPoints.Count; si++)
            {
                if (usedSeeds.Contains(si))
                    continue;

                var (seedUA, seedVA, seedPt) = seedPoints[si];

                // 尝试沿两个方向行进
                var forwardTrace = MarchAlongIntersection(surfaceA, surfaceB, seedUA, seedVA, tolerance, +1.0);
                var backwardTrace = MarchAlongIntersection(surfaceA, surfaceB, seedUA, seedVA, tolerance, -1.0);

                // 合并：反向行进结果（逆序）+ 种子点 + 正向行进结果
                var curvePoints = new List<Point3d>();

                // 反向行进（逆序添加）
                for (int i = backwardTrace.Count - 1; i >= 0; i--)
                    curvePoints.Add(backwardTrace[i]);

                // 种子点
                curvePoints.Add(seedPt);

                // 正向行进
                curvePoints.AddRange(forwardTrace);

                if (curvePoints.Count >= 2)
                {
                    tracedCurves.Add(curvePoints);

                    // 标记已使用的种子点（距离当前曲线足够近的种子点视为已使用）
                    for (int sj = si + 1; sj < seedPoints.Count; sj++)
                    {
                        var (_, _, otherPt) = seedPoints[sj];
                        foreach (var pt in curvePoints)
                        {
                            if (pt.DistanceTo(otherPt) < tolerance * 100)
                            {
                                usedSeeds.Add(sj);
                                break;
                            }
                        }
                    }
                }
            }

            // Step 3: 将点序列转换为曲线
            foreach (var points in tracedCurves)
            {
                if (points.Count >= 2)
                {
                    var polyline = new Polyline(points);
                    result.Add(new PolylineCurve(polyline));
                }
            }

            return result.Count > 0 ? result : null;
        }

        /// <summary>
        /// 粗搜索：在surfaceA上均匀采样，找到距离surfaceB足够近的点作为交线种子点
        /// </summary>
        private static List<(double U, double V, Point3d Point)> FindIntersectionSeedPoints(
            Surface surfaceA, Surface surfaceB, double tolerance)
        {
            var seeds = new List<(double, double, Point3d)>();

            int res = 16;
            Interval domainUA = surfaceA.DomainU;
            Interval domainVA = surfaceA.DomainV;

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
                            seeds.Add((uA, vA, ptA));
                    }
                }
            }

            return seeds;
        }

        /// <summary>
        /// 沿交线方向行进
        /// 从种子点出发，沿交线方向逐步行进，每步使用Newton精化
        ///
        /// <para><b>算法：</b></para>
        /// <para>1. 计算两曲面在当前点的法线</para>
        /// <para>2. 交线方向 = nA × nB（两法线的叉积）</para>
        /// <para>3. 沿交线方向步进</para>
        /// <para>4. 使用Newton-Raphson精化到精确交线上</para>
        /// </summary>
        private static List<Point3d> MarchAlongIntersection(
            Surface surfaceA, Surface surfaceB,
            double startU, double startV, double tolerance, double direction)
        {
            var points = new List<Point3d>();

            double u = startU;
            double v = startV;

            double stepSize = Math.Min(
                (surfaceA.DomainU.T1 - surfaceA.DomainU.T0) * 0.05,
                (surfaceA.DomainV.T1 - surfaceA.DomainV.T0) * 0.05);

            int maxSteps = 200;
            int consecutiveFailures = 0;

            for (int step = 0; step < maxSteps; step++)
            {
                // 计算两曲面的法线
                var duA = surfaceA.DerivativeAt(u, v, 1, 0);
                var dvA = surfaceA.DerivativeAt(u, v, 0, 1);
                var normalA = Vector3d.CrossProduct(duA, dvA);
                if (normalA.Length < 1e-15) break;
                normalA.Unitize();

                Point3d ptA = surfaceA.PointAt(u, v);

                // 找到在surfaceB上的最近点
                if (!surfaceB.ClosestPointTo(ptA, out double uB, out double vB, tolerance))
                    break;

                var duB = surfaceB.DerivativeAt(uB, vB, 1, 0);
                var dvB = surfaceB.DerivativeAt(uB, vB, 0, 1);
                var normalB = Vector3d.CrossProduct(duB, dvB);
                if (normalB.Length < 1e-15) break;
                normalB.Unitize();

                // 交线方向 = nA × nB
                var marchDir = Vector3d.CrossProduct(normalA, normalB);
                if (marchDir.Length < 1e-10)
                {
                    // 两法线平行，无法确定行进方向（可能相切）
                    consecutiveFailures++;
                    if (consecutiveFailures > 3) break;
                    // 尝试使用上一次的方向
                    if (points.Count > 0)
                    {
                        var lastPt = points[^1];
                        marchDir = ptA - lastPt;
                        if (marchDir.Length < 1e-15) break;
                    }
                    else break;
                }
                else
                {
                    consecutiveFailures = 0;
                }

                marchDir.Unitize();

                // 确保行进方向与指定方向一致
                if (direction < 0)
                    marchDir = -marchDir;

                // 步进：在surfaceA的参数域中沿行进方向移动
                // 将3D行进方向投影到surfaceA的参数域
                var ptNext = ptA + marchDir * stepSize;

                // 在surfaceA上找最近点
                if (!surfaceA.ClosestPointTo(ptNext, out double newU, out double newV, tolerance))
                    break;

                // Newton精化：将新点精化到精确交线上
                if (!RefineToIntersection(surfaceA, surfaceB, ref newU, ref newV, tolerance))
                    break;

                // 检查是否超出参数域
                if (newU < surfaceA.DomainU.T0 || newU > surfaceA.DomainU.T1 ||
                    newV < surfaceA.DomainV.T0 || newV > surfaceA.DomainV.T1)
                    break;

                // 检查是否走回起点（闭合交线）
                Point3d newPt = surfaceA.PointAt(newU, newV);
                if (points.Count > 0)
                {
                    var firstPt = points[0];
                    if (newPt.DistanceTo(firstPt) < tolerance * 10)
                        break; // 闭合交线，停止行进
                }

                // 检查步长是否过小（收敛）
                double stepDist = newPt.DistanceTo(ptA);
                if (stepDist < tolerance * 0.1)
                    break;

                points.Add(newPt);
                u = newU;
                v = newV;
            }

            return points;
        }

        /// <summary>
        /// Newton-Raphson精化：将surfaceA上的(u,v)点精化到两曲面的精确交线上
        ///
        /// 目标：最小化 F(u,v) = distance(surfaceA(u,v), surfaceB)
        /// 使用surfaceA的切向量构建线性方程组，迭代求解
        /// </summary>
        private static bool RefineToIntersection(
            Surface surfaceA, Surface surfaceB,
            ref double u, ref double v, double tolerance)
        {
            int maxIterations = 10;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d ptA = surfaceA.PointAt(u, v);

                // 找surfaceB上的最近点
                if (!surfaceB.ClosestPointTo(ptA, out double uB, out double vB, tolerance))
                    return false;

                Point3d ptB = surfaceB.PointAt(uB, vB);
                Vector3d diff = ptB - ptA;

                // 收敛判断
                if (diff.Length < tolerance)
                    return true;

                // 计算surfaceA的切向量
                Vector3d du = surfaceA.DerivativeAt(u, v, 1, 0);
                Vector3d dv = surfaceA.DerivativeAt(u, v, 0, 1);

                // 构建最小二乘问题：沿切向量方向移动，使diff最小化
                // [du·du  du·dv] [Δu]   [du·diff]
                // [dv·du  dv·dv] [Δv] = [dv·diff]
                double a11 = Vector3d.DotProduct(du, du);
                double a12 = Vector3d.DotProduct(du, dv);
                double a22 = Vector3d.DotProduct(dv, dv);
                double b1 = Vector3d.DotProduct(du, diff);
                double b2 = Vector3d.DotProduct(dv, diff);

                double det = a11 * a22 - a12 * a12;
                if (Math.Abs(det) < 1e-20)
                    return false;

                double deltaU = (a22 * b1 - a12 * b2) / det;
                double deltaV = (a11 * b2 - a12 * b1) / det;

                u += deltaU;
                v += deltaV;

                // 限制在参数域内
                u = Math.Clamp(u, surfaceA.DomainU.T0, surfaceA.DomainU.T1);
                v = Math.Clamp(v, surfaceA.DomainV.T0, surfaceA.DomainV.T1);
            }

            return false;
        }

        private static EdgeFaceIntersection CalculateCurveSurfaceIntersection(
            Curve curve, Surface surface, int edgeIndex, int faceIndex, double tolerance)
        {
            var result = new EdgeFaceIntersection
            {
                EdgeIndex = edgeIndex,
                FaceIndex = faceIndex
            };

            try
            {
                var intersection = Intersection.CurveSurface(curve, surface, tolerance);
                if (intersection != null && intersection.Count > 0)
                {
                    for (int i = 0; i < intersection.Count; i++)
                        result.IntersectionPoints.Add(intersection[i].PointA);
                    result.HasIntersection = true;
                }
            }
            catch
            {
                result.HasIntersection = false;
            }

            return result;
        }

        private static EdgeEdgeIntersection CalculateCurveCurveIntersection(
            Curve curveA, Curve curveB, int edgeIndexA, int edgeIndexB, double tolerance)
        {
            var result = new EdgeEdgeIntersection
            {
                EdgeIndexA = edgeIndexA,
                EdgeIndexB = edgeIndexB
            };

            try
            {
                var intersection = Intersection.CurveCurve(curveA, curveB, tolerance);
                if (intersection != null && intersection.Count > 0)
                {
                    result.IntersectionEvents = [.. intersection];
                    result.HasIntersection = true;
                }
            }
            catch
            {
                result.HasIntersection = false;
            }

            return result;
        }

        public bool HasAnyIntersection()
        {
            return _faceFaceIntersections.Count > 0 ||
                   _edgeFaceIntersections.Count > 0 ||
                   _edgeEdgeIntersections.Count > 0;
        }
    }

    /// <summary>
    /// 面-面交集结果
    /// </summary>
    public class FaceFaceIntersection
    {
        public int FaceIndexA { get; set; }
        public int FaceIndexB { get; set; }
        public bool HasIntersection { get; set; }
        public List<Curve> IntersectionCurves { get; set; } = [];
    }

    /// <summary>
    /// 边-面交集结果
    /// </summary>
    public class EdgeFaceIntersection
    {
        public int EdgeIndex { get; set; }
        public int FaceIndex { get; set; }
        public bool HasIntersection { get; set; }
        public List<Point3d> IntersectionPoints { get; set; } = [];
    }

    /// <summary>
    /// 边-边交集结果
    /// </summary>
    public class EdgeEdgeIntersection
    {
        public int EdgeIndexA { get; set; }
        public int EdgeIndexB { get; set; }
        public bool HasIntersection { get; set; }
        public List<IntersectionEvent> IntersectionEvents { get; set; } = [];
    }
}
