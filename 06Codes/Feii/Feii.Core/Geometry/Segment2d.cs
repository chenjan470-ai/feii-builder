namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维线段
    /// 参考 geometry4Sharp 的 Segment2d 实现
    /// 由起点和终点定义的有限直线段
    /// </summary>
    public struct Segment2d : IEquatable<Segment2d>
    {
        private double _fromX;
        private double _fromY;
        private double _toX;
        private double _toY;

        /// <summary>起点X坐标</summary>
        public double FromX { get => _fromX; set => _fromX = value; }
        /// <summary>起点Y坐标</summary>
        public double FromY { get => _fromY; set => _fromY = value; }
        /// <summary>终点X坐标</summary>
        public double ToX { get => _toX; set => _toX = value; }
        /// <summary>终点Y坐标</summary>
        public double ToY { get => _toY; set => _toY = value; }

        /// <summary>起点</summary>
        public Point2d From { get => new Point2d(_fromX, _fromY); set { _fromX = value.X; _fromY = value.Y; } }

        /// <summary>终点</summary>
        public Point2d To { get => new Point2d(_toX, _toY); set { _toX = value.X; _toY = value.Y; } }

        /// <summary>线段长度</summary>
        public double Length
        {
            get
            {
                double dx = _toX - _fromX;
                double dy = _toY - _fromY;
                return Math.Sqrt(dx * dx + dy * dy);
            }
        }

        /// <summary>方向向量（从起点指向终点，未单位化）</summary>
        public Vector2d Direction => new Vector2d(_toX - _fromX, _toY - _fromY);

        /// <summary>中点</summary>
        public Point2d Midpoint => new Point2d(
            (_fromX + _toX) * 0.5,
            (_fromY + _toY) * 0.5);

        /// <summary>二维包围盒</summary>
        public (Point2d Min, Point2d Max) BoundingBox => (
            new Point2d(Math.Min(_fromX, _toX), Math.Min(_fromY, _toY)),
            new Point2d(Math.Max(_fromX, _toX), Math.Max(_fromY, _toY)));

        /// <summary>线段是否有效（起终点有效且长度大于零容差）</summary>
        public bool IsValid =>
            GeometryMath.IsValidDouble(_fromX) && GeometryMath.IsValidDouble(_fromY) &&
            GeometryMath.IsValidDouble(_toX) && GeometryMath.IsValidDouble(_toY) &&
            Length > Precision.Confusion;

        /// <summary>
        /// 从起点和终点构造二维线段
        /// </summary>
        /// <param name="from">起点</param>
        /// <param name="to">终点</param>
        public Segment2d(Point2d from, Point2d to)
        {
            _fromX = from.X; _fromY = from.Y;
            _toX = to.X; _toY = to.Y;
        }

        /// <summary>
        /// 从起点坐标和终点坐标构造二维线段
        /// </summary>
        /// <param name="fromX">起点X</param>
        /// <param name="fromY">起点Y</param>
        /// <param name="toX">终点X</param>
        /// <param name="toY">终点Y</param>
        public Segment2d(double fromX, double fromY, double toX, double toY)
        {
            _fromX = fromX; _fromY = fromY;
            _toX = toX; _toY = toY;
        }

        /// <summary>
        /// 在参数t处求点（t=0为起点，t=1为终点）
        /// </summary>
        /// <param name="t">参数化系数</param>
        /// <returns>线段上的点</returns>
        public Point2d PointAt(double t) => new Point2d(
            _fromX + t * (_toX - _fromX),
            _fromY + t * (_toY - _fromY));

        /// <summary>
        /// 计算线段上距离给定点最近的点
        /// </summary>
        /// <param name="point">二维点</param>
        /// <returns>线段上最近的点</returns>
        public Point2d ClosestPoint(Point2d point)
        {
            double dx = _toX - _fromX;
            double dy = _toY - _fromY;
            double lenSq = dx * dx + dy * dy;

            if (lenSq < Precision.SquareConfusion)
                return new Point2d(_fromX, _fromY); // 线段退化

            double px = point.X - _fromX;
            double py = point.Y - _fromY;
            double t = (px * dx + py * dy) / lenSq;
            t = Math.Clamp(t, 0.0, 1.0);

            return new Point2d(_fromX + t * dx, _fromY + t * dy);
        }

        /// <summary>
        /// 计算给定点到线段的距离
        /// </summary>
        /// <param name="point">二维点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point2d point)
        {
            Point2d closest = ClosestPoint(point);
            double dx = point.X - closest.X;
            double dy = point.Y - closest.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// 判断两条二维线段是否相交
        /// 使用叉积符号法判断
        /// </summary>
        /// <param name="other">另一条线段</param>
        /// <returns>是否相交</returns>
        public bool Intersects(Segment2d other)
        {
            double d1 = Cross2d(_fromX, _fromY, _toX, _toY, other._fromX, other._fromY);
            double d2 = Cross2d(_fromX, _fromY, _toX, _toY, other._toX, other._toY);
            double d3 = Cross2d(other._fromX, other._fromY, other._toX, other._toY, _fromX, _fromY);
            double d4 = Cross2d(other._fromX, other._fromY, other._toX, other._toY, _toX, _toY);

            // 一般情况：叉积符号不同
            if (((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0)) &&
                ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0)))
                return true;

            // 共线情况：检查端点是否在另一条线段上
            if (Math.Abs(d1) < Precision.Confusion && OnSegment(_fromX, _fromY, _toX, _toY, other._fromX, other._fromY))
                return true;
            if (Math.Abs(d2) < Precision.Confusion && OnSegment(_fromX, _fromY, _toX, _toY, other._toX, other._toY))
                return true;
            if (Math.Abs(d3) < Precision.Confusion && OnSegment(other._fromX, other._fromY, other._toX, other._toY, _fromX, _fromY))
                return true;
            if (Math.Abs(d4) < Precision.Confusion && OnSegment(other._fromX, other._fromY, other._toX, other._toY, _toX, _toY))
                return true;

            return false;
        }

        /// <summary>
        /// 二维叉积：向量(ax,ay)→(bx,by) 与 向量(ax,ay)→(cx,cy) 的叉积
        /// </summary>
        private static double Cross2d(double ax, double ay, double bx, double by, double cx, double cy)
        {
            return (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
        }

        /// <summary>
        /// 判断点(px,py)是否在线段(ax,ay)-(bx,by)上（假设已知共线）
        /// </summary>
        private static bool OnSegment(double ax, double ay, double bx, double by, double px, double py)
        {
            return px >= Math.Min(ax, bx) - Precision.Confusion &&
                   px <= Math.Max(ax, bx) + Precision.Confusion &&
                   py >= Math.Min(ay, by) - Precision.Confusion &&
                   py <= Math.Max(ay, by) + Precision.Confusion;
        }

        public static bool operator ==(Segment2d a, Segment2d b) =>
            a._fromX == b._fromX && a._fromY == b._fromY && a._toX == b._toX && a._toY == b._toY;

        public static bool operator !=(Segment2d a, Segment2d b) => !(a == b);

        public bool Equals(Segment2d other) => this == other;
        public override bool Equals(object? obj) => obj is Segment2d s && this == s;
        public override int GetHashCode() => HashCode.Combine(_fromX, _fromY, _toX, _toY);
        public override string ToString() => $"Segment2d(({_fromX},{_fromY}) → ({_toX},{_toY}))";
    }
}
