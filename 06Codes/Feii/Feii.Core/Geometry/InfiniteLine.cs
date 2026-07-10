namespace Feii.Core.Geometry
{
    /// <summary>
    /// 无限直线（两端无限）
    /// <para>区别于 <see cref="LineSegment"/>（两端有界）和 <see cref="Ray3d"/>（一端有界）。</para>
    /// <para>由一个点和方向定义，正负方向各持有独立线宽，支持正负方向不同样式（如坐标轴正负方向）。</para>
    /// <para>对标 Rhino.Geometry.InfiniteLine 概念。</para>
    /// </summary>
    public struct InfiniteLine : IEquatable<InfiniteLine>
    {
        private Point3d _point;
        private Vector3d _direction;
        private double _positiveStartWidth;
        private double _negativeStartWidth;

        /// <summary>直线上的一点</summary>
        public Point3d Point { get => _point; set => _point = value; }

        /// <summary>直线方向（单位向量；构造时自动单位化）</summary>
        public Vector3d Direction
        {
            get => _direction;
            set
            {
                _direction = value;
                _direction.Unitize();
            }
        }

        /// <summary>正方向起点线宽（沿 Direction 正向的线宽）</summary>
        public double PositiveStartWidth
        {
            get => _positiveStartWidth;
            set => _positiveStartWidth = value;
        }

        /// <summary>负方向起点线宽（沿 Direction 负向的线宽）</summary>
        public double NegativeStartWidth
        {
            get => _negativeStartWidth;
            set => _negativeStartWidth = value;
        }

        /// <summary>是否为均匀线宽（正负方向宽度相同）</summary>
        public bool IsUniformWidth =>
            Math.Abs(_positiveStartWidth - _negativeStartWidth) < double.Epsilon;

        /// <summary>是否有效（点有效且方向为单位向量）</summary>
        public bool IsValid => _point.IsValid && _direction.IsValid && _direction.IsUnitVector;

        /// <summary>
        /// 从点和方向构造无限直线
        /// </summary>
        /// <param name="point">直线上的一点</param>
        /// <param name="direction">直线方向（会被单位化）</param>
        public InfiniteLine(Point3d point, Vector3d direction)
        {
            _point = point;
            _direction = direction;
            _direction.Unitize();
            _positiveStartWidth = 0;
            _negativeStartWidth = 0;
        }

        /// <summary>
        /// 从点和方向构造无限直线，指定正负方向线宽
        /// </summary>
        /// <param name="point">直线上的一点</param>
        /// <param name="direction">直线方向（会被单位化）</param>
        /// <param name="positiveStartWidth">正方向起点线宽</param>
        /// <param name="negativeStartWidth">负方向起点线宽</param>
        public InfiniteLine(Point3d point, Vector3d direction,
            double positiveStartWidth, double negativeStartWidth)
        {
            _point = point;
            _direction = direction;
            _direction.Unitize();
            _positiveStartWidth = positiveStartWidth;
            _negativeStartWidth = negativeStartWidth;
        }

        /// <summary>
        /// 获取参数 t 处的点（t 可正可负；t=0 为 Point，t>0 在正方向，t<0 在负方向）
        /// </summary>
        /// <param name="t">沿方向的距离参数</param>
        /// <returns>该位置的点</returns>
        public Point3d PointAt(double t) => _point + t * _direction;

        /// <summary>
        /// 获取参数 t 处的线宽
        /// <para>t>0 使用 PositiveStartWidth；t<0 使用 NegativeStartWidth；t=0 取两者最大值。</para>
        /// </summary>
        /// <param name="t">沿方向的距离参数</param>
        /// <returns>该位置的线宽</returns>
        public double GetWidthAt(double t)
        {
            if (t > 0) return _positiveStartWidth;
            if (t < 0) return _negativeStartWidth;
            return Math.Max(_positiveStartWidth, _negativeStartWidth);
        }

        /// <summary>
        /// 最近点到无限直线的距离
        /// </summary>
        /// <param name="point">目标点</param>
        /// <returns>点到直线的最短距离</returns>
        public double DistanceTo(Point3d point)
        {
            Vector3d op = point - _point;
            // 投影到方向向量
            double t = Vector3d.DotProduct(op, _direction);
            Point3d closest = _point + _direction * t;
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 直线上距目标点最近的点
        /// </summary>
        /// <param name="point">目标点</param>
        /// <returns>直线上距目标点最近的点</returns>
        public Point3d ClosestPointTo(Point3d point)
        {
            Vector3d op = point - _point;
            double t = Vector3d.DotProduct(op, _direction);
            return _point + _direction * t;
        }

        /// <summary>
        /// 判断点是否在直线上
        /// </summary>
        /// <param name="point">目标点</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否在直线上</returns>
        public bool Contains(Point3d point, double tolerance)
        {
            return DistanceTo(point) < tolerance;
        }

        /// <summary>
        /// 判断点是否在直线上（使用默认容差）
        /// </summary>
        public bool Contains(Point3d point) => Contains(point, Precision.Confusion);

        /// <summary>
        /// 与平面求交
        /// </summary>
        /// <param name="plane">目标平面</param>
        /// <param name="t">交点参数（沿 Direction 的距离）</param>
        /// <param name="intersectionPoint">交点</param>
        /// <returns>是否相交（平行时返回 false）</returns>
        public bool Intersects(Plane plane, out double t, out Point3d intersectionPoint)
        {
            t = 0;
            intersectionPoint = Point3d.Origin;

            double denom = Vector3d.DotProduct(_direction, plane.ZAxis);
            if (Math.Abs(denom) < Precision.Confusion)
                return false; // 直线与平面平行

            t = Vector3d.DotProduct(plane.Origin - _point, plane.ZAxis) / denom;
            intersectionPoint = _point + _direction * t;
            return true;
        }

        /// <summary>
        /// 变换直线（保留宽度字段）
        /// </summary>
        /// <param name="xform">变换矩阵</param>
        /// <returns>变换后的新直线</returns>
        public InfiniteLine Transform(Transform xform)
        {
            var newPoint = xform * _point;
            // 向量变换：只应用旋转/缩放，不应用平移
            var originAtZero = Point3d.Origin;
            var transformedZero = xform * originAtZero;
            var dirAsPoint = originAtZero + _direction;
            var transformedDirPoint = xform * dirAsPoint;
            var newDir = transformedDirPoint - transformedZero;
            return new InfiniteLine(newPoint, newDir, _positiveStartWidth, _negativeStartWidth);
        }

        /// <summary>
        /// 反转直线方向（正负方向及对应宽度同步交换）
        /// </summary>
        public InfiniteLine Reverse()
        {
            return new InfiniteLine(_point, -_direction, _negativeStartWidth, _positiveStartWidth);
        }

        public bool Equals(InfiniteLine other) =>
            _point.Equals(other._point)
            && _direction.Equals(other._direction)
            && _positiveStartWidth.Equals(other._positiveStartWidth)
            && _negativeStartWidth.Equals(other._negativeStartWidth);

        public override bool Equals(object? obj) => obj is InfiniteLine other && Equals(other);
        public override int GetHashCode() =>
            HashCode.Combine(_point, _direction, _positiveStartWidth, _negativeStartWidth);

        public static bool operator ==(InfiniteLine left, InfiniteLine right) => left.Equals(right);
        public static bool operator !=(InfiniteLine left, InfiniteLine right) => !left.Equals(right);

        public override string ToString() =>
            $"InfiniteLine(Point={_point}, Dir={_direction}, PosW={_positiveStartWidth}, NegW={_negativeStartWidth})";
    }
}
