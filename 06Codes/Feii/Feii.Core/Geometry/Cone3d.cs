namespace Feii.Core.Geometry
{
    /// <summary>
    /// 圆锥
    /// 参考 RhinoCommon 的 Cone 实现
    /// 由底面中心、轴方向、高度和底面半径定义
    /// </summary>
    public struct Cone3d : IEquatable<Cone3d>
    {
        private Point3d _baseCenter;
        private Vector3d _axis;
        private double _height;
        private double _radius;

        /// <summary>底面中心</summary>
        public Point3d BaseCenter { get => _baseCenter; set => _baseCenter = value; }

        /// <summary>轴方向（从底面指向顶点，单位向量）</summary>
        public Vector3d Axis { get => _axis; set => _axis = value; }

        /// <summary>高度</summary>
        public double Height { get => _height; set => _height = value; }

        /// <summary>底面半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>圆锥顶点（计算属性）</summary>
        public Point3d Apex => _baseCenter + _axis * _height;

        /// <summary>母线长度（计算属性）</summary>
        public double SlantHeight => Math.Sqrt(_height * _height + _radius * _radius);

        /// <summary>圆锥体积（1/3·π·r²·h）</summary>
        public double Volume => Math.PI * _radius * _radius * _height / 3.0;

        /// <summary>侧面积（π·r·s，s为母线长）</summary>
        public double LateralArea => Math.PI * _radius * SlantHeight;

        /// <summary>总面积（侧面积 + 底面积）</summary>
        public double TotalArea => LateralArea + Math.PI * _radius * _radius;

        /// <summary>圆锥是否有效</summary>
        public bool IsValid =>
            _baseCenter.IsValid && _axis.IsValid && _axis.IsUnitVector &&
            _height > 0 && _radius > 0;

        /// <summary>
        /// 从底面中心、轴方向、高度和底面半径构造圆锥
        /// </summary>
        /// <param name="baseCenter">底面中心</param>
        /// <param name="axis">轴方向（会被单位化）</param>
        /// <param name="height">高度</param>
        /// <param name="radius">底面半径</param>
        public Cone3d(Point3d baseCenter, Vector3d axis, double height, double radius)
        {
            _baseCenter = baseCenter;
            _axis = axis;
            _axis.Unitize();
            _height = height;
            _radius = radius;
        }

        /// <summary>
        /// 判断点是否在圆锥内
        /// 将点投影到轴上，检查高度范围和截面半径
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>是否在圆锥内</returns>
        public bool Contains(Point3d point)
        {
            if (!IsValid) return false;

            // 计算点到轴的投影高度
            Vector3d v = point - _baseCenter;
            double projHeight = Vector3d.DotProduct(v, _axis);

            // 高度范围检查
            if (projHeight < 0 || projHeight > _height) return false;

            // 计算点到轴的垂直距离
            Vector3d projOnAxis = _axis * projHeight;
            Vector3d perp = v - projOnAxis;
            double perpDist = perp.Length;

            // 在高度 projHeight 处的圆锥截面半径
            double sectionRadius = _radius * (1.0 - projHeight / _height);

            return perpDist <= sectionRadius;
        }

        /// <summary>
        /// 计算圆锥面上距离给定点最近的点
        /// </summary>
        /// <param name="point">空间点</param>
        /// <returns>圆锥面上最近的点</returns>
        public Point3d ClosestPoint(Point3d point)
        {
            if (!IsValid) return Point3d.Unset;

            Vector3d v = point - _baseCenter;
            double projHeight = Vector3d.DotProduct(v, _axis);
            Vector3d projOnAxis = _axis * projHeight;
            Vector3d perp = v - projOnAxis;
            double perpDist = perp.Length;

            // 在高度 projHeight 处的截面半径
            double clampedHeight = Math.Clamp(projHeight, 0, _height);
            double sectionRadius = _radius * (1.0 - clampedHeight / _height);

            // 圆锥面上的点：沿截面圆周方向取截面半径处的点
            if (perpDist > Precision.Confusion)
            {
                Vector3d perpDir = perp * (1.0 / perpDist);
                return _baseCenter + _axis * clampedHeight + perpDir * sectionRadius;
            }
            else
            {
                // 点在轴上，返回截面圆周上的任意点
                return _baseCenter + _axis * clampedHeight;
            }
        }

        /// <summary>
        /// 转换为轴对齐包围盒
        /// </summary>
        /// <returns>包围盒</returns>
        public BoundingBox ToBoundingBox()
        {
            if (!IsValid) return BoundingBox.Unset;

            // 计算底面圆的包围盒
            // 需要考虑轴方向对包围盒的影响
            Point3d apex = Apex;

            // 构建底面圆的8个采样点 + 顶点来计算包围盒
            // 精确方法：计算轴方向对X/Y/Z分量的影响
            double absX = Math.Abs(_axis.X);
            double absY = Math.Abs(_axis.Y);
            double absZ = Math.Abs(_axis.Z);

            // 底面圆在垂直于轴的平面上的投影范围
            // 底面中心 + 半径范围
            double r = _radius;

            // 简化方法：使用底面中心和顶点的包围盒，再扩展半径
            Point3d[] points = new Point3d[10];
            points[0] = apex;

            // 底面圆采样8个点
            // 需要构造底面平面的两个正交轴
            Vector3d u, w;
            if (Math.Abs(_axis.X) < 0.9)
                u = Vector3d.CrossProduct(_axis, Vector3d.XAxis);
            else
                u = Vector3d.CrossProduct(_axis, Vector3d.YAxis);
            u.Unitize();
            w = Vector3d.CrossProduct(_axis, u);
            w.Unitize();

            for (int i = 0; i < 8; i++)
            {
                double angle = i * Math.PI / 4.0;
                Point3d p = _baseCenter + u * (r * Math.Cos(angle)) + w * (r * Math.Sin(angle));
                points[i + 1] = p;
            }

            // 顶点也需要考虑
            Point3d apexP = Apex;
            // 顶点处半径为0，无需扩展

            return new BoundingBox(points.ToArray().AsSpan());
        }

        public static bool operator ==(Cone3d a, Cone3d b) =>
            a._baseCenter == b._baseCenter && a._axis == b._axis &&
            a._height == b._height && a._radius == b._radius;

        public static bool operator !=(Cone3d a, Cone3d b) => !(a == b);

        public bool Equals(Cone3d other) => this == other;
        public override bool Equals(object? obj) => obj is Cone3d c && this == c;
        public override int GetHashCode() => HashCode.Combine(_baseCenter, _axis, _height, _radius);
        public override string ToString() => IsValid
            ? $"Cone3d(Base={_baseCenter}, H={_height:F6}, R={_radius:F6})"
            : "Cone3d(Invalid)";

        /// <summary>
        /// 判断圆锥是否位于给定平面上
        /// 圆锥位于平面上的条件：轴方向平行于平面法线，且底面中心在平面上
        /// </summary>
        /// <param name="plane">参考平面</param>
        /// <param name="tolerance">容差（默认使用 DistanceEpsilon）</param>
        /// <returns>是否位于平面上</returns>
        public bool IsInPlane(Plane plane, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = GeometryMath.DistanceEpsilon;

            // 轴方向必须平行于平面法线
            double dot = Math.Abs(Vector3d.DotProduct(_axis, plane.ZAxis));
            if (dot < 1.0 - GeometryMath.AngleEpsilonRadians)
                return false;

            // 底面中心必须在平面上
            double dist = plane.DistanceTo(_baseCenter);
            return Math.Abs(dist) <= tolerance;
        }
    }
}
