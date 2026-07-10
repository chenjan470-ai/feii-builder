namespace Feii.Core.Geometry
{
    /// <summary>
    /// 线段 - 有起点和终点的有限直线
    /// 区别于 Line（无限直线）和 Ray3d（射线）
    /// </summary>
    public struct LineSegment : IEquatable<LineSegment>
    {
        private Point3d _start;
        private Point3d _end;
        private double _startWidth;
        private double _endWidth;

        /// <summary>起点</summary>
        public Point3d Start => _start;

        /// <summary>终点</summary>
        public Point3d End => _end;

        /// <summary>
        /// 起点线宽（世界单位或像素，由调用方约定）
        /// <para>0 表示未指定，使用渲染器默认线宽。</para>
        /// </summary>
        public double StartWidth { get => _startWidth; set => _startWidth = value; }

        /// <summary>
        /// 终点线宽（与 StartWidth 配合实现可变线宽/Taper 效果）
        /// <para>0 表示未指定，使用渲染器默认线宽。</para>
        /// </summary>
        public double EndWidth { get => _endWidth; set => _endWidth = value; }

        /// <summary>
        /// 是否为均匀线宽（起点和终点宽度相同）
        /// </summary>
        public bool IsUniformWidth => Math.Abs(_startWidth - _endWidth) < double.Epsilon;

        /// <summary>
        /// 获取参数 t 处的线宽（t∈[0,1]，0=起点，1=终点）
        /// <para>用于 Taper 线宽插值。</para>
        /// </summary>
        /// <param name="t">参数 t（自动钳制到 [0,1]）</param>
        /// <returns>该位置的线宽</returns>
        public double GetWidthAt(double t)
        {
            t = Math.Clamp(t, 0.0, 1.0);
            return _startWidth + (_endWidth - _startWidth) * t;
        }

        /// <summary>方向向量（从起点指向终点）</summary>
        public Vector3d Direction => _end - _start;

        /// <summary>单位方向向量（零长度线段返回 Unset）</summary>
        public Vector3d UnitDirection
        {
            get
            {
                var dir = Direction;
                if (dir.Length < Precision.Confusion) return Vector3d.Unset;
                dir.Unitize();
                return dir;
            }
        }

        /// <summary>线段长度</summary>
        public double Length => Direction.Length;

        /// <summary>长度平方</summary>
        public double LengthSquared => Direction.SquareLength;

        /// <summary>是否有效（两端点有效且长度大于零容差）</summary>
        public bool IsValid => _start.IsValid && _end.IsValid && LengthSquared > Precision.SquareConfusion;

        /// <summary>参数域 [0, Length]</summary>
        public Interval Domain => new Interval(0, Length);

        /// <summary>包围盒</summary>
        public BoundingBox BoundingBox => new BoundingBox(_start, _end);

        /// <summary>中点</summary>
        public Point3d MidPoint => new Point3d(
            (_start.X + _end.X) / 2,
            (_start.Y + _end.Y) / 2,
            (_start.Z + _end.Z) / 2);

        /// <summary>
        /// 构造线段
        /// </summary>
        public LineSegment(Point3d start, Point3d end)
        {
            _start = start;
            _end = end;
        }

        /// <summary>
        /// 从 Line 构造线段（取 Line 的起点到终点）
        /// </summary>
        public LineSegment(Line line)
        {
            _start = line.From;
            _end = line.To;
        }

        /// <summary>
        /// 从起点、方向和长度构造线段
        /// </summary>
        public LineSegment(Point3d start, Vector3d direction, double length)
        {
            _start = start;
            _end = start + direction * length;
            _startWidth = 0;
            _endWidth = 0;
        }

        /// <summary>
        /// 从起点、终点和均匀线宽构造线段
        /// </summary>
        /// <param name="start">起点</param>
        /// <param name="end">终点</param>
        /// <param name="width">均匀线宽（同时设置 StartWidth 和 EndWidth）</param>
        public LineSegment(Point3d start, Point3d end, double width)
        {
            _start = start;
            _end = end;
            _startWidth = width;
            _endWidth = width;
        }

        /// <summary>
        /// 从起点、终点和可变线宽构造线段（Taper 效果）
        /// </summary>
        /// <param name="start">起点</param>
        /// <param name="end">终点</param>
        /// <param name="startWidth">起点线宽</param>
        /// <param name="endWidth">终点线宽</param>
        public LineSegment(Point3d start, Point3d end, double startWidth, double endWidth)
        {
            _start = start;
            _end = end;
            _startWidth = startWidth;
            _endWidth = endWidth;
        }

        /// <summary>
        /// 获取线段上的点（参数 t 在 [0, 1] 范围内）
        /// </summary>
        public Point3d PointAt(double t)
        {
            return new Point3d(
                _start.X + t * (_end.X - _start.X),
                _start.Y + t * (_end.Y - _start.Y),
                _start.Z + t * (_end.Z - _start.Z));
        }

        /// <summary>
        /// 获取线段上的点（距离 distance 从起点开始）
        /// </summary>
        public Point3d PointAtLength(double distance)
        {
            double t = distance / Length;
            return PointAt(Math.Clamp(t, 0, 1));
        }

        /// <summary>
        /// 最近点到线段的距离
        /// </summary>
        public double DistanceTo(Point3d point)
        {
            Point3d closest = ClosestPointTo(point);
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 最近点
        /// </summary>
        public Point3d ClosestPointTo(Point3d point)
        {
            Vector3d ab = _end - _start;
            Vector3d ap = point - _start;

            double abLenSq = ab.SquareLength;
            if (abLenSq < Precision.SquareConfusion)
                return _start;

            double t = Vector3d.DotProduct(ap, ab) / abLenSq;
            t = Math.Clamp(t, 0, 1);

            return _start + ab * t;
        }

        /// <summary>
        /// 判断点是否在线段上
        /// </summary>
        public bool Contains(Point3d point, double tolerance)
        {
            return DistanceTo(point) < tolerance;
        }

        /// <summary>
        /// 判断点是否在线段上（使用默认容差）
        /// </summary>
        public bool Contains(Point3d point)
        {
            return Contains(point, Precision.Confusion);
        }

        /// <summary>
        /// 判断两线段是否相交
        /// </summary>
        public bool Intersects(LineSegment other, out Point3d intersectionPoint)
        {
            intersectionPoint = Point3d.Origin;

            // 使用参数化方法
            Vector3d d1 = Direction;
            Vector3d d2 = other.Direction;
            Vector3d r = _start - other._start;

            double a = Vector3d.DotProduct(d1, d1);
            double b = Vector3d.DotProduct(d1, d2);
            double c = Vector3d.DotProduct(d2, d2);
            double d = Vector3d.DotProduct(d1, r);
            double e = Vector3d.DotProduct(d2, r);

            double denom = a * c - b * b;
            if (Math.Abs(denom) < Precision.SquareConfusion)
            {
                // 平行或共线
                return false;
            }

            double t1 = (b * e - c * d) / denom;
            double t2 = (a * e - b * d) / denom;

            if (t1 < 0 || t1 > 1 || t2 < 0 || t2 > 1)
                return false;

            intersectionPoint = PointAt(t1);
            return true;
        }

        /// <summary>
        /// 变换线段（保留宽度字段，仅变换几何位置）
        /// </summary>
        public LineSegment Transform(Transform xform)
        {
            return new LineSegment(
                xform * _start,
                xform * _end,
                _startWidth,
                _endWidth);
        }

        /// <summary>
        /// 反转线段（起点变终点，宽度字段同步交换保持视觉一致）
        /// </summary>
        public LineSegment Reverse()
        {
            return new LineSegment(_end, _start, _endWidth, _startWidth);
        }

        /// <summary>
        /// 转换为 Line
        /// </summary>
        public Line ToLine() => new Line(_start, _end);

        public bool Equals(LineSegment other)
        {
            return _start.Equals(other._start)
                && _end.Equals(other._end)
                && _startWidth.Equals(other._startWidth)
                && _endWidth.Equals(other._endWidth);
        }

        public override bool Equals(object? obj)
        {
            return obj is LineSegment other && Equals(other);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(_start, _end, _startWidth, _endWidth);
        }

        public static bool operator ==(LineSegment left, LineSegment right) => left.Equals(right);
        public static bool operator !=(LineSegment left, LineSegment right) => !left.Equals(right);

        public override string ToString() => $"LineSegment({_start} → {_end})";
    }

}