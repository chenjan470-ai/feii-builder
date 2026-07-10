namespace Feii.Core.Geometry.HiddenLine
{
    /// <summary>
    /// 隐藏线绘制线段
    /// 对标 Rhino.Geometry.HiddenLineDrawingSegment
    /// 表示隐藏线计算结果中的一条线段
    /// </summary>
    public sealed class HiddenLineDrawingSegment
    {
        private readonly Point3d _startPoint;
        private readonly Point3d _endPoint;
        private readonly HiddenLineSegmentVisibility _visibility;
        private readonly HiddenLineSegmentType _segmentType;

        /// <summary>起点</summary>
        public Point3d StartPoint => _startPoint;

        /// <summary>终点</summary>
        public Point3d EndPoint => _endPoint;

        /// <summary>可见性</summary>
        public HiddenLineSegmentVisibility Visibility => _visibility;

        /// <summary>线段类型</summary>
        public HiddenLineSegmentType SegmentType => _segmentType;

        /// <summary>线段长度</summary>
        public double Length => _startPoint.DistanceTo(_endPoint);

        /// <summary>线段方向（单位向量）</summary>
        public Vector3d Direction
        {
            get
            {
                var dir = _endPoint - _startPoint;
                return dir.Length > 1e-15 ? dir.Normalized : Vector3d.Zero;
            }
        }

        /// <summary>线段中点</summary>
        public Point3d MidPoint => new Point3d(
            (_startPoint.X + _endPoint.X) / 2.0,
            (_startPoint.Y + _endPoint.Y) / 2.0,
            (_startPoint.Z + _endPoint.Z) / 2.0);

        /// <summary>是否可见</summary>
        public bool IsVisible => _visibility == HiddenLineSegmentVisibility.Visible;

        /// <summary>是否隐藏</summary>
        public bool IsHidden => _visibility == HiddenLineSegmentVisibility.Hidden;

        /// <summary>是否为轮廓线</summary>
        public bool IsSilhouette => _segmentType == HiddenLineSegmentType.Silhouette;

        /// <summary>是否为边界</summary>
        public bool IsBoundary => _segmentType == HiddenLineSegmentType.Boundary;

        /// <summary>是否为折痕</summary>
        public bool IsCrease => _segmentType == HiddenLineSegmentType.Crease;

        public HiddenLineDrawingSegment(
            Point3d startPoint, Point3d endPoint,
            HiddenLineSegmentVisibility visibility,
            HiddenLineSegmentType segmentType)
        {
            _startPoint = startPoint;
            _endPoint = endPoint;
            _visibility = visibility;
            _segmentType = segmentType;
        }

        /// <summary>
        /// 计算线段上指定参数处的点
        /// </summary>
        /// <param name="t">参数（0=起点，1=终点）</param>
        /// <returns>线段上的点</returns>
        public Point3d PointAt(double t)
        {
            return new Point3d(
                _startPoint.X + t * (_endPoint.X - _startPoint.X),
                _startPoint.Y + t * (_endPoint.Y - _startPoint.Y),
                _startPoint.Z + t * (_endPoint.Z - _startPoint.Z));
        }

        /// <summary>
        /// 计算点到线段的最短距离
        /// </summary>
        /// <param name="point">查询点</param>
        /// <returns>最短距离</returns>
        public double DistanceTo(Point3d point)
        {
            var dir = _endPoint - _startPoint;
            double lenSq = dir.Length * dir.Length;
            if (lenSq < 1e-30)
                return point.DistanceTo(_startPoint);

            double t = Math.Clamp(Vector3d.DotProduct(point - _startPoint, dir) / lenSq, 0.0, 1.0);
            Point3d closest = PointAt(t);
            return point.DistanceTo(closest);
        }

        /// <summary>
        /// 判断线段是否有效（长度大于零）
        /// </summary>
        public bool IsValid => Length > 1e-15;
    }
}
