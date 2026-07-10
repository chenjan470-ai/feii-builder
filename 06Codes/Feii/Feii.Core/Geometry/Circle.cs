namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆
    /// 对标 Rhino.Geometry.Circle
    /// 由所在平面和半径定义
    /// </summary>
    public struct Circle : IEquatable<Circle>, IEpsilonComparable<Circle>
    {
        private Plane _plane;
        private double _radius;

        /// <summary>无效圆（半径为UnsetValue）</summary>
        public static Circle Unset => new Circle(Plane.Unset, GeometryMath.UnsetValue);

        /// <summary>圆所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>圆半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>圆是否有效</summary>
        public bool IsValid => _plane.IsValid && _radius > 0;

        /// <summary>圆心</summary>
        public Point3d Center => _plane.Origin;

        /// <summary>圆周长（2πr）</summary>
        public double Circumference => GeometryMath.TwoPI * _radius;

        /// <summary>直径</summary>
        public double Diameter => 2.0 * _radius;

        /// <summary>圆面积（πr²）</summary>
        public double Area => Math.PI * _radius * _radius;

        /// <summary>
        /// 从平面和半径构造圆
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="radius">半径</param>
        public Circle(Plane plane, double radius) { _plane = plane; _radius = radius; }

        /// <summary>
        /// 从圆心和半径构造圆（位于XY平面）
        /// </summary>
        /// <param name="center">圆心</param>
        /// <param name="radius">半径</param>
        public Circle(Point3d center, double radius) { _plane = new Plane(center, Vector3d.ZAxis); _radius = radius; }

        /// <summary>
        /// 在参数t处求点（t为弧度，0=平面X轴方向）
        /// </summary>
        /// <param name="t">角度参数（弧度）</param>
        /// <returns>圆上的点</returns>
        public Point3d PointAt(double t)
        {
            double x = _radius * Math.Cos(t);
            double y = _radius * Math.Sin(t);
            return _plane.PointAt(x, y);
        }

        /// <summary>
        /// 在参数t处求切向量
        /// </summary>
        /// <param name="t">角度参数（弧度）</param>
        /// <returns>切向量（单位向量）</returns>
        public Vector3d TangentAt(double t)
        {
            double dx = -Math.Sin(t);
            double dy = Math.Cos(t);
            return _plane.XAxis * dx + _plane.YAxis * dy;
        }

        /// <summary>
        /// 计算圆上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            Vector3d v = point - _plane.Origin;
            double x = Vector3d.DotProduct(v, _plane.XAxis);
            double y = Vector3d.DotProduct(v, _plane.YAxis);
            double angle = Math.Atan2(y, x);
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
        /// 计算轴对齐包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (!IsValid) return Feii.Core.Geometry.BoundingBox.Unset;
            Point3d[] pts = new Point3d[4];
            for (int i = 0; i < 4; i++)
                pts[i] = PointAt(i * GeometryMath.HalfPI);
            return new BoundingBox(pts.AsSpan());
        }

        /// <summary>
        /// 从三点创建圆
        /// </summary>
        /// <param name="p1">第一点</param>
        /// <param name="p2">第二点</param>
        /// <param name="p3">第三点</param>
        /// <param name="circle">输出圆</param>
        /// <returns>是否成功创建</returns>
        public static bool CreateFromThreePoints(Point3d p1, Point3d p2, Point3d p3, out Circle circle)
        {
            circle = default;
            if (!p1.IsValid || !p2.IsValid || !p3.IsValid) return false;
            Vector3d v1 = p2 - p1;
            Vector3d v2 = p3 - p1;
            Vector3d normal = Vector3d.CrossProduct(v1, v2);
            if (normal.Length < GeometryMath.Epsilon) return false;
            normal.Unitize();
            Point3d center = CircleCenterFromThreePoints(p1, p2, p3, normal);
            if (!center.IsValid) return false;
            double radius = center.DistanceTo(p1);
            if (radius < GeometryMath.Epsilon) return false;
            Plane plane = new(center, normal);
            circle = new Circle(plane, radius);
            return true;
        }

        /// <summary>
        /// 从三点计算圆心（辅助方法）
        /// </summary>
        /// <param name="p1">第一点</param>
        /// <param name="p2">第二点</param>
        /// <param name="p3">第三点</param>
        /// <param name="normal">平面法向量</param>
        /// <returns>圆心，失败返回Unset</returns>
        internal static Point3d CircleCenterFromThreePoints(Point3d p1, Point3d p2, Point3d p3, Vector3d normal)
        {
            Vector3d v1 = p2 - p1;
            Vector3d v2 = p3 - p1;
            Point3d mid1 = p1 + 0.5 * v1;
            Point3d mid2 = p1 + 0.5 * v2;
            Vector3d perp1 = Vector3d.CrossProduct(v1, normal);
            Vector3d perp2 = Vector3d.CrossProduct(v2, normal);
            double denom = perp1.X * perp2.Y - perp1.Y * perp2.X;
            if (Math.Abs(denom) < GeometryMath.Epsilon) return Point3d.Unset;
            double t = ((mid2.X - mid1.X) * perp2.Y - (mid2.Y - mid1.Y) * perp2.X) / denom;
            return mid1 + t * perp1;
        }

        public static bool operator ==(Circle a, Circle b) => a._plane == b._plane && a._radius == b._radius;
        public static bool operator !=(Circle a, Circle b) => !(a == b);

        /// <summary>
        /// 判断两个圆是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较圆</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Circle other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_radius - other._radius) <= epsilon;

        public bool Equals(Circle other) => this == other;
        public override bool Equals(object? obj) => obj is Circle c && this == c;
        public override int GetHashCode() => HashCode.Combine(_plane, _radius);
        public override string ToString() => IsValid ? $"Circle(Center={Center}, R={_radius:F6})" : "Circle(Invalid)";

        /// <summary>
        /// 判断圆是否位于给定平面上
        /// 圆位于平面上的条件：圆心在平面上，且圆的法向量平行于平面法向量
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

            // 圆的法向量必须平行于平面法向量
            double dot = Math.Abs(Vector3d.DotProduct(_plane.ZAxis, plane.ZAxis));
            return dot > 1.0 - GeometryMath.AngleEpsilonRadians;
        }
    }
}
