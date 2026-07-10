namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆柱
    /// 对标 Rhino.Geometry.Cylinder
    /// 由底面圆和两端高度定义
    /// </summary>
    public struct Cylinder : IEquatable<Cylinder>, IEpsilonComparable<Cylinder>
    {
        private Circle _circle;
        private double _height1;
        private double _height2;

        /// <summary>底面圆</summary>
        public Circle Circle { get => _circle; set => _circle = value; }

        /// <summary>第一端高度（沿圆平面法线方向）</summary>
        public double Height1 { get => _height1; set => _height1 = value; }

        /// <summary>第二端高度（沿圆平面法线方向）</summary>
        public double Height2 { get => _height2; set => _height2 = value; }

        /// <summary>圆柱是否有效</summary>
        public bool IsValid => _circle.IsValid && TotalHeight > 0;

        /// <summary>圆柱中心</summary>
        public Point3d Center => _circle.Center + _circle.Plane.ZAxis * ((_height1 + _height2) * 0.5);

        /// <summary>总高度</summary>
        public double TotalHeight => Math.Abs(_height2 - _height1);

        /// <summary>圆柱半径</summary>
        public double Radius => _circle.Radius;

        /// <summary>圆柱表面积</summary>
        public double Area
        {
            get
            {
                double r = _circle.Radius;
                double h = TotalHeight;
                return 2.0 * Math.PI * r * h + 2.0 * Math.PI * r * r;
            }
        }

        /// <summary>圆柱体积（πr²h）</summary>
        public double Volume => Math.PI * _circle.Radius * _circle.Radius * TotalHeight;

        /// <summary>
        /// 从底面圆和两端高度构造圆柱
        /// </summary>
        /// <param name="circle">底面圆</param>
        /// <param name="height1">第一端高度</param>
        /// <param name="height2">第二端高度</param>
        public Cylinder(Circle circle, double height1, double height2)
        {
            _circle = circle;
            _height1 = height1;
            _height2 = height2;
        }

        /// <summary>
        /// 从底面圆和总高度构造圆柱（height1=0, height2=height）
        /// </summary>
        /// <param name="circle">底面圆</param>
        /// <param name="height">总高度</param>
        public Cylinder(Circle circle, double height)
        {
            _circle = circle;
            _height1 = 0;
            _height2 = height;
        }

        /// <summary>
        /// 在参数(u,v)处求点
        /// </summary>
        /// <param name="u">角度参数（弧度，0~2π，绕圆周）</param>
        /// <param name="v">高度参数（0=Height1端，1=Height2端）</param>
        /// <returns>圆柱面上的点</returns>
        public Point3d PointAt(double u, double v)
        {
            Point3d basePoint = _circle.PointAt(u);
            double h = _height1 + v * (_height2 - _height1);
            return basePoint + _circle.Plane.ZAxis * h;
        }

        public static bool operator ==(Cylinder a, Cylinder b) => a._circle == b._circle && a._height1 == b._height1 && a._height2 == b._height2;
        public static bool operator !=(Cylinder a, Cylinder b) => !(a == b);

        /// <summary>
        /// 判断两个圆柱是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较圆柱</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Cylinder other, double epsilon) =>
            _circle.EpsilonEquals(other._circle, epsilon) &&
            Math.Abs(_height1 - other._height1) <= epsilon &&
            Math.Abs(_height2 - other._height2) <= epsilon;

        public bool Equals(Cylinder other) => this == other;
        public override bool Equals(object? obj) => obj is Cylinder c && this == c;
        public override int GetHashCode() => HashCode.Combine(_circle, _height1, _height2);
        public override string ToString() => IsValid ? $"Cylinder(R={_circle.Radius:F6}, H={TotalHeight:F6})" : "Cylinder(Invalid)";

        /// <summary>
        /// 判断圆柱是否位于给定平面上
        /// 圆柱位于平面上的条件：轴方向平行于平面法线，且轴上一点在平面上
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="tolerance">容差（默认使用 DistanceEpsilon）</param>
        /// <returns>是否位于平面上</returns>
        public bool IsInPlane(Plane plane, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = GeometryMath.DistanceEpsilon;

            // 轴方向必须平行于平面法线
            double dot = Math.Abs(Vector3d.DotProduct(_circle.Plane.ZAxis, plane.ZAxis));
            if (dot < 1.0 - GeometryMath.AngleEpsilonRadians)
                return false;

            // 底面圆心必须在平面上
            double dist = plane.DistanceTo(_circle.Center);
            return Math.Abs(dist) <= tolerance;
        }
    }
}
