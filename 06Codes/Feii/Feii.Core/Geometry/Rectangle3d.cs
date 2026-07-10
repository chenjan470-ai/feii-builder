namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维矩形
    /// 对标 Rhino.Geometry.Rectangle3d
    /// 由所在平面、宽度和高度定义
    /// </summary>
    public struct Rectangle3d : IEquatable<Rectangle3d>, IEpsilonComparable<Rectangle3d>
    {
        private Plane _plane;
        private double _width;
        private double _height;

        /// <summary>矩形所在平面</summary>
        public Plane Plane { get => _plane; set => _plane = value; }

        /// <summary>矩形宽度（沿平面X轴方向）</summary>
        public double Width { get => _width; set => _width = value; }

        /// <summary>矩形高度（沿平面Y轴方向）</summary>
        public double Height { get => _height; set => _height = value; }

        /// <summary>矩形是否有效</summary>
        public bool IsValid => _plane.IsValid && GeometryMath.IsValidDouble(_width) && _width > 0 && GeometryMath.IsValidDouble(_height) && _height > 0;

        /// <summary>矩形面积</summary>
        public double Area => _width * _height;

        /// <summary>矩形中心</summary>
        public Point3d Center => _plane.PointAt(_width * 0.5, _height * 0.5);

        /// <summary>角点A（平面原点）</summary>
        public Point3d CornerA => _plane.Origin;

        /// <summary>角点B（沿X轴方向）</summary>
        public Point3d CornerB => _plane.PointAt(_width, 0);

        /// <summary>角点C（沿X+Y方向）</summary>
        public Point3d CornerC => _plane.PointAt(_width, _height);

        /// <summary>角点D（沿Y轴方向）</summary>
        public Point3d CornerD => _plane.PointAt(0, _height);

        /// <summary>对角向量（从角点A到角点C）</summary>
        public Vector3d Diagonal => CornerC - CornerA;

        /// <summary>矩形法向量（平面Z轴方向）</summary>
        public Vector3d Normal => _plane.ZAxis;

        /// <summary>轴对齐包围盒</summary>
        public BoundingBox BoundingBox
        {
            get
            {
                if (!IsValid) return BoundingBox.Unset;
                Point3d[] corners = { CornerA, CornerB, CornerC, CornerD };
                return new BoundingBox(corners.AsSpan());
            }
        }

        /// <summary>
        /// 从平面、宽度和高度构造矩形
        /// </summary>
        /// <param name="plane">所在平面</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        public Rectangle3d(Plane plane, double width, double height)
        {
            _plane = plane;
            _width = width;
            _height = height;
        }

        /// <summary>
        /// 转换为折线（4个角点，闭合）
        /// </summary>
        /// <returns>闭合折线</returns>
        public Polyline ToPolyline()
        {
            var poly = new Polyline(5);
            poly.Add(CornerA);
            poly.Add(CornerB);
            poly.Add(CornerC);
            poly.Add(CornerD);
            poly.Add(CornerA);
            return poly;
        }

        /// <summary>
        /// 判断点是否在矩形内部
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否包含</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;
            Vector3d v = point - _plane.Origin;
            double u = Vector3d.DotProduct(v, _plane.XAxis);
            double vv = Vector3d.DotProduct(v, _plane.YAxis);
            return u >= 0 && u <= _width && vv >= 0 && vv <= _height;
        }

        /// <summary>
        /// 计算矩形上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>最近点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            if (!IsValid) return Point3d.Unset;
            Vector3d v = point - _plane.Origin;
            double u = Vector3d.DotProduct(v, _plane.XAxis);
            double vv = Vector3d.DotProduct(v, _plane.YAxis);
            // 将参数钳制到矩形范围内
            u = Math.Clamp(u, 0, _width);
            vv = Math.Clamp(vv, 0, _height);
            return _plane.PointAt(u, vv);
        }

        /// <summary>
        /// 计算空间点到矩形的距离
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point3d point)
        {
            Point3d closest = ClosestPoint(point);
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 应用变换矩阵
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform)
        {
            _plane.Transform(xform);
            double scale = new Vector3d(xform[0, 0], xform[1, 0], xform[2, 0]).Length;
            _width *= scale;
            _height *= scale;
        }

        public static bool operator ==(Rectangle3d a, Rectangle3d b) => a._plane == b._plane && a._width == b._width && a._height == b._height;
        public static bool operator !=(Rectangle3d a, Rectangle3d b) => !(a == b);

        /// <summary>
        /// 判断两个矩形是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较矩形</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Rectangle3d other, double epsilon) =>
            _plane.Origin.EpsilonEquals(other._plane.Origin, epsilon) &&
            Math.Abs(_width - other._width) <= epsilon &&
            Math.Abs(_height - other._height) <= epsilon;

        public bool Equals(Rectangle3d other) => this == other;
        public override bool Equals(object? obj) => obj is Rectangle3d r && this == r;
        public override int GetHashCode() => HashCode.Combine(_plane, _width, _height);
        public override string ToString() => IsValid ? $"Rectangle3d(W={_width:F6}, H={_height:F6})" : "Rectangle3d(Invalid)";
    }
}
