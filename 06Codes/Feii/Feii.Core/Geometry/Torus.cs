namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆环
    /// 对标 Rhino.Geometry.Torus
    /// 由所在平面、主半径和次半径定义
    /// </summary>
    public struct Torus : IEquatable<Torus>, IEpsilonComparable<Torus>
    {
        private Plane _plane;
        private double _majorRadius;
        private double _minorRadius;

        /// <summary>圆环所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>主半径（圆环中心轴到管截面中心的距离）</summary>
        public double MajorRadius { get => _majorRadius; set => _majorRadius = value; }

        /// <summary>次半径（管截面半径）</summary>
        public double MinorRadius { get => _minorRadius; set => _minorRadius = value; }

        /// <summary>圆环是否有效</summary>
        public bool IsValid => _plane.IsValid && _majorRadius > 0 && _minorRadius > 0 && _minorRadius < _majorRadius;

        /// <summary>圆环中心</summary>
        public Point3d Center => _plane.Origin;

        /// <summary>圆环表面积（4π²·R·r）</summary>
        public double Area => 4.0 * Math.PI * Math.PI * _majorRadius * _minorRadius;

        /// <summary>圆环体积（2π²·R·r²）</summary>
        public double Volume => 2.0 * Math.PI * Math.PI * _majorRadius * _minorRadius * _minorRadius;

        /// <summary>
        /// 从平面、主半径和次半径构造圆环
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="majorRadius">主半径</param>
        /// <param name="minorRadius">次半径</param>
        public Torus(Plane plane, double majorRadius, double minorRadius)
        {
            _plane = plane;
            _majorRadius = majorRadius;
            _minorRadius = minorRadius;
        }

        /// <summary>
        /// 在参数(u,v)处求点
        /// </summary>
        /// <param name="u">主角度参数（弧度，0~2π，绕主轴）</param>
        /// <param name="v">次角度参数（弧度，0~2π，绕管截面）</param>
        /// <returns>圆环面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            double r = _majorRadius + _minorRadius * Math.Cos(v);
            double x = r * Math.Cos(u);
            double y = r * Math.Sin(u);
            double z = _minorRadius * Math.Sin(v);
            return _plane.PointAt(x, y) + _plane.ZAxis * z;
        }

        public static bool operator ==(Torus a, Torus b) => a._plane == b._plane && a._majorRadius == b._majorRadius && a._minorRadius == b._minorRadius;
        public static bool operator !=(Torus a, Torus b) => !(a == b);

        /// <summary>
        /// 判断两个圆环是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较圆环</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Torus other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_majorRadius - other._majorRadius) <= epsilon &&
            Math.Abs(_minorRadius - other._minorRadius) <= epsilon;

        public bool Equals(Torus other) => this == other;
        public override bool Equals(object? obj) => obj is Torus t && this == t;
        public override int GetHashCode() => HashCode.Combine(_plane, _majorRadius, _minorRadius);
        public override string ToString() => IsValid ? $"Torus(Center={Center}, R={_majorRadius:F6}, r={_minorRadius:F6})" : "Torus(Invalid)";

        /// <summary>
        /// 转换为 Torus3d（基于轴方向的圆环表示）
        /// </summary>
        /// <returns>等价的 Torus3d</returns>
        public Torus3d ToTorus3d()
        {
            return new Torus3d(_plane.Origin, _plane.ZAxis, _majorRadius, _minorRadius);
        }

        /// <summary>
        /// 隐式转换 Torus → Torus3d
        /// </summary>
        public static implicit operator Torus3d(Torus t) => t.ToTorus3d();

        /// <summary>
        /// 隐式转换 Torus3d → Torus
        /// 从 Torus3d 的轴方向和中心构造平面
        /// </summary>
        public static implicit operator Torus(Torus3d t)
        {
            // 从轴方向构造平面
            Vector3d xAxis, yAxis;
            Vector3d axis = t.Axis;
            if (Math.Abs(axis.X) < 0.9)
                xAxis = Vector3d.CrossProduct(axis, Vector3d.XAxis);
            else
                xAxis = Vector3d.CrossProduct(axis, Vector3d.YAxis);
            xAxis.Unitize();
            yAxis = Vector3d.CrossProduct(axis, xAxis);
            yAxis.Unitize();
            var plane = new Plane(t.Center, xAxis, yAxis, axis);
            return new Torus(plane, t.MajorRadius, t.MinorRadius);
        }
    }
}
