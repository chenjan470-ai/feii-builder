namespace Feii.Core.Geometry
{
    /// <summary>
    /// 球体
    /// 对标 Rhino.Geometry.Sphere
    /// 由球心和半径定义
    /// </summary>
    public struct Sphere : IEquatable<Sphere>, IEpsilonComparable<Sphere>
    {
        private Point3d _center;
        private double _radius;

        /// <summary>球心</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>球半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>球体是否有效</summary>
        public bool IsValid => _center.IsValid && _radius > 0;

        /// <summary>球直径</summary>
        public double Diameter => 2.0 * _radius;

        /// <summary>球表面积（4πr²）</summary>
        public double Area => 4.0 * Math.PI * _radius * _radius;

        /// <summary>球体积（4/3·π·r³）</summary>
        public double Volume => 4.0 / 3.0 * Math.PI * _radius * _radius * _radius;

        /// <summary>
        /// 从球心和半径构造球体
        /// </summary>
        /// <param name="center">球心</param>
        /// <param name="radius">半径</param>
        public Sphere(Point3d center, double radius) { _center = center; _radius = radius; }

        /// <summary>
        /// 从平面和半径构造球体（球心为平面原点）
        /// </summary>
        /// <param name="equatorialPlane">赤道平面</param>
        /// <param name="radius">半径</param>
        public Sphere(Plane equatorialPlane, double radius) { _center = equatorialPlane.Origin; _radius = radius; }

        /// <summary>
        /// 在球面参数(u,v)处求点
        /// </summary>
        /// <param name="u">经度参数（弧度，0~2π）</param>
        /// <param name="v">纬度参数（弧度，0=北极，π=南极）</param>
        /// <returns>球面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            double x = _radius * Math.Sin(v) * Math.Cos(u);
            double y = _radius * Math.Sin(v) * Math.Sin(u);
            double z = _radius * Math.Cos(v);
            return _center + new Vector3d(x, y, z);
        }

        /// <summary>
        /// 在球面参数(u,v)处求法向量
        /// </summary>
        /// <param name="u">经度参数（弧度）</param>
        /// <param name="v">纬度参数（弧度）</param>
        /// <returns>法向量（单位向量，指向外侧）</returns>
        public static Vector3d NormalAt(double u, double v)
        {
            double x = Math.Sin(v) * Math.Cos(u);
            double y = Math.Sin(v) * Math.Sin(u);
            double z = Math.Cos(v);
            return new Vector3d(x, y, z);
        }

        /// <summary>
        /// 计算球面上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            if (!IsValid) return Point3d.Unset;
            Vector3d dir = point - _center;
            double len = dir.Length;
            if (len < GeometryMath.Epsilon) return _center + _radius * Vector3d.ZAxis;
            dir.Unitize();
            return _center + _radius * dir;
        }

        /// <summary>
        /// 计算轴对齐包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (!IsValid) return Feii.Core.Geometry.BoundingBox.Unset;
            return new BoundingBox(
                new Point3d(_center.X - _radius, _center.Y - _radius, _center.Z - _radius),
                new Point3d(_center.X + _radius, _center.Y + _radius, _center.Z + _radius));
        }

        public static bool operator ==(Sphere a, Sphere b) => a._center == b._center && a._radius == b._radius;
        public static bool operator !=(Sphere a, Sphere b) => !(a == b);

        /// <summary>
        /// 判断两个球体是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较球体</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Sphere other, double epsilon) =>
            _center.EpsilonEquals(other._center, epsilon) &&
            Math.Abs(_radius - other._radius) <= epsilon;

        public bool Equals(Sphere other) => this == other;
        public override bool Equals(object? obj) => obj is Sphere s && this == s;
        public override int GetHashCode() => HashCode.Combine(_center, _radius);
        public override string ToString() => IsValid ? $"Sphere(Center={_center}, R={_radius:F6})" : "Sphere(Invalid)";

        /// <summary>
        /// 判断球体是否位于给定平面上
        /// 球体位于平面上的条件：球心在平面上
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="tolerance">容差（默认使用 DistanceEpsilon）</param>
        /// <returns>是否位于平面上</returns>
        public bool IsInPlane(Plane plane, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = GeometryMath.DistanceEpsilon;

            // 球心必须在平面上
            double dist = plane.DistanceTo(_center);
            return Math.Abs(dist) <= tolerance;
        }
    }
}
