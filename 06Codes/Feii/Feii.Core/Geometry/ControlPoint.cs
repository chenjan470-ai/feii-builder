namespace Feii.Core.Geometry
{
    /// <summary>
    /// 控制点（含权重）
    /// 对标 Rhino.Geometry.ControlPoint
    /// 用于NURBS曲线/曲面的控制点表示
    /// </summary>
    public struct ControlPoint : IEquatable<ControlPoint>, IEpsilonComparable<ControlPoint>
    {
        private Point3d _location;
        private double _weight;

        /// <summary>控制点三维位置</summary>
        public Point3d Location { get => _location; set => _location = value; }

        /// <summary>控制点权重（默认1.0表示无权重）</summary>
        public double Weight { get => _weight; set => _weight = value; }

        /// <summary>控制点X坐标</summary>
        public double X => _location.X;

        /// <summary>控制点Y坐标</summary>
        public double Y => _location.Y;

        /// <summary>控制点Z坐标</summary>
        public double Z => _location.Z;

        /// <summary>
        /// 从三维点和权重构造控制点
        /// </summary>
        /// <param name="location">三维位置</param>
        /// <param name="weight">权重</param>
        public ControlPoint(Point3d location, double weight) { _location = location; _weight = weight; }

        /// <summary>
        /// 从三维点构造控制点（权重=1.0）
        /// </summary>
        /// <param name="location">三维位置</param>
        public ControlPoint(Point3d location) { _location = location; _weight = 1.0; }

        /// <summary>
        /// 从四维齐次坐标点构造控制点
        /// </summary>
        /// <param name="point">四维齐次坐标点</param>
        public ControlPoint(Point4d point)
        {
            _weight = point.W != 0.0 ? point.W : 1.0;
            _location = new Point3d(point.X / _weight, point.Y / _weight, point.Z / _weight);
        }

        /// <summary>
        /// 转换为四维齐次坐标点
        /// </summary>
        /// <returns>四维齐次坐标点</returns>
        public Point4d ToPoint4d() => new(_location.X * _weight, _location.Y * _weight, _location.Z * _weight, _weight);

        /// <summary>从Point3d隐式转换为ControlPoint</summary>
        public static implicit operator ControlPoint(Point3d point) => new(point);

        public static bool operator ==(ControlPoint a, ControlPoint b) => a._location == b._location && a._weight == b._weight;
        public static bool operator !=(ControlPoint a, ControlPoint b) => !(a == b);

        /// <summary>
        /// 判断两个控制点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较控制点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(ControlPoint other, double epsilon) =>
            _location.EpsilonEquals(other._location, epsilon) && Math.Abs(_weight - other._weight) <= epsilon;

        public bool Equals(ControlPoint other) => this == other;
        public override bool Equals(object? obj) => obj is ControlPoint cp && this == cp;
        public override int GetHashCode() => HashCode.Combine(_location, _weight);
        public override string ToString() => $"ControlPoint({_location}, W={_weight:F6})";
    }
}
