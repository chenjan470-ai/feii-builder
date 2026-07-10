using System;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 抛物线曲线
    /// 对标 Rhino.Geometry.Parabola 和 OCCT Geom_Parabola
    /// 抛物线是圆锥曲线的一种，离心率=1
    /// 标准方程：y² = 4ax（焦点在x轴）
    /// </summary>
    public class ParabolaCurve
    {
        private double _focalDistance = 1.0; // 焦距（焦点到顶点的距离）
        private Plane _plane = Plane.WorldXY; // 抛物线所在平面
        private Interval _domain = new Interval(0, 1); // 参数域

        /// <summary>焦距（焦点到顶点的距离）</summary>
        public double FocalDistance { get => _focalDistance; set => _focalDistance = Math.Max(1e-10, value); }

        /// <summary>抛物线所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>参数域</summary>
        public Interval Domain { get => _domain; set => _domain = value; }

        /// <summary>焦点位置</summary>
        public Point3d Focus => _plane.Origin + _plane.XAxis * _focalDistance;

        /// <summary>顶点位置</summary>
        public Point3d Vertex => _plane.Origin;

        /// <summary>准线（抛物线的定义直线）</summary>
        public Line Directrix => new Line(
            _plane.Origin - _plane.XAxis * _focalDistance,
            _plane.Origin - _plane.XAxis * _focalDistance + _plane.YAxis);

        /// <summary>
        /// 构造抛物线曲线
        /// </summary>
        public ParabolaCurve() { }

        /// <summary>
        /// 构造抛物线曲线
        /// </summary>
        /// <param name="focalDistance">焦距</param>
        /// <param name="plane">抛物线所在平面</param>
        public ParabolaCurve(double focalDistance, Plane plane)
        {
            _focalDistance = Math.Max(1e-10, focalDistance);
            _plane = plane;
        }

        /// <summary>
        /// 从焦点和顶点创建抛物线
        /// </summary>
        /// <param name="focus">焦点</param>
        /// <param name="vertex">顶点</param>
        /// <returns>抛物线曲线</returns>
        public static Result<ParabolaCurve> CreateFromFocusAndVertex(Point3d focus, Point3d vertex)
        {
            if (focus.DistanceTo(vertex) < 1e-10)
                return Result<ParabolaCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "焦点和顶点不能重合");

            var focalDistance = focus.DistanceTo(vertex);
            var direction = (focus - vertex).Normalized;
            var perpendicular = Vector3d.ZAxis; // 默认垂直方向

            // 如果方向接近Z轴，使用X轴作为垂直方向
            if (Math.Abs(direction.Dot(Vector3d.ZAxis)) > 0.9)
            {
                perpendicular = Vector3d.XAxis;
            }

            var yAxis = direction.Cross(perpendicular).Normalized;
            var xAxis = yAxis.Cross(direction).Normalized;

            var plane = new Plane(vertex, xAxis, yAxis);

            return Result<ParabolaCurve>.Success(new ParabolaCurve(focalDistance, plane));
        }

        /// <summary>
        /// 从顶点和两个点创建抛物线
        /// 抛物线通过这三个点
        /// </summary>
        /// <param name="vertex">顶点</param>
        /// <param name="point1">第一个点</param>
        /// <param name="point2">第二个点</param>
        /// <returns>抛物线曲线</returns>
        public static Result<ParabolaCurve> CreateFromThreePoints(Point3d vertex, Point3d point1, Point3d point2)
        {
            // 计算抛物线平面
            var v1 = point1 - vertex;
            var v2 = point2 - vertex;

            if (v1.Length < 1e-10 || v2.Length < 1e-10)
                return Result<ParabolaCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "点不能与顶点重合");

            var normal = v1.Cross(v2).Normalized;
            if (normal.Length < 1e-10)
                return Result<ParabolaCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "三点共线，无法确定平面");

            var xAxis = v1.Normalized;
            var yAxis = normal.Cross(xAxis).Normalized;

            var plane = new Plane(vertex, xAxis, yAxis);

            // 计算焦距（使用抛物线方程拟合）
            // 抛物线方程：y² = 4ax，其中a是焦距
            // 对于点(x, y)，有 y² = 4ax，所以 a = y² / (4x)

            // 将点转换到平面坐标系（手动计算局部坐标）
            var relP1 = point1 - vertex;
            var relP2 = point2 - vertex;
            
            // 计算在平面坐标系中的坐标
            double localX1 = relP1.Dot(xAxis);
            double localY1 = relP1.Dot(yAxis);
            double localX2 = relP2.Dot(xAxis);
            double localY2 = relP2.Dot(yAxis);

            // 使用两个点计算焦距的平均值
            double a1 = localY1 * localY1 / (4 * localX1);
            double a2 = localY2 * localY2 / (4 * localX2);

            double focalDistance = (a1 + a2) / 2;

            if (focalDistance < 1e-10)
                return Result<ParabolaCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "无法计算有效的焦距");

            return Result<ParabolaCurve>.Success(new ParabolaCurve(focalDistance, plane));
        }

        /// <summary>
        /// 将抛物线转换为NURBS曲线
        /// 抛物线可以用2阶NURBS曲线精确表示
        /// </summary>
        /// <returns>NURBS曲线</returns>
        public NurbsCurve ToNurbsCurve()
        {
            // 抛物线的NURBS表示
            // 使用抛物线的参数化：x = at², y = 2at
            // 其中a是焦距，t是参数

            // 构建控制点
            // 抛物线可以用3个控制点的2阶NURBS曲线表示
            // 控制点：P0 = (0, 0), P1 = (a, a), P2 = (0, 4a)（在局部坐标系）

            // 计算抛物线的范围
            double t0 = _domain.T0;
            double t1 = _domain.T1;

            // 使用更大的范围来表示抛物线
            double range = Math.Max(Math.Abs(t0), Math.Abs(t1)) * 2;
            range = Math.Max(range, _focalDistance * 4);

            // 构建控制点（在局部坐标系）
            var localPoints = new List<Point3d>
            {
                new Point3d(0, 0, 0), // 顶点
                new Point3d(_focalDistance, range / 2, 0), // 中间点
                new Point3d(0, range, 0) // 远端点
            };

            // 转换到世界坐标系并构建ControlPoint列表
            var controlPoints = new List<ControlPoint>();
            foreach (var pt in localPoints)
            {
                var worldPt = _plane.PointAt(pt.X, pt.Y);
                controlPoints.Add(new ControlPoint(worldPt, 1.0));
            }

            // 构建2阶NURBS曲线
            int degree = 2;

            // 构建节点向量
            var knots = new List<double>();
            knots.Add(0); knots.Add(0); knots.Add(0); // 起始节点（重复degree+1次）
            knots.Add(1); knots.Add(1); knots.Add(1); // 结束节点（重复degree+1次）

            // 创建NURBS曲线
            var nurbsCurve = new NurbsCurve(degree, knots, controlPoints);

            return nurbsCurve;
        }

        /// <summary>
        /// 在指定参数处计算抛物线点
        /// 参数化：x = at², y = 2at
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>点位置</returns>
        public Point3d PointAt(double t)
        {
            // 抛物线参数化
            double x = _focalDistance * t * t;
            double y = 2 * _focalDistance * t;

            // 转换到世界坐标系
            return _plane.PointAt(x, y);
        }

        /// <summary>
        /// 在指定参数处计算抛物线切线
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>切线向量</returns>
        public Vector3d TangentAt(double t)
        {
            // 抛物线切线：dx/dt = 2at, dy/dt = 2a
            double dx = 2 * _focalDistance * t;
            double dy = 2 * _focalDistance;

            // 转换到世界坐标系
            var tangent = _plane.XAxis * dx + _plane.YAxis * dy;
            return tangent.Normalized;
        }

        /// <summary>
        /// 计算抛物线的长度（近似）
        /// </summary>
        /// <returns>长度</returns>
        public double GetLength()
        {
            // 抛物线弧长公式（近似）
            // L = a * (sqrt(1 + 4t²) + t * ln(t + sqrt(1 + 4t²)))
            double t = _domain.Length;
            double a = _focalDistance;

            double sqrtTerm = Math.Sqrt(1 + 4 * t * t);
            double length = a * (sqrtTerm + t * Math.Log(t + sqrtTerm));

            return length;
        }
    }
}