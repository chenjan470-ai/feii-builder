namespace Feii.Core.Geometry
{
    /// <summary>
    /// 椭球体
    /// 对标 Rhino.Geometry.Ellipsoid（通过Sphere+非均匀缩放实现）
    /// 由中心和三个半轴长度定义
    /// </summary>
    public struct Ellipsoid : IEquatable<Ellipsoid>, IEpsilonComparable<Ellipsoid>
    {
        private Point3d _center;
        private double _radiusA; // X方向半轴
        private double _radiusB; // Y方向半轴
        private double _radiusC; // Z方向半轴

        /// <summary>椭球中心</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>X方向半轴长度</summary>
        public double RadiusA { get => _radiusA; set => _radiusA = value; }

        /// <summary>Y方向半轴长度</summary>
        public double RadiusB { get => _radiusB; set => _radiusB = value; }

        /// <summary>Z方向半轴长度</summary>
        public double RadiusC { get => _radiusC; set => _radiusC = value; }

        /// <summary>椭球体是否有效</summary>
        public bool IsValid => _center.IsValid && _radiusA > 0 && _radiusB > 0 && _radiusC > 0;

        /// <summary>椭球表面积（近似值，Knud Thomsen公式）</summary>
        public double Area
        {
            get
            {
                double p = 1.6075;
                double ap = Math.Pow(_radiusA, p);
                double bp = Math.Pow(_radiusB, p);
                double cp = Math.Pow(_radiusC, p);
                return 4.0 * Math.PI * Math.Pow((ap * bp + ap * cp + bp * cp) / 3.0, 1.0 / p);
            }
        }

        /// <summary>椭球体积（4/3·π·a·b·c）</summary>
        public double Volume => 4.0 / 3.0 * Math.PI * _radiusA * _radiusB * _radiusC;

        /// <summary>
        /// 从中心和三个半轴长度构造椭球体
        /// </summary>
        /// <param name="center">椭球中心</param>
        /// <param name="radiusA">X方向半轴长度</param>
        /// <param name="radiusB">Y方向半轴长度</param>
        /// <param name="radiusC">Z方向半轴长度</param>
        public Ellipsoid(Point3d center, double radiusA, double radiusB, double radiusC)
        {
            _center = center;
            _radiusA = radiusA;
            _radiusB = radiusB;
            _radiusC = radiusC;
        }

        /// <summary>
        /// 在椭球面参数(u,v)处求点
        /// u=经度(0~2π), v=纬度(0=北极,π=南极)
        /// </summary>
        public Point3d PointAt(double u, double v)
        {
            double x = _radiusA * Math.Sin(v) * Math.Cos(u);
            double y = _radiusB * Math.Sin(v) * Math.Sin(u);
            double z = _radiusC * Math.Cos(v);
            return _center + new Vector3d(x, y, z);
        }

        /// <summary>
        /// 计算轴对齐包围盒
        /// </summary>
        public BoundingBox GetBoundingBox()
        {
            if (!IsValid) return BoundingBox.Unset;
            return new BoundingBox(
                new Point3d(_center.X - _radiusA, _center.Y - _radiusB, _center.Z - _radiusC),
                new Point3d(_center.X + _radiusA, _center.Y + _radiusB, _center.Z + _radiusC));
        }

        public static bool operator ==(Ellipsoid a, Ellipsoid b) =>
            a._center == b._center && a._radiusA == b._radiusA && a._radiusB == b._radiusB && a._radiusC == b._radiusC;

        public static bool operator !=(Ellipsoid a, Ellipsoid b) => !(a == b);

        public bool EpsilonEquals(Ellipsoid other, double epsilon) =>
            _center.EpsilonEquals(other._center, epsilon) &&
            Math.Abs(_radiusA - other._radiusA) <= epsilon &&
            Math.Abs(_radiusB - other._radiusB) <= epsilon &&
            Math.Abs(_radiusC - other._radiusC) <= epsilon;

        public bool Equals(Ellipsoid other) => this == other;
        public override bool Equals(object? obj) => obj is Ellipsoid e && this == e;
        public override int GetHashCode() => HashCode.Combine(_center, _radiusA, _radiusB, _radiusC);
        public override string ToString() => IsValid
            ? $"Ellipsoid(Center={_center}, A={_radiusA:F6}, B={_radiusB:F6}, C={_radiusC:F6})"
            : "Ellipsoid(Invalid)";
    }
}
