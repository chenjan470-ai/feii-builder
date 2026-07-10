using System;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 圆锥曲线
    /// 对标 Rhino.Geometry.ConicSection 和 OCCT Geom_Conic
    /// 圆锥曲线由rho值控制类型：
    /// - rho < 0.5: 椭圆（rho=0时为圆）
    /// - rho = 0.5: 抛物线
    /// - rho > 0.5: 双曲线
    /// </summary>
    public class ConicCurve
    {
        private double _rho = 0.5; // 圆锥曲线参数（0~1）
        private Point3d _startPoint = Point3d.Origin;
        private Point3d _endPoint = Point3d.Origin;
        private Point3d _apexPoint = Point3d.Origin; // 顶点/控制点
        private Plane _plane = Plane.WorldXY;

        /// <summary>圆锥曲线参数rho（0~1）</summary>
        /// <remarks>
        /// rho < 0.5: 椭圆
        /// rho = 0.5: 抛物线
        /// rho > 0.5: 双曲线
        /// </remarks>
        public double Rho { get => _rho; set => _rho = Math.Clamp(value, 0.0, 1.0); }

        /// <summary>起点</summary>
        public Point3d StartPoint { get => _startPoint; set => _startPoint = value; }

        /// <summary>终点</summary>
        public Point3d EndPoint { get => _endPoint; set => _endPoint = value; }

        /// <summary>顶点/控制点</summary>
        public Point3d ApexPoint { get => _apexPoint; set => _apexPoint = value; }

        /// <summary>圆锥曲线所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>圆锥曲线类型</summary>
        public ConicSectionType ConicType => GetConicType(_rho);

        /// <summary>
        /// 构造圆锥曲线
        /// </summary>
        public ConicCurve() { }

        /// <summary>
        /// 构造圆锥曲线
        /// </summary>
        /// <param name="rho">圆锥曲线参数</param>
        /// <param name="startPoint">起点</param>
        /// <param name="endPoint">终点</param>
        /// <param name="apexPoint">顶点</param>
        public ConicCurve(double rho, Point3d startPoint, Point3d endPoint, Point3d apexPoint)
        {
            _rho = Math.Clamp(rho, 0.0, 1.0);
            _startPoint = startPoint;
            _endPoint = endPoint;
            _apexPoint = apexPoint;

            // 计算平面
            CalculatePlane();
        }

        /// <summary>
        /// 从三点创建圆锥曲线
        /// </summary>
        /// <param name="startPoint">起点</param>
        /// <param name="apexPoint">顶点</param>
        /// <param name="endPoint">终点</param>
        /// <param name="rho">圆锥曲线参数</param>
        /// <returns>圆锥曲线</returns>
        public static Result<ConicCurve> CreateFromThreePoints(Point3d startPoint, Point3d apexPoint, Point3d endPoint, double rho)
        {
            // 验证三点不共线
            var v1 = apexPoint - startPoint;
            var v2 = endPoint - apexPoint;

            if (v1.Length < 1e-10 || v2.Length < 1e-10)
                return Result<ConicCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "点不能重合");

            var normal = v1.Cross(v2).Normalized;
            if (normal.Length < 1e-10)
                return Result<ConicCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "三点共线");

            return Result<ConicCurve>.Success(new ConicCurve(rho, startPoint, endPoint, apexPoint));
        }

        /// <summary>
        /// 从起点、终点和rho值创建圆锥曲线
        /// 顶点自动计算为起点和终点的中点上方
        /// </summary>
        /// <param name="startPoint">起点</param>
        /// <param name="endPoint">终点</param>
        /// <param name="rho">圆锥曲线参数</param>
        /// <param name="height">顶点高度（相对于起点终点连线）</param>
        /// <returns>圆锥曲线</returns>
        public static Result<ConicCurve> CreateFromTwoPoints(Point3d startPoint, Point3d endPoint, double rho, double height)
        {
            if (startPoint.DistanceTo(endPoint) < 1e-10)
                return Result<ConicCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "起点和终点不能重合");

            // 计算中点
            var midPoint = (startPoint + endPoint) / 2;

            // 计算方向向量
            var direction = (endPoint - startPoint).Normalized;
            var perpendicular = Vector3d.ZAxis;

            // 如果方向接近Z轴，使用X轴作为垂直方向
            if (Math.Abs(direction.Dot(Vector3d.ZAxis)) > 0.9)
            {
                perpendicular = Vector3d.XAxis;
            }

            // 计算顶点（在中点上方）
            var apexPoint = midPoint + perpendicular * height;

            return Result<ConicCurve>.Success(new ConicCurve(rho, startPoint, endPoint, apexPoint));
        }

        /// <summary>
        /// 根据rho值获取圆锥曲线类型
        /// </summary>
        private static ConicSectionType GetConicType(double rho)
        {
            if (rho < 0.5 - 1e-10)
                return ConicSectionType.Ellipse;
            else if (rho > 0.5 + 1e-10)
                return ConicSectionType.Hyperbola;
            else
                return ConicSectionType.Parabola;
        }

        /// <summary>
        /// 计算圆锥曲线所在平面
        /// </summary>
        private void CalculatePlane()
        {
            var v1 = _apexPoint - _startPoint;
            var v2 = _endPoint - _apexPoint;

            if (v1.Length < 1e-10 || v2.Length < 1e-10)
            {
                _plane = Plane.WorldXY;
                return;
            }

            var normal = v1.Cross(v2).Normalized;
            if (normal.Length < 1e-10)
            {
                _plane = Plane.WorldXY;
                return;
            }

            var xAxis = v1.Normalized;
            var yAxis = normal.Cross(xAxis).Normalized;

            _plane = new Plane(_startPoint, xAxis, yAxis);
        }

        /// <summary>
        /// 将圆锥曲线转换为NURBS曲线
        /// </summary>
        /// <returns>NURBS曲线</returns>
        public NurbsCurve ToNurbsCurve()
        {
            // 圆锥曲线的NURBS表示
            // 使用二次NURBS曲线（degree=2）表示圆锥曲线
            // 权重由rho值决定

            // 计算权重
            // 对于圆锥曲线，权重w1 = rho / (1 - rho)
            // 但需要特殊处理rho=0.5的情况（抛物线，权重=1）
            double w1;
            if (Math.Abs(_rho - 0.5) < 1e-10)
            {
                w1 = 1.0; // 抛物线权重为1
            }
            else
            {
                w1 = _rho / (1.0 - _rho);
            }

            // 构建控制点
            var controlPoints = new List<ControlPoint>
            {
                new ControlPoint(_startPoint, 1.0), // 起点，权重=1
                new ControlPoint(_apexPoint, w1),   // 顶点，权重=rho/(1-rho)
                new ControlPoint(_endPoint, 1.0)    // 终点，权重=1
            };

            // 构建2阶NURBS曲线
            int degree = 2;

            // 构建节点向量（均匀节点）
            var knots = new List<double>();
            knots.Add(0); knots.Add(0); knots.Add(0); // 起始节点（重复degree+1次）
            knots.Add(1); knots.Add(1); knots.Add(1); // 结束节点（重复degree+1次）

            // 创建NURBS曲线
            var nurbsCurve = new NurbsCurve(degree, knots, controlPoints);

            return nurbsCurve;
        }

        /// <summary>
        /// 在指定参数处计算圆锥曲线点
        /// </summary>
        /// <param name="t">参数值（0~1）</param>
        /// <returns>点位置</returns>
        public Point3d PointAt(double t)
        {
            // 使用NURBS曲线计算点
            var nurbsCurve = ToNurbsCurve();
            return nurbsCurve.PointAt(t);
        }

        /// <summary>
        /// 在指定参数处计算圆锥曲线切线
        /// </summary>
        /// <param name="t">参数值（0~1）</param>
        /// <returns>切线向量</returns>
        public Vector3d TangentAt(double t)
        {
            var nurbsCurve = ToNurbsCurve();
            return nurbsCurve.TangentAt(t);
        }

        /// <summary>
        /// 计算圆锥曲线的长度（近似）
        /// </summary>
        /// <returns>长度</returns>
        public double GetLength()
        {
            var nurbsCurve = ToNurbsCurve();
            return nurbsCurve.GetLength(nurbsCurve.Domain.T0, nurbsCurve.Domain.T1);
        }
    }
}