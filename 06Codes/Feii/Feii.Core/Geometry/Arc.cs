namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆弧
    /// 对标 Rhino.Geometry.Arc
    /// 由所在平面、半径和角度范围定义
    /// </summary>
    public struct Arc : IEquatable<Arc>, IEpsilonComparable<Arc>
    {
        private Plane _plane;
        private double _radius;
        private double _startAngle;
        private double _endAngle;
        private Interval _angleDomain;

        /// <summary>无效圆弧（半径为UnsetValue）</summary>
        public static Arc Unset => new Arc(Plane.Unset, GeometryMath.UnsetValue, Interval.Unset);

        /// <summary>圆弧所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>圆弧半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>起始角度（弧度）</summary>
        public double StartAngle { get => _startAngle; set => _startAngle = value; }

        /// <summary>终止角度（弧度）</summary>
        public double EndAngle { get => _endAngle; set => _endAngle = value; }

        /// <summary>角度域 [StartAngle, EndAngle]</summary>
        public Interval AngleDomain
        {
            get => _angleDomain;
            set { _angleDomain = value; _startAngle = value.T0; _endAngle = value.T1; }
        }

        /// <summary>圆弧是否有效</summary>
        public bool IsValid => _plane.IsValid && _radius > 0 && _angleDomain.IsValid && _angleDomain.Length > 0;

        /// <summary>是否为完整圆（角度范围2π）</summary>
        public bool IsCircle => IsValid && Math.Abs(_angleDomain.Length - GeometryMath.TwoPI) < GeometryMath.AngleEpsilon;

        /// <summary>圆心</summary>
        public Point3d Center => _plane.Origin;

        /// <summary>圆弧弧长</summary>
        public double Length => Math.Abs(_radius * _angleDomain.Length);

        /// <summary>完整圆周长（2πr）</summary>
        public double Circumference => GeometryMath.TwoPI * _radius;

        /// <summary>起点</summary>
        public Point3d StartPoint => PointAt(_startAngle);

        /// <summary>终点</summary>
        public Point3d EndPoint => PointAt(_endAngle);

        /// <summary>中点</summary>
        public Point3d MidPoint => PointAt((_startAngle + _endAngle) * 0.5);

        /// <summary>直径</summary>
        public double Diameter => 2.0 * _radius;

        /// <summary>
        /// 从平面、半径和角度域构造圆弧
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="radius">半径</param>
        /// <param name="angleDomain">角度域（弧度）</param>
        public Arc(Plane plane, double radius, Interval angleDomain)
        {
            _plane = plane;
            _radius = radius;
            _angleDomain = angleDomain;
            _startAngle = angleDomain.T0;
            _endAngle = angleDomain.T1;
        }

        /// <summary>
        /// 从平面、半径和角度构造圆弧（从0到angleRadians）
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="radius">半径</param>
        /// <param name="angleRadians">圆弧角度（弧度）</param>
        public Arc(Plane plane, double radius, double angleRadians)
        {
            _plane = plane;
            _radius = radius;
            _startAngle = 0.0;
            _endAngle = angleRadians;
            _angleDomain = new Interval(0.0, angleRadians);
        }

        /// <summary>
        /// 在指定角度处求点
        /// </summary>
        /// <param name="angle">角度（弧度）</param>
        /// <returns>圆弧上的点</returns>
        public Point3d PointAt(double angle)
        {
            double x = _radius * Math.Cos(angle);
            double y = _radius * Math.Sin(angle);
            return _plane.PointAt(x, y);
        }

        /// <summary>
        /// 在指定角度处求切向量
        /// </summary>
        /// <param name="angle">角度（弧度）</param>
        /// <returns>切向量</returns>
        public Vector3d TangentAt(double angle)
        {
            double dx = -Math.Sin(angle);
            double dy = Math.Cos(angle);
            return _plane.XAxis * dx + _plane.YAxis * dy;
        }

        /// <summary>
        /// 计算圆弧上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            Vector3d v = point - _plane.Origin;
            double x = Vector3d.DotProduct(v, _plane.XAxis);
            double y = Vector3d.DotProduct(v, _plane.YAxis);
            double angle = Math.Atan2(y, x);
            if (angle < _startAngle) angle += GeometryMath.TwoPI;
            if (angle > _endAngle)
            {
                double distToStart = Math.Abs(angle - _startAngle);
                double distToEnd = Math.Abs(angle - _endAngle);
                angle = distToStart < distToEnd ? _startAngle : _endAngle;
            }
            return PointAt(angle);
        }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform)
        {
            _plane.Transform(xform);
            double scale = new Vector3d(xform[0, 0], xform[1, 0], xform[2, 0]).Length;
            _radius *= scale;
        }

        /// <summary>
        /// 从三点创建圆弧
        /// </summary>
        /// <param name="start">起点</param>
        /// <param name="interior">中间点</param>
        /// <param name="end">终点</param>
        /// <param name="arc">输出圆弧</param>
        /// <returns>是否成功创建</returns>
        public static bool CreateFromThreePoints(Point3d start, Point3d interior, Point3d end, out Arc arc)
        {
            arc = default;
            if (!start.IsValid || !interior.IsValid || !end.IsValid) return false;
            Vector3d v1 = interior - start;
            Vector3d v2 = end - start;
            Vector3d normal = Vector3d.CrossProduct(v1, v2);
            if (normal.Length < GeometryMath.Epsilon) return false;
            normal.Unitize();
            Point3d center = Circle.CircleCenterFromThreePoints(start, interior, end, normal);
            if (!center.IsValid) return false;
            double radius = center.DistanceTo(start);
            if (radius < GeometryMath.Epsilon) return false;
            Plane plane = new(center, normal);
            Vector3d vs = start - center;
            Vector3d vi = interior - center;
            Vector3d ve = end - center;
            double startAngle = Math.Atan2(Vector3d.DotProduct(vs, plane.YAxis), Vector3d.DotProduct(vs, plane.XAxis));
            double interiorAngle = Math.Atan2(Vector3d.DotProduct(vi, plane.YAxis), Vector3d.DotProduct(vi, plane.XAxis));
            double endAngle = Math.Atan2(Vector3d.DotProduct(ve, plane.YAxis), Vector3d.DotProduct(ve, plane.XAxis));
            if (interiorAngle < startAngle) interiorAngle += GeometryMath.TwoPI;
            if (endAngle < interiorAngle) endAngle += GeometryMath.TwoPI;
            arc = new Arc(plane, radius, new Interval(startAngle, endAngle));
            return true;
        }

        /// <summary>
        /// 从起点、终点和起始方向创建圆弧
        /// </summary>
        /// <param name="startPoint">起点</param>
        /// <param name="endPoint">终点</param>
        /// <param name="startDirection">起始方向</param>
        /// <param name="arc">输出圆弧</param>
        /// <returns>是否成功创建</returns>
        public static bool CreateFromEndPointsStartDirection(Point3d startPoint, Point3d endPoint, Vector3d startDirection, out Arc arc)
        {
            arc = default;
            if (!startPoint.IsValid || !endPoint.IsValid || !startDirection.IsValid) return false;
            Vector3d chord = endPoint - startPoint;
            double chordLen = chord.Length;
            if (chordLen < GeometryMath.Epsilon) return false;
            if (startDirection.Length < GeometryMath.Epsilon) return false;
            Vector3d normal = Vector3d.CrossProduct(startDirection, chord);
            if (normal.Length < GeometryMath.Epsilon) return false;
            normal.Unitize();
            Vector3d perpDir = Vector3d.CrossProduct(normal, startDirection);
            perpDir.Unitize();
            double denominator = 2.0 * Vector3d.DotProduct(perpDir, chord);
            if (Math.Abs(denominator) < GeometryMath.Epsilon) return false;
            double radius = chordLen * chordLen / denominator;
            if (radius < GeometryMath.Epsilon) return false;
            Point3d center = startPoint + perpDir * radius;
            Plane plane = new(center, normal);
            Vector3d vs = startPoint - center;
            Vector3d ve = endPoint - center;
            double startAngle = Math.Atan2(Vector3d.DotProduct(vs, plane.YAxis), Vector3d.DotProduct(vs, plane.XAxis));
            double endAngle = Math.Atan2(Vector3d.DotProduct(ve, plane.YAxis), Vector3d.DotProduct(ve, plane.XAxis));
            if (endAngle < startAngle) endAngle += GeometryMath.TwoPI;
            arc = new Arc(plane, Math.Abs(radius), new Interval(startAngle, endAngle));
            return true;
        }

        public static bool operator ==(Arc a, Arc b) => a._plane == b._plane && a._radius == b._radius && a._angleDomain == b._angleDomain;
        public static bool operator !=(Arc a, Arc b) => !(a == b);

        /// <summary>
        /// 判断两个圆弧是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较圆弧</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Arc other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_radius - other._radius) <= epsilon &&
            Math.Abs(_startAngle - other._startAngle) <= epsilon &&
            Math.Abs(_endAngle - other._endAngle) <= epsilon;

        public bool Equals(Arc other) => this == other;
        public override bool Equals(object? obj) => obj is Arc a && this == a;
        public override int GetHashCode() => HashCode.Combine(_plane, _radius, _angleDomain);
        public override string ToString() => IsValid ? $"Arc(Center={Center}, R={_radius:F6})" : "Arc(Invalid)";

        /// <summary>
        /// 判断圆弧是否位于给定平面上
        /// 圆弧位于平面上的条件：圆心在平面上，且圆弧的法向量平行于平面法向量
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="tolerance">容差（默认使用 DistanceEpsilon）</param>
        /// <returns>是否位于平面上</returns>
        public bool IsInPlane(Plane plane, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = GeometryMath.DistanceEpsilon;

            // 圆心必须在平面上
            double dist = plane.DistanceTo(_plane.Origin);
            if (Math.Abs(dist) > tolerance)
                return false;

            // 圆弧的法向量必须平行于平面法向量
            double dot = Math.Abs(Vector3d.DotProduct(_plane.ZAxis, plane.ZAxis));
            return dot > 1.0 - GeometryMath.AngleEpsilonRadians;
        }
    }
}
