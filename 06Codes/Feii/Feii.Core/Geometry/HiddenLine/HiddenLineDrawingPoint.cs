namespace Feii.Core.Geometry.HiddenLine
{
    /// <summary>
    /// 隐藏线绘制点
    /// 对标 Rhino.Geometry.HiddenLineDrawingPoint
    /// 表示隐藏线计算结果中的特征点（轮廓点、折痕点、边界点、交点等）
    /// </summary>
    public sealed class HiddenLineDrawingPoint
    {
        private readonly Point3d _location;
        private readonly HiddenLinePointType _pointType;
        private readonly HiddenLineSegmentVisibility _visibility;

        /// <summary>点位置</summary>
        public Point3d Location => _location;

        /// <summary>点类型</summary>
        public HiddenLinePointType PointType => _pointType;

        /// <summary>可见性</summary>
        public HiddenLineSegmentVisibility Visibility => _visibility;

        /// <summary>是否可见</summary>
        public bool IsVisible => _visibility == HiddenLineSegmentVisibility.Visible;

        /// <summary>是否有效</summary>
        public bool IsValid => _location.IsValid;

        public HiddenLineDrawingPoint(Point3d location, HiddenLinePointType pointType, HiddenLineSegmentVisibility visibility)
        {
            _location = location;
            _pointType = pointType;
            _visibility = visibility;
        }
    }
}
