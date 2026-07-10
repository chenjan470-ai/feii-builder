using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep截面操作
    /// 对标 OCCT BRepAlgoAPI_Section 和 RhinoCommon Brep.CreateContourCurves
    /// 计算Brep与平面的交线，生成连续的截面轮廓曲线
    /// </summary>
    public class BrepSection
    {
        private double _tolerance = 1e-6;

        /// <summary>截面容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(value, 1e-12); }

        /// <summary>
        /// 计算Brep与平面的截面曲线
        /// 对每个面分别计算曲面-平面交线，然后将交线连接成连续的轮廓曲线
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="plane">截面平面</param>
        /// <returns>截面曲线列表（每条曲线是一个连续的截面轮廓）</returns>
        public List<Curve> ComputeSection(Brep brep, Plane plane)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var segments = new List<SectionSegment>();

            // 对每个面计算曲面-平面交线段
            for (int i = 0; i < brep.Faces.Count; i++)
            {
                var face = brep.Faces[i];
                if (face.Surface is null) continue;

                var faceSegments = ComputeFaceSectionSegments(face, plane);
                segments.AddRange(faceSegments);
            }

            if (segments.Count == 0)
                return [];

            // 将线段连接成连续的轮廓曲线
            return ConnectSegmentsIntoCurves(segments);
        }

        /// <summary>
        /// 计算单个面与平面的截面线段
        /// 使用自适应曲面细分法，在参数域中追踪交线
        /// </summary>
        private List<SectionSegment> ComputeFaceSectionSegments(BrepFace face, Plane plane)
        {
            var segments = new List<SectionSegment>();
            var surface = face.Surface!;

            // 自适应细分追踪交线
            var intersectionPoints = TraceSurfacePlaneIntersection(surface, plane);

            if (intersectionPoints.Count < 2)
                return segments;

            // 将交点按连接顺序组成线段
            for (int i = 0; i < intersectionPoints.Count - 1; i++)
            {
                double dist = intersectionPoints[i].DistanceTo(intersectionPoints[i + 1]);
                if (dist > _tolerance)
                {
                    segments.Add(new SectionSegment
                    {
                        Start = intersectionPoints[i],
                        End = intersectionPoints[i + 1],
                        FaceIndex = face.FaceIndex
                    });
                }
            }

            return segments;
        }

        /// <summary>
        /// 自适应追踪曲面与平面的交线
        /// 在参数域上递归细分，找到跨越平面的网格边，追踪交线
        /// 参考 OCCT IntPatch 和 Blender 的 mesh intersection 方法
        /// </summary>
        private List<Point3d> TraceSurfacePlaneIntersection(Surface surface, Plane plane)
        {
            int resolution = 32; // 初始细分精度
            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;

            // 计算参数域网格点的平面距离
            int uCount = resolution + 1;
            int vCount = resolution + 1;
            var distances = new double[uCount, vCount];
            var points = new Point3d[uCount, vCount];

            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    double u = domainU.ParameterAt((double)i / resolution);
                    double v = domainV.ParameterAt((double)j / resolution);
                    Point3d pt = surface.PointAt(u, v);
                    points[i, j] = pt;
                    distances[i, j] = plane.DistanceTo(pt);
                }
            }

            // 追踪交线：从跨越平面的网格边开始
            var visited = new HashSet<(int, int, int, int)>(); // (i1,j1,i2,j2) 已访问边
            var contourPoints = new List<Point3d>();

            for (int i = 0; i < resolution; i++)
            {
                for (int j = 0; j < resolution; j++)
                {
                    // 检查四边形的4条边是否跨越平面
                    TryTraceEdge(surface, plane, points, distances, i, j, i + 1, j, visited, contourPoints);
                    TryTraceEdge(surface, plane, points, distances, i + 1, j, i + 1, j + 1, visited, contourPoints);
                    TryTraceEdge(surface, plane, points, distances, i + 1, j + 1, i, j + 1, visited, contourPoints);
                    TryTraceEdge(surface, plane, points, distances, i, j + 1, i, j, visited, contourPoints);
                }
            }

            return contourPoints;
        }

        /// <summary>
        /// 尝试追踪一条网格边上的交点
        /// 如果边的两个端点在平面两侧，计算交点并添加到结果中
        /// </summary>
        private void TryTraceEdge(
            Surface surface, Plane plane,
            Point3d[,] points, double[,] distances,
            int i1, int j1, int i2, int j2,
            HashSet<(int, int, int, int)> visited,
            List<Point3d> contourPoints)
        {
            // 确保边的索引有序，避免重复访问
            var edgeKey = i1 < i2 || (i1 == i2 && j1 < j2)
                ? (i1, j1, i2, j2)
                : (i2, j2, i1, j1);

            if (visited.Contains(edgeKey)) return;
            visited.Add(edgeKey);

            double d1 = distances[i1, j1];
            double d2 = distances[i2, j2];

            // 检查是否跨越平面（符号不同）
            if (d1 * d2 >= 0)
            {
                // 同侧或一个在平面上，检查是否接近平面
                if (Math.Abs(d1) < _tolerance)
                    contourPoints.Add(points[i1, j1]);
                if (Math.Abs(d2) < _tolerance)
                    contourPoints.Add(points[i2, j2]);
                return;
            }

            // 线性插值求交点
            double t = d1 / (d1 - d2);
            Point3d intersection = points[i1, j1] + t * (points[i2, j2] - points[i1, j1]);

            // 用Newton迭代精化交点
            Point3d refined = RefineSurfacePlaneIntersection(surface, plane, intersection);
            contourPoints.Add(refined);
        }

        /// <summary>
        /// 用Newton迭代精化曲面-平面交点
        /// 在交点附近将曲面局部参数化，迭代求解精确交点
        /// </summary>
        private Point3d RefineSurfacePlaneIntersection(Surface surface, Plane plane, Point3d initialGuess)
        {
            // 使用曲面的ClosestPointTo找到最近的参数值
            if (!surface.ClosestPointTo(initialGuess, out double u, out double v, _tolerance))
                return initialGuess;

            // Newton迭代：最小化点到平面的距离
            for (int iter = 0; iter < 10; iter++)
            {
                Point3d pt = surface.PointAt(u, v);
                double dist = plane.DistanceTo(pt);

                if (Math.Abs(dist) < _tolerance * 0.01)
                    return pt;

                // 计算梯度方向（沿曲面移动以减小到平面的距离）
                double eps = 1e-7;
                Point3d ptU = surface.PointAt(u + eps, v);
                Point3d ptV = surface.PointAt(u, v + eps);

                double distU = plane.DistanceTo(ptU);
                double distV = plane.DistanceTo(ptV);

                double gradU = (distU - dist) / eps;
                double gradV = (distV - dist) / eps;

                double gradSq = gradU * gradU + gradV * gradV;
                if (gradSq < 1e-30) break;

                double step = dist / gradSq;
                u -= step * gradU;
                v -= step * gradV;

                // 限制参数在域内
                u = Math.Clamp(u, surface.DomainU.T0, surface.DomainU.T1);
                v = Math.Clamp(v, surface.DomainV.T0, surface.DomainV.T1);
            }

            return surface.PointAt(u, v);
        }

        /// <summary>
        /// 将截面线段连接成连续的轮廓曲线
        /// 使用端点匹配算法，将共享端点的线段连接成链
        /// </summary>
        private List<Curve> ConnectSegmentsIntoCurves(List<SectionSegment> segments)
        {
            if (segments.Count == 0) return [];

            var curves = new List<Curve>();
            var used = new bool[segments.Count];

            for (int startIdx = 0; startIdx < segments.Count; startIdx++)
            {
                if (used[startIdx]) continue;

                // 开始一条新的轮廓链
                var chain = new List<Point3d> { segments[startIdx].Start, segments[startIdx].End };
                used[startIdx] = true;

                // 向前延伸：寻找与链尾端点匹配的线段
                bool extended = true;
                while (extended)
                {
                    extended = false;
                    Point3d chainEnd = chain[^1];

                    for (int i = 0; i < segments.Count; i++)
                    {
                        if (used[i]) continue;

                        if (chainEnd.DistanceTo(segments[i].Start) < _tolerance * 10)
                        {
                            chain.Add(segments[i].End);
                            used[i] = true;
                            extended = true;
                            break;
                        }

                        if (chainEnd.DistanceTo(segments[i].End) < _tolerance * 10)
                        {
                            chain.Add(segments[i].Start);
                            used[i] = true;
                            extended = true;
                            break;
                        }
                    }
                }

                // 向后延伸：寻找与链首端点匹配的线段
                extended = true;
                while (extended)
                {
                    extended = false;
                    Point3d chainStart = chain[0];

                    for (int i = 0; i < segments.Count; i++)
                    {
                        if (used[i]) continue;

                        if (chainStart.DistanceTo(segments[i].End) < _tolerance * 10)
                        {
                            chain.Insert(0, segments[i].Start);
                            used[i] = true;
                            extended = true;
                            break;
                        }

                        if (chainStart.DistanceTo(segments[i].Start) < _tolerance * 10)
                        {
                            chain.Insert(0, segments[i].End);
                            used[i] = true;
                            extended = true;
                            break;
                        }
                    }
                }

                // 将链转换为曲线
                if (chain.Count >= 2)
                {
                    var curve = CurveFitting.Interpolate(chain);
                    curves.Add(curve);
                }
            }

            return curves;
        }

        /// <summary>
        /// 截面线段（内部使用）
        /// </summary>
        private struct SectionSegment
        {
            public Point3d Start;
            public Point3d End;
            public int FaceIndex;
        }
    }
}
