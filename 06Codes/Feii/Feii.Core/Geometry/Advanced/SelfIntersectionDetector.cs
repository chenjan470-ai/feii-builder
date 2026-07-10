using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Intersect;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 自交类型
    /// </summary>
    public enum SelfIntersectionType
    {
        /// <summary>环内Trim自交</summary>
        WireSelfIntersect,
        /// <summary>面与面相交</summary>
        FaceIntersect
    }

    /// <summary>
    /// 自交信息
    /// 描述Brep中一处自交的详细信息
    /// </summary>
    public class SelfIntersectionInfo
    {
        /// <summary>第一个面的索引</summary>
        public int FaceIndexA { get; set; }

        /// <summary>第二个面的索引（环内自交时与FaceIndexA相同）</summary>
        public int FaceIndexB { get; set; }

        /// <summary>交点列表</summary>
        public List<Point3d> IntersectionPoints { get; set; } = [];

        /// <summary>自交类型</summary>
        public SelfIntersectionType Type { get; set; }
    }

    /// <summary>
    /// Brep自交检测器
    /// 参考OCCT BRepCheck_Wire的自交检测算法
    /// 检测环内Trim之间的自交和面之间的相交
    /// </summary>
    public static class SelfIntersectionDetector
    {
        /// <summary>
        /// 检测环内Trim之间的自交
        /// 参考OCCT BRepCheck_Wire::SelfIntersection算法流程：
        /// 1. 遍历环内所有Trim对
        /// 2. 使用包围盒加速：先做包围盒重叠测试，重叠的Trim对再做精确求交
        /// 3. 精确求交：在2D参数域上检测曲线交叉
        /// 4. 排除共享顶点的相邻Trim（相邻Trim在公共顶点处相交是合法的）
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="loopIndex">环索引</param>
        /// <returns>自交Trim对列表，每项包含两个Trim索引和交点</returns>
        public static List<(int trimA, int trimB, Point3d intersectionPoint)> DetectWireSelfIntersection(Brep brep, int loopIndex)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (loopIndex < 0 || loopIndex >= brep.Loops.Count)
                return [];

            var loop = brep.Loops[loopIndex];
            var trimIndices = loop.TrimIndices;
            if (trimIndices.Count < 2)
                return [];

            var results = new List<(int trimA, int trimB, Point3d intersectionPoint)>();
            double tolerance = GeometryMath.SqrtEpsilon;

            // 预计算每个Trim的3D包围盒
            var trimBBoxes = new BoundingBox[trimIndices.Count];
            for (int i = 0; i < trimIndices.Count; i++)
            {
                trimBBoxes[i] = ComputeTrimBoundingBox(brep, trimIndices[i]);
            }

            // 遍历所有Trim对进行检测
            for (int i = 0; i < trimIndices.Count; i++)
            {
                for (int j = i + 1; j < trimIndices.Count; j++)
                {
                    int trimIdxA = trimIndices[i];
                    int trimIdxB = trimIndices[j];

                    // 跳过相邻Trim（共享顶点的相邻Trim在公共顶点处相交是合法的）
                    if (AreAdjacentTrims(brep, trimIdxA, trimIdxB))
                        continue;

                    // 包围盒快速排除
                    if (!trimBBoxes[i].Intersects(trimBBoxes[j]))
                        continue;

                    // 精确求交：在2D参数域上检测曲线交叉
                    var intersections = IntersectTrimCurves2d(brep, trimIdxA, trimIdxB, tolerance);
                    foreach (var pt in intersections)
                    {
                        results.Add((trimIdxA, trimIdxB, pt));
                    }
                }
            }

            return results;
        }

        /// <summary>
        /// 检测两个面之间的交点
        /// 使用面包围盒快速排除不相交的面
        /// 通过在面上采样点并投影到另一面来检测交点
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="faceIndexA">第一个面的索引</param>
        /// <param name="faceIndexB">第二个面的索引</param>
        /// <returns>交点列表</returns>
        public static List<Point3d> DetectSurfaceSelfIntersection(Brep brep, int faceIndexA, int faceIndexB)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (faceIndexA < 0 || faceIndexA >= brep.Faces.Count ||
                faceIndexB < 0 || faceIndexB >= brep.Faces.Count)
                return [];

            var faceA = brep.Faces[faceIndexA];
            var faceB = brep.Faces[faceIndexB];

            if (faceA.Surface is null || faceB.Surface is null)
                return [];

            // 面包围盒快速排除
            var bboxA = faceA.GetBoundingBox(true);
            var bboxB = faceB.GetBoundingBox(true);
            if (!bboxA.Intersects(bboxB))
                return [];

            return ComputeSurfaceSurfaceIntersectionPoints(faceA.Surface, faceB.Surface);
        }

        /// <summary>
        /// 完整Brep自交检测
        /// 检查所有面对之间的交点和每个环内的Trim自交
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <returns>自交信息列表</returns>
        public static List<SelfIntersectionInfo> DetectBrepSelfIntersections(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var results = new List<SelfIntersectionInfo>();

            // 1. 检测每个环内的Trim自交
            for (int loopIdx = 0; loopIdx < brep.Loops.Count; loopIdx++)
            {
                var wireIntersections = DetectWireSelfIntersection(brep, loopIdx);
                if (wireIntersections.Count == 0)
                    continue;

                var loop = brep.Loops[loopIdx];
                var info = new SelfIntersectionInfo
                {
                    FaceIndexA = loop.FaceIndex,
                    FaceIndexB = loop.FaceIndex,
                    Type = SelfIntersectionType.WireSelfIntersect
                };

                foreach (var (_, _, pt) in wireIntersections)
                {
                    info.IntersectionPoints.Add(pt);
                }

                results.Add(info);
            }

            // 2. 检测所有面对之间的交点
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                for (int j = i + 1; j < brep.Faces.Count; j++)
                {
                    // 面包围盒快速排除
                    var faceA = brep.Faces[i];
                    var faceB = brep.Faces[j];
                    if (faceA.Surface is null || faceB.Surface is null)
                        continue;

                    var bboxA = faceA.GetBoundingBox(true);
                    var bboxB = faceB.GetBoundingBox(true);
                    if (!bboxA.Intersects(bboxB))
                        continue;

                    var intersectionPoints = ComputeSurfaceSurfaceIntersectionPoints(faceA.Surface, faceB.Surface);
                    if (intersectionPoints.Count == 0)
                        continue;

                    results.Add(new SelfIntersectionInfo
                    {
                        FaceIndexA = i,
                        FaceIndexB = j,
                        IntersectionPoints = intersectionPoints,
                        Type = SelfIntersectionType.FaceIntersect
                    });
                }
            }

            return results;
        }

        /// <summary>
        /// 计算Trim的3D包围盒
        /// 通过底层边的3D曲线采样点计算包围盒
        /// </summary>
        private static BoundingBox ComputeTrimBoundingBox(Brep brep, int trimIndex)
        {
            var trim = brep.Trims[trimIndex];
            if (trim.EdgeIndex < 0 || trim.EdgeIndex >= brep.Edges.Count)
                return BoundingBox.Empty;

            var edge = brep.Edges[trim.EdgeIndex];
            if (edge.Curve is null)
                return BoundingBox.Empty;

            // 在曲线参数域上采样点来计算包围盒
            int sampleCount = 8;
            var points = new Point3d[sampleCount + 1];
            double t0 = edge.Domain.T0;
            double t1 = edge.Domain.T1;
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = t0 + (t1 - t0) * i / sampleCount;
                points[i] = edge.Curve.PointAt(t);
            }

            return new BoundingBox(points.AsSpan());
        }

        /// <summary>
        /// 判断两个Trim是否为相邻Trim
        /// 相邻Trim共享一个顶点，在公共顶点处的相交是合法的
        /// 参考OCCT BRepCheck_Wire中相邻边的排除逻辑
        /// </summary>
        private static bool AreAdjacentTrims(Brep brep, int trimIdxA, int trimIdxB)
        {
            var trimA = brep.Trims[trimIdxA];
            var trimB = brep.Trims[trimIdxB];

            // 两个Trim关联同一条边，视为相邻（同一条边的不同修剪）
            if (trimA.EdgeIndex == trimB.EdgeIndex && trimA.EdgeIndex >= 0)
                return true;

            // 检查是否共享顶点：通过边的起止顶点判断
            if (trimA.EdgeIndex < 0 || trimA.EdgeIndex >= brep.Edges.Count ||
                trimB.EdgeIndex < 0 || trimB.EdgeIndex >= brep.Edges.Count)
                return false;

            var edgeA = brep.Edges[trimA.EdgeIndex];
            var edgeB = brep.Edges[trimB.EdgeIndex];

            // 共享任一顶点即为相邻
            return edgeA.StartVertex == edgeB.StartVertex ||
                   edgeA.StartVertex == edgeB.EndVertex ||
                   edgeA.EndVertex == edgeB.StartVertex ||
                   edgeA.EndVertex == edgeB.EndVertex;
        }

        /// <summary>
        /// 在2D参数域上检测两条Trim曲线的交叉
        /// 参考OCCT BRepCheck_Wire中使用2D参数域曲线求交的算法
        /// 先使用2D曲线求交，再将交点映射回3D空间
        /// </summary>
        private static List<Point3d> IntersectTrimCurves2d(Brep brep, int trimIdxA, int trimIdxB, double tolerance)
        {
            var results = new List<Point3d>();
            var trimA = brep.Trims[trimIdxA];
            var trimB = brep.Trims[trimIdxB];

            // 获取2D参数域曲线
            var curve2dA = trimA.TrimCurve2d;
            var curve2dB = trimB.TrimCurve2d;

            if (curve2dA is null || curve2dB is null)
            {
                // 2D曲线不可用时，回退到3D曲线求交
                return IntersectTrimCurves3d(brep, trimIdxA, trimIdxB, tolerance);
            }

            // 在2D参数域上求交
            var intersections2d = Intersection.CurveCurve(curve2dA, curve2dB, tolerance);
            if (intersections2d is null || intersections2d.Count == 0)
                return results;

            // 获取Trim所属面的曲面，用于将2D交点映射回3D空间
            int faceIndex = trimA.FaceIndex;
            if (faceIndex < 0 || faceIndex >= brep.Faces.Count)
                return results;

            var face = brep.Faces[faceIndex];
            if (face.Surface is null)
                return results;

            // 将2D交点映射到3D空间
            for (int i = 0; i < intersections2d.Count; i++)
            {
                var evt = intersections2d[i];
                if (evt.IsPoint)
                {
                    // 点相交：使用参数A在曲面上求3D点
                    double u = evt.ParameterA;
                    // 2D曲线的参数对应曲面参数，需要从2D曲线获取UV坐标
                    Point3d uvPoint = curve2dA.PointAt(u);
                    Point3d pt3d = face.Surface.PointAt(uvPoint.X, uvPoint.Y);
                    results.Add(pt3d);
                }
                else if (evt.IsOverlap)
                {
                    // 重叠区间：取重叠区间的中点
                    double midParamA = 0.5 * (evt.OverlapStartParameterA + evt.OverlapEndParameterA);
                    Point3d uvPoint = curve2dA.PointAt(midParamA);
                    Point3d pt3d = face.Surface.PointAt(uvPoint.X, uvPoint.Y);
                    results.Add(pt3d);
                }
            }

            return results;
        }

        /// <summary>
        /// 在3D空间中检测两条Trim曲线的交叉（2D曲线不可用时的回退方案）
        /// 使用底层边的3D曲线进行求交
        /// </summary>
        private static List<Point3d> IntersectTrimCurves3d(Brep brep, int trimIdxA, int trimIdxB, double tolerance)
        {
            var results = new List<Point3d>();
            var trimA = brep.Trims[trimIdxA];
            var trimB = brep.Trims[trimIdxB];

            if (trimA.EdgeIndex < 0 || trimA.EdgeIndex >= brep.Edges.Count ||
                trimB.EdgeIndex < 0 || trimB.EdgeIndex >= brep.Edges.Count)
                return results;

            var curveA = brep.Edges[trimA.EdgeIndex].Curve;
            var curveB = brep.Edges[trimB.EdgeIndex].Curve;

            if (curveA is null || curveB is null)
                return results;

            var intersections = Intersection.CurveCurve(curveA, curveB, tolerance);
            if (intersections is null || intersections.Count == 0)
                return results;

            for (int i = 0; i < intersections.Count; i++)
            {
                var evt = intersections[i];
                if (evt.IsPoint)
                {
                    // 点相交取两个交点的中点
                    Point3d midPt = new(
                        0.5 * (evt.PointA.X + evt.PointB.X),
                        0.5 * (evt.PointA.Y + evt.PointB.Y),
                        0.5 * (evt.PointA.Z + evt.PointB.Z));
                    results.Add(midPt);
                }
                else if (evt.IsOverlap)
                {
                    // 重叠区间取中点
                    Point3d midPt = new(
                        0.5 * (evt.OverlapStartA.X + evt.OverlapEndA.X),
                        0.5 * (evt.OverlapStartA.Y + evt.OverlapEndA.Y),
                        0.5 * (evt.OverlapStartA.Z + evt.OverlapEndA.Z));
                    results.Add(midPt);
                }
            }

            return results;
        }

        /// <summary>
        /// 计算两个曲面之间的交点
        /// 使用采样投影法：在曲面A上均匀采样点，投影到曲面B上，
        /// 距离小于容差的点即为交点
        /// </summary>
        private static List<Point3d> ComputeSurfaceSurfaceIntersectionPoints(Surface surfaceA, Surface surfaceB)
        {
            var results = new List<Point3d>();
            double tolerance = GeometryMath.SqrtEpsilon;

            int resolution = 16;
            Interval domainUA = surfaceA.DomainU;
            Interval domainVA = surfaceA.DomainV;

            for (int i = 0; i < resolution; i++)
            {
                for (int j = 0; j < resolution; j++)
                {
                    double uA = domainUA.ParameterAt((double)i / resolution);
                    double vA = domainVA.ParameterAt((double)j / resolution);
                    Point3d ptA = surfaceA.PointAt(uA, vA);

                    // 将曲面A上的采样点投影到曲面B上
                    if (surfaceB.ClosestPointTo(ptA, out double uB, out double vB, tolerance))
                    {
                        Point3d closestB = surfaceB.PointAt(uB, vB);
                        double distance = ptA.DistanceTo(closestB);

                        // 距离小于容差倍数的点视为交点
                        if (distance < tolerance * 10)
                        {
                            // 取两点中点作为交点
                            Point3d midPoint = new(
                                0.5 * (ptA.X + closestB.X),
                                0.5 * (ptA.Y + closestB.Y),
                                0.5 * (ptA.Z + closestB.Z));
                            results.Add(midPoint);
                        }
                    }
                }
            }

            // 对交点进行去重：合并距离过近的交点
            return DeduplicatePoints(results, tolerance);
        }

        /// <summary>
        /// 对交点列表进行去重
        /// 合并距离小于容差的重复交点
        /// </summary>
        private static List<Point3d> DeduplicatePoints(List<Point3d> points, double tolerance)
        {
            if (points.Count <= 1)
                return points;

            var deduplicated = new List<Point3d>();
            double sqTolerance = tolerance * tolerance;

            for (int i = 0; i < points.Count; i++)
            {
                bool isDuplicate = false;
                for (int j = 0; j < deduplicated.Count; j++)
                {
                    double dx = points[i].X - deduplicated[j].X;
                    double dy = points[i].Y - deduplicated[j].Y;
                    double dz = points[i].Z - deduplicated[j].Z;
                    if (dx * dx + dy * dy + dz * dz < sqTolerance)
                    {
                        isDuplicate = true;
                        break;
                    }
                }

                if (!isDuplicate)
                    deduplicated.Add(points[i]);
            }

            return deduplicated;
        }
    }
}
