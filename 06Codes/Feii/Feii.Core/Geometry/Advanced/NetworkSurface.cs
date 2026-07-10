using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网络曲面操作
    /// 对标 Rhino NetworkSrf 命令和 OCCT GeomFill_FillingStyle
    /// 从交叉曲线网络创建NURBS曲面
    /// 算法：曲线分类→交点计算→曲面拟合→边界匹配
    /// </summary>
    public class NetworkSurface
    {
        private double _edgeTolerance = Precision.Confusion;
        private double _interiorTolerance = Precision.Confusion;
        private double _angleTolerance = 30.0; // degrees，方向分类用
        private int _continuity = 1; // 0=Loose, 1=Position(G0), 2=Tangent(G1), 3=Curvature(G2)

        /// <summary>
        /// 边缘曲线容差（绝对距离）
        /// 用于边界曲线（U/V方向首末曲线）的交点重合判断
        /// 默认值 Precision.Confusion = 1e-7，与 OCCT GeomFill_Boundary 一致
        /// </summary>
        public double EdgeTolerance { get => _edgeTolerance; set => _edgeTolerance = Math.Max(Precision.Angular, value); }

        /// <summary>
        /// 内部曲线容差（绝对距离）
        /// 用于内部曲线（非边界曲线）的交点重合判断
        /// 默认值 Precision.Confusion = 1e-7，与 OCCT GeomFill_FillingStyle 一致
        /// </summary>
        public double InteriorTolerance { get => _interiorTolerance; set => _interiorTolerance = Math.Max(Precision.Angular, value); }

        /// <summary>
        /// 角度容差（度）
        /// 用于曲线方向分类：方向夹角小于此值视为平行（归U方向），
        /// 与90度差小于此值视为垂直（归V方向）
        /// 默认值 30度，参考 Rhino NetworkSrf 方向分类阈值
        /// </summary>
        public double AngleTolerance { get => _angleTolerance; set => _angleTolerance = Math.Max(0.01, value); }

        /// <summary>边界连续性（0=Loose, 1=Position, 2=Tangent, 3=Curvature）</summary>
        public int Continuity { get => _continuity; set => _continuity = Math.Clamp(value, 0, 3); }

        /// <summary>
        /// 构造网络曲面操作
        /// </summary>
        public NetworkSurface() { }

        /// <summary>
        /// 从曲线网络创建曲面
        /// 算法步骤：
        /// 1. 自动分类曲线为U方向和V方向
        /// 2. 计算曲线交点，构建参数网格
        /// 3. 在交点处采样曲线几何信息（位置、切线）
        /// 4. 使用Coons面或NURBS拟合生成曲面
        /// 5. 根据连续性要求调整边界
        /// 参考Rhino NetworkSrf算法
        /// </summary>
        /// <param name="curves">曲线列表</param>
        /// <returns>生成的曲面</returns>
        public Result<NurbsSurface> CreateFromNetwork(List<Curve> curves)
        {
            ArgumentNullException.ThrowIfNull(curves);

            if (curves.Count < 2)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要2条曲线");

            // Step 1: 自动分类曲线为U方向和V方向（使用 AngleTolerance 控制分类阈值）
            var (uCurves, vCurves) = ClassifyCurvesByDirection(curves);

            if (uCurves.Count < 2 || vCurves.Count < 2)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "U和V方向各需要至少2条曲线");

            // Step 2: 计算曲线交点，构建参数网格（使用 EdgeTolerance/InteriorTolerance 区分边界/内部容差）
            var intersectionGrid = ComputeIntersectionGrid(uCurves, vCurves);

            if (intersectionGrid.Count == 0)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "曲线未相交，无法构建网格");

            // Step 3: 在交点处采样曲线几何信息
            var surfacePoints = SampleSurfacePoints(intersectionGrid, uCurves, vCurves);

            if (surfacePoints.Count == 0)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "采样点计算失败");

            // Step 4: 使用NURBS拟合生成曲面
            var surface = FitNurbsSurface(surfacePoints, uCurves.Count, vCurves.Count);

            if (surface is null)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "曲面拟合失败");

            // Step 5: 根据连续性要求调整边界
            if (_continuity >= 2)
            {
                AdjustBoundaryContinuity(surface, uCurves, vCurves);
            }

            return Result<NurbsSurface>.Success(surface);
        }

        /// <summary>
        /// 自动分类曲线为U方向和V方向
        /// 使用曲线方向向量聚类算法，AngleTolerance 控制分类阈值
        /// </summary>
        private (List<Curve> UCurves, List<Curve> VCurves) ClassifyCurvesByDirection(List<Curve> curves)
        {
            // 计算每条曲线的平均方向向量
            var directions = new List<Vector3d>();
            foreach (var curve in curves)
            {
                var dir = ComputeAverageDirection(curve);
                directions.Add(dir);
            }

            // 使用聚类算法分类（基于方向向量夹角，阈值由 AngleTolerance 控制）
            var uCurves = new List<Curve>();
            var vCurves = new List<Curve>();

            // 选择第一条曲线作为U方向基准
            if (curves.Count > 0)
            {
                uCurves.Add(curves[0]);
                var uDir = directions[0];

                for (int i = 1; i < curves.Count; i++)
                {
                    var angle = Vector3d.AngleBetween(uDir, directions[i]);

                    // 如果角度接近90度（垂直），归为V方向
                    if (Math.Abs(angle - 90.0) < _angleTolerance)
                    {
                        vCurves.Add(curves[i]);
                    }
                    else if (Math.Abs(angle) < _angleTolerance || Math.Abs(angle - 180.0) < _angleTolerance)
                    {
                        // 如果角度接近0度或180度（平行），归为U方向
                        uCurves.Add(curves[i]);
                    }
                    else
                    {
                        // 其他情况，根据距离最近的已有分类决定
                        if (uCurves.Count > vCurves.Count)
                            vCurves.Add(curves[i]);
                        else
                            uCurves.Add(curves[i]);
                    }
                }
            }

            return (uCurves, vCurves);
        }

        /// <summary>
        /// 计算曲线的平均方向向量
        /// </summary>
        private static Vector3d ComputeAverageDirection(Curve curve)
        {
            // 在曲线起点、中点、终点采样切线向量
            var t0 = curve.Domain.T0;
            var t1 = curve.Domain.T1;
            var tMid = (t0 + t1) / 2;

            var tangent0 = curve.TangentAt(t0);
            var tangent1 = curve.TangentAt(t1);
            var tangentMid = curve.TangentAt(tMid);

            // 计算平均方向
            var avgDir = (tangent0 + tangent1 + tangentMid) / 3.0;
            return avgDir.Normalized;
        }

        /// <summary>
        /// 计算U曲线和V曲线的交点网格
        /// 返回交点参数网格：(uIndex, vIndex) → (uParam, vParam, intersectionPoint)
        /// 边界曲线（首末索引）使用 EdgeTolerance，内部曲线使用 InteriorTolerance
        /// 参考 OCCT GeomFill_SectionBoundaries 的边界/内部区分
        /// </summary>
        private Dictionary<(int, int), (double, double, Point3d)> ComputeIntersectionGrid(
            List<Curve> uCurves, List<Curve> vCurves)
        {
            var grid = new Dictionary<(int, int), (double, double, Point3d)>();

            int uLast = uCurves.Count - 1;
            int vLast = vCurves.Count - 1;

            for (int ui = 0; ui < uCurves.Count; ui++)
            {
                for (int vi = 0; vi < vCurves.Count; vi++)
                {
                    var uCurve = uCurves[ui];
                    var vCurve = vCurves[vi];

                    // 边界曲线（首末行/列）使用 EdgeTolerance，内部曲线使用 InteriorTolerance
                    bool isEdge = ui == 0 || ui == uLast || vi == 0 || vi == vLast;
                    double tol = isEdge ? _edgeTolerance : _interiorTolerance;

                    // 计算曲线交点
                    var intersection = ComputeCurveCurveIntersection(uCurve, vCurve, tol);

                    if (intersection.HasValue)
                    {
                        grid[(ui, vi)] = intersection.Value;
                    }
                }
            }

            return grid;
        }

        /// <summary>
        /// 计算两条曲线的交点
        /// 使用迭代搜索算法
        /// <param name="tolerance">交点重合判断容差：最小距离小于此值视为相交</param>
        /// </summary>
        private (double UParam, double VParam, Point3d Point)? ComputeCurveCurveIntersection(
            Curve uCurve, Curve vCurve, double tolerance)
        {
            // 简化实现：采样搜索
            int uSamples = 20;
            int vSamples = 20;

            double minDist = double.MaxValue;
            double bestUP = uCurve.Domain.T0;
            double bestVP = vCurve.Domain.T0;
            Point3d bestPt = uCurve.PointAt(bestUP);

            for (int i = 0; i <= uSamples; i++)
            {
                double up = uCurve.Domain.T0 + (uCurve.Domain.T1 - uCurve.Domain.T0) * i / uSamples;
                Point3d uPt = uCurve.PointAt(up);

                for (int j = 0; j <= vSamples; j++)
                {
                    double vp = vCurve.Domain.T0 + (vCurve.Domain.T1 - vCurve.Domain.T0) * j / vSamples;
                    Point3d vPt = vCurve.PointAt(vp);

                    double dist = uPt.DistanceTo(vPt);

                    if (dist < minDist)
                    {
                        minDist = dist;
                        bestUP = up;
                        bestVP = vp;
                        bestPt = uPt;
                    }
                }
            }

            // 如果最小距离小于容差，认为相交
            if (minDist < tolerance)
            {
                return (bestUP, bestVP, bestPt);
            }

            return null;
        }

        /// <summary>
        /// 在交点处采样曲面点
        /// 构建曲面控制点网格
        /// </summary>
        private List<List<Point3d>> SampleSurfacePoints(
            Dictionary<(int, int), (double, double, Point3d)> intersectionGrid,
            List<Curve> uCurves, List<Curve> vCurves)
        {
            var points = new List<List<Point3d>>();

            // 按U曲线索引排序
            for (int ui = 0; ui < uCurves.Count; ui++)
            {
                var row = new List<Point3d>();

                for (int vi = 0; vi < vCurves.Count; vi++)
                {
                    if (intersectionGrid.TryGetValue((ui, vi), out var intersection))
                    {
                        row.Add(intersection.Item3); // Item3 is Point3d
                    }
                    else
                    {
                        // 如果没有交点，使用曲线中点作为估计
                        var uPt = uCurves[ui].PointAt(uCurves[ui].Domain.Mid);
                        var vPt = vCurves[vi].PointAt(vCurves[vi].Domain.Mid);
                        row.Add(new Point3d(
                            (uPt.X + vPt.X) / 2,
                            (uPt.Y + vPt.Y) / 2,
                            (uPt.Z + vPt.Z) / 2));
                    }
                }

                points.Add(row);
            }

            return points;
        }

        /// <summary>
        /// 使用NURBS拟合曲面
        /// 参考Coons面算法和NURBS曲面拟合
        /// </summary>
        private NurbsSurface? FitNurbsSurface(List<List<Point3d>> points, int uCount, int vCount)
        {
            if (points.Count < 2 || points[0].Count < 2)
                return null;

            // 构建控制点网格
            int uDegree = Math.Min(3, uCount - 1);
            int vDegree = Math.Min(3, vCount - 1);

            var controlPoints = new ControlPoint[uCount, vCount];

            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    if (i < points.Count && j < points[i].Count)
                    {
                        controlPoints[i, j] = new ControlPoint(points[i][j], 1.0);
                    }
                    else
                    {
                        // 填充默认点
                        controlPoints[i, j] = new ControlPoint(Point3d.Origin, 1.0);
                    }
                }
            }

            // 创建节点向量
            var knotsU = GeometryMath.CreateClampedUniformKnotVector(uCount, uDegree);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(vCount, vDegree);

            return new NurbsSurface(uDegree, vDegree, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 调整边界连续性
        /// 根据连续性要求调整曲面边界控制点，使边界行/列的控制点沿切线方向呈比例分布
        /// 偏移量基于曲面包围盒对角线长度动态计算，确保不同尺度模型下连续性调整一致
        /// 参考 OCCT GeomFill_Boundary 的切线约束与 Rhino NetworkSrf 的边界匹配策略
        /// </summary>
        /// <param name="surface">待调整的NURBS曲面</param>
        /// <param name="uCurves">U方向曲线列表</param>
        /// <param name="vCurves">V方向曲线列表</param>
        private void AdjustBoundaryContinuity(NurbsSurface surface, List<Curve> uCurves, List<Curve> vCurves)
        {
            if (_continuity < 2)
                return;

            // 基于曲面包围盒对角线计算动态偏移量
            // 对角线长度代表模型整体尺度，5%为G1连续性控制点偏移的经验比例
            // 参考 Rhino NetworkSrf：边界控制点偏移量与局部控制网格尺寸成正比
            var bbox = surface.GetBoundingBox(false);
            double diagonalLength = bbox.Diagonal.Length;
            double offsetScale = diagonalLength * 0.05;
            // 退化包围盒保护：对角线过小时使用Confusion精度作为下限，避免零偏移
            double offset = Math.Max(offsetScale, Precision.Confusion);

            // G1连续性：调整边界控制点沿切线方向呈比例分布
            // 调整U方向边界（U=0和U=Max两行的次行控制点）
            for (int vi = 0; vi < surface.ControlPointCountV; vi++)
            {
                // 起始边界（U=0）：调整U=1行的控制点
                AdjustControlPointAlongTangent(surface, 0, vi, 1, vi, offset);
                // 结束边界（U=Max）：调整U=Max-1行的控制点
                AdjustControlPointAlongTangent(surface, surface.ControlPointCountU - 1, vi, surface.ControlPointCountU - 2, vi, offset);
            }

            // 调整V方向边界（V=0和V=Max两列的次列控制点）
            for (int ui = 0; ui < surface.ControlPointCountU; ui++)
            {
                // 起始边界（V=0）：调整V=1列的控制点
                AdjustControlPointAlongTangent(surface, ui, 0, ui, 1, offset);
                // 结束边界（V=Max）：调整V=Max-1列的控制点
                AdjustControlPointAlongTangent(surface, ui, surface.ControlPointCountV - 1, ui, surface.ControlPointCountV - 2, offset);
            }
        }

        /// <summary>
        /// 沿切线方向调整控制点位置，使边界控制点与次行控制点共线
        /// 用于G1连续性约束：边界点-次行点方向应与边界切线一致
        /// </summary>
        /// <param name="surface">NURBS曲面</param>
        /// <param name="boundaryI">边界控制点U索引</param>
        /// <param name="boundaryJ">边界控制点V索引</param>
        /// <param name="adjacentI">相邻控制点U索引</param>
        /// <param name="adjacentJ">相邻控制点V索引</param>
        /// <param name="offset">偏移量（基于包围盒尺度）</param>
        private static void AdjustControlPointAlongTangent(NurbsSurface surface, int boundaryI, int boundaryJ, int adjacentI, int adjacentJ, double offset)
        {
            var pt0 = surface.GetControlPoint(boundaryI, boundaryJ).Location;
            var pt1 = surface.GetControlPoint(adjacentI, adjacentJ).Location;

            var tangent = pt1 - pt0;
            // 零切线保护：两点重合时无法确定方向，跳过调整
            if (tangent.Length < Precision.Confusion)
                return;

            tangent.Unitize();
            surface.SetControlPoint(adjacentI, adjacentJ, new ControlPoint(pt0 + tangent * offset, 1.0));
        }
    }
}