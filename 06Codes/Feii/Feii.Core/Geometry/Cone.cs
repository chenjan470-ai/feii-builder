namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆锥
    /// 对标 Rhino.Geometry.Cone
    /// 由底面平面、高度和底面半径定义
    /// </summary>
    public struct Cone : IEquatable<Cone>, IEpsilonComparable<Cone>
    {
        private Plane _plane;
        private double _height;
        private double _radius;

        /// <summary>底面平面（原点为底面中心，Z轴指向锥顶方向）</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>圆锥高度</summary>
        public double Height { get => _height; set => _height = value; }

        /// <summary>底面半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>圆锥是否有效</summary>
        public bool IsValid => _plane.IsValid && _height > 0 && _radius > 0;

        /// <summary>底面中心</summary>
        public Point3d Center => _plane.Origin;

        /// <summary>锥顶点</summary>
        public Point3d Apex => _plane.Origin + _plane.ZAxis * _height;

        /// <summary>底面圆心（同Center）</summary>
        public Point3d BasePoint => _plane.Origin;

        /// <summary>圆锥侧面积（πr·s，s为母线长）</summary>
        public double Area
        {
            get
            {
                double s = Math.Sqrt(_height * _height + _radius * _radius);
                return Math.PI * _radius * s + Math.PI * _radius * _radius;
            }
        }

        /// <summary>圆锥体积（1/3·π·r²·h）</summary>
        public double Volume => Math.PI * _radius * _radius * _height / 3.0;

        /// <summary>
        /// 从底面平面、高度和底面半径构造圆锥
        /// </summary>
        /// <param name="plane">底面平面</param>
        /// <param name="height">高度</param>
        /// <param name="radius">底面半径</param>
        public Cone(Plane plane, double height, double radius)
        {
            _plane = plane;
            _height = height;
            _radius = radius;
        }

        /// <summary>
        /// 在参数(u,v)处求点
        /// </summary>
        /// <param name="u">角度参数（弧度，0~2π，绕底面圆周）</param>
        /// <param name="v">高度参数（0=底面，1=锥顶）</param>
        /// <returns>圆锥面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            double r = _radius * (1.0 - v);
            double x = r * Math.Cos(u);
            double y = r * Math.Sin(u);
            return _plane.PointAt(x, y) + _plane.ZAxis * (_height * v);
        }

        public static bool operator ==(Cone a, Cone b) => a._plane == b._plane && a._height == b._height && a._radius == b._radius;
        public static bool operator !=(Cone a, Cone b) => !(a == b);

        /// <summary>
        /// 判断两个圆锥是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较圆锥</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Cone other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_height - other._height) <= epsilon &&
            Math.Abs(_radius - other._radius) <= epsilon;

        public bool Equals(Cone other) => this == other;
        public override bool Equals(object? obj) => obj is Cone c && this == c;
        public override int GetHashCode() => HashCode.Combine(_plane, _height, _radius);
        public override string ToString() => IsValid ? $"Cone(Base={Center}, H={_height:F6}, R={_radius:F6})" : "Cone(Invalid)";

        /// <summary>
        /// 转换为 Cone3d（基于轴方向的圆锥表示）
        /// </summary>
        /// <returns>等价的 Cone3d</returns>
        public Cone3d ToCone3d()
        {
            return new Cone3d(_plane.Origin, _plane.ZAxis, _height, _radius);
        }

        /// <summary>
        /// 隐式转换 Cone → Cone3d
        /// </summary>
        public static implicit operator Cone3d(Cone c) => c.ToCone3d();

        /// <summary>
        /// 隐式转换 Cone3d → Cone
        /// 从 Cone3d 的轴方向和底面中心构造底面平面
        /// </summary>
        public static implicit operator Cone(Cone3d c)
        {
            // 从轴方向构造底面平面
            Vector3d xAxis, yAxis;
            Vector3d axis = c.Axis;
            if (Math.Abs(axis.X) < 0.9)
                xAxis = Vector3d.CrossProduct(axis, Vector3d.XAxis);
            else
                xAxis = Vector3d.CrossProduct(axis, Vector3d.YAxis);
            xAxis.Unitize();
            yAxis = Vector3d.CrossProduct(axis, xAxis);
            yAxis.Unitize();
            var plane = new Plane(c.BaseCenter, xAxis, yAxis, axis);
            return new Cone(plane, c.Height, c.Radius);
        }
    }
}
