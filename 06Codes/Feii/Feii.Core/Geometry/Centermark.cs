namespace Feii.Core.Geometry
{
    /// <summary>
    /// 中心标记
    /// 对标 Rhino.Geometry.Centermark
    /// </summary>
    public struct Centermark
    {
        private Point3d _center;
        private double _size;

        /// <summary>中心点</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>标记大小</summary>
        public double Size { get => _size; set => _size = value; }

        /// <summary>是否有效</summary>
        public bool IsValid => _center.IsValid && _size > 0;

        public Centermark(Point3d center, double size)
        {
            _center = center;
            _size = size;
        }
    }
}
