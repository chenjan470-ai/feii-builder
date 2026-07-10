namespace Feii.Core.Geometry
{
    /// <summary>
    /// 箭头
    /// 对标 Rhino.Geometry.Arrowhead
    /// </summary>
    public struct Arrowhead
    {
        private Point3d _origin;
        private Vector3d _direction;
        private double _width;
        private double _height;

        /// <summary>箭头原点</summary>
        public Point3d Origin { get => _origin; set => _origin = value; }

        /// <summary>箭头方向</summary>
        public Vector3d Direction { get => _direction; set => _direction = value; }

        /// <summary>箭头宽度</summary>
        public double Width { get => _width; set => _width = value; }

        /// <summary>箭头高度</summary>
        public double Height { get => _height; set => _height = value; }

        /// <summary>是否有效</summary>
        public bool IsValid => _origin.IsValid && _direction.IsValid && _width > 0 && _height > 0;

        public Arrowhead(Point3d origin, Vector3d direction, double width, double height)
        {
            _origin = origin;
            _direction = direction;
            _width = width;
            _height = height;
        }
    }
}
