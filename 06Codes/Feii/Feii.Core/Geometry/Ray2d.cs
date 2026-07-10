namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维射线
    /// 参考 geometry4Sharp 的 Ray2d 实现
    /// 由起点和方向定义的半无限射线
    /// </summary>
    public struct Ray2d : IEquatable<Ray2d>
    {
        private Point2d _origin;
        private Vector2d _direction;

        /// <summary>起点X坐标</summary>
        public double OriginX { get => _origin.m_x; set => _origin.m_x = value; }
        /// <summary>起点Y坐标</summary>
        public double OriginY { get => _origin.m_y; set => _origin.m_y = value; }
        /// <summary>方向X分量（单位向量）</summary>
        public double DirectionX { get => _direction.m_x; set => _direction.m_x = value; }
        /// <summary>方向Y分量（单位向量）</summary>
        public double DirectionY { get => _direction.m_y; set => _direction.m_y = value; }

        /// <summary>射线起点</summary>
        public Point2d Origin { get => _origin; set => _origin = value; }

        /// <summary>射线方向（单位向量）</summary>
        public Vector2d Direction { get => _direction; set { _direction = value; UnitizeDirection(); } }

        /// <summary>
        /// 射线是否有效（起点有效且方向为单位向量）
        /// </summary>
        public bool IsValid =>
            _origin.IsValid && _direction.IsValid &&
            Math.Abs(_direction.Length - 1.0) <= Precision.Confusion;

        /// <summary>
        /// 从起点和方向构造二维射线
        /// </summary>
        /// <param name="origin">射线起点</param>
        /// <param name="direction">射线方向（会被单位化）</param>
        public Ray2d(Point2d origin, Vector2d direction)
        {
            _origin = origin;
            _direction = direction;
            UnitizeDirection();
        }

        /// <summary>
        /// 从起点坐标和方向分量构造二维射线
        /// </summary>
        /// <param name="ox">起点X坐标</param>
        /// <param name="oy">起点Y坐标</param>
        /// <param name="dx">方向X分量</param>
        /// <param name="dy">方向Y分量</param>
        public Ray2d(double ox, double oy, double dx, double dy)
        {
            _origin = new Point2d(ox, oy);
            _direction = new Vector2d(dx, dy);
            UnitizeDirection();
        }

        /// <summary>
        /// 单位化方向向量
        /// </summary>
        private void UnitizeDirection()
        {
            _direction.Unitize();
        }

        /// <summary>
        /// 在参数t处求点（t>=0，t=0为起点）
        /// </summary>
        /// <param name="t">沿射线方向的距离参数</param>
        /// <returns>参数处的点</returns>
        public Point2d PointAt(double t) => _origin + t * _direction;

        /// <summary>
        /// 计算射线上距离给定点最近的点
        /// </summary>
        /// <param name="point">二维点</param>
        /// <returns>射线上最近的点</returns>
        public Point2d ClosestPoint(Point2d point)
        {
            double t = (point - _origin) * _direction;

            // 射线只考虑 t >= 0
            if (t < 0) t = 0;

            return PointAt(t);
        }

        /// <summary>
        /// 计算给定点到射线的距离
        /// </summary>
        /// <param name="point">二维点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point2d point)
        {
            return point.DistanceTo(ClosestPoint(point));
        }

        public static bool operator ==(Ray2d a, Ray2d b) =>
            a._origin == b._origin && a._direction == b._direction;

        public static bool operator !=(Ray2d a, Ray2d b) => !(a == b);

        public bool Equals(Ray2d other) => this == other;
        public override bool Equals(object? obj) => obj is Ray2d r && this == r;
        public override int GetHashCode() => HashCode.Combine(_origin, _direction);
        public override string ToString() => $"Origin=({_origin.m_x},{_origin.m_y}), Direction=({_direction.m_x},{_direction.m_y})";
    }
}
