namespace Feii.Core.Geometry
{
    /// <summary>
    /// 椭圆
    /// 对标 Rhino.Geometry.Ellipse
    /// 由所在平面和两个半轴长度定义
    /// </summary>
    public struct Ellipse : IEquatable<Ellipse>, IEpsilonComparable<Ellipse>
    {
        private Plane _plane;
        private double _radius1;
        private double _radius2;

        /// <summary>椭圆所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>第一半轴长度（沿平面X轴方向）</summary>
        public double Radius1 { get => _radius1; set => _radius1 = value; }

        /// <summary>第二半轴长度（沿平面Y轴方向）</summary>
        public double Radius2 { get => _radius2; set => _radius2 = value; }

        /// <summary>椭圆是否有效</summary>
        public bool IsValid => _plane.IsValid && GeometryMath.IsValidDouble(_radius1) && _radius1 > 0 && GeometryMath.IsValidDouble(_radius2) && _radius2 > 0;

        /// <summary>椭圆中心</summary>
        public Point3d Center => _plane.Origin;

        /// <summary>椭圆面积（π·r1·r2）</summary>
        public double Area => Math.PI * _radius1 * _radius2;

        /// <summary>
        /// 椭圆周长（Ramanujan近似公式）
        /// </summary>
        public double Circumference
        {
            get
            {
                double a = Math.Max(_radius1, _radius2);
                double b = Math.Min(_radius1, _radius2);
                double h = ((a - b) * (a - b)) / ((a + b) * (a + b));
                return Math.PI * (a + b) * (1.0 + 3.0 * h / (10.0 + Math.Sqrt(4.0 - 3.0 * h)));
            }
        }

        /// <summary>椭圆法向量（平面Z轴方向）</summary>
        public Vector3d Normal => _plane.ZAxis;

        /// <summary>椭圆角度域 [0, 2π]</summary>
        public Interval Domain => new(0.0, GeometryMath.TwoPI);

        /// <summary>椭圆起始点（角度0处）</summary>
        public Point3d StartPoint => PointAt(0.0);

        /// <summary>椭圆终止点（角度2π处，与起始点重合）</summary>
        public Point3d EndPoint => PointAt(GeometryMath.TwoPI);

        /// <summary>椭圆中点（角度π处）</summary>
        public Point3d MidPoint => PointAt(Math.PI);

        /// <summary>
        /// 从平面和两个半轴长度构造椭圆
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="radius1">第一半轴长度</param>
        /// <param name="radius2">第二半轴长度</param>
        public Ellipse(Plane plane, double radius1, double radius2)
        {
            _plane = plane;
            _radius1 = radius1;
            _radius2 = radius2;
        }

        /// <summary>
        /// 在参数t处求点（t为弧度参数）
        /// </summary>
        /// <param name="t">角度参数（弧度）</param>
        /// <returns>椭圆上的点</returns>
        public Point3d PointAt(double t)
        {
            double x = _radius1 * Math.Cos(t);
            double y = _radius2 * Math.Sin(t);
            return _plane.PointAt(x, y);
        }

        /// <summary>
        /// 在参数t处求切向量
        /// </summary>
        /// <param name="angle">角度参数（弧度）</param>
        /// <returns>切向量</returns>
        public Vector3d TangentAt(double angle)
        {
            double dx = -_radius1 * Math.Sin(angle);
            double dy = _radius2 * Math.Cos(angle);
            Vector3d tangent = _plane.XAxis * dx + _plane.YAxis * dy;
            tangent.Unitize();
            return tangent;
        }

        /// <summary>
        /// 计算椭圆上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            Vector3d v = point - _plane.Origin;
            double x = Vector3d.DotProduct(v, _plane.XAxis);
            double y = Vector3d.DotProduct(v, _plane.YAxis);
            double angle = Math.Atan2(y / _radius2, x / _radius1);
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
            _radius1 *= scale;
            _radius2 *= scale;
        }

        /// <summary>
        /// 计算轴对齐包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox GetBoundingBox()
        {
            if (!IsValid) return BoundingBox.Unset;
            Point3d[] pts = new Point3d[4];
            for (int i = 0; i < 4; i++)
                pts[i] = PointAt(i * GeometryMath.HalfPI);
            return new BoundingBox(pts.AsSpan());
        }

        public static bool operator ==(Ellipse a, Ellipse b) => a._plane == b._plane && a._radius1 == b._radius1 && a._radius2 == b._radius2;
        public static bool operator !=(Ellipse a, Ellipse b) => !(a == b);

        /// <summary>
        /// 判断两个椭圆是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较椭圆</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Ellipse other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_radius1 - other._radius1) <= epsilon &&
            Math.Abs(_radius2 - other._radius2) <= epsilon;

        public bool Equals(Ellipse other) => this == other;
        public override bool Equals(object? obj) => obj is Ellipse e && this == e;
        public override int GetHashCode() => HashCode.Combine(_plane, _radius1, _radius2);
        public override string ToString() => IsValid ? $"Ellipse(Center={Center}, R1={_radius1:F6}, R2={_radius2:F6})" : "Ellipse(Invalid)";
    }
}
