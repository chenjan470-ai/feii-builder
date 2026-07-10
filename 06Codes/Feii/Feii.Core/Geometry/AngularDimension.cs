namespace Feii.Core.Geometry
{
    /// <summary>
    /// 角度标注
    /// 对标 Rhino.Geometry.AngularDimension
    /// </summary>
    public class AngularDimension : Dimension
    {
        private Point3d _center;
        private double _startAngle;
        private double _endAngle;
        private double _radius;

        /// <summary>角度中心点</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>起始角度（弧度）</summary>
        public double StartAngle { get => _startAngle; set => _startAngle = value; }

        /// <summary>终止角度（弧度）</summary>
        public double EndAngle { get => _endAngle; set => _endAngle = value; }

        /// <summary>标注半径</summary>
        public double Radius { get => _radius; set => _radius = value; }

        /// <summary>测量值（角度，弧度）</summary>
        public override double Measurement => Math.Abs(_endAngle - _startAngle);

        public AngularDimension() { _center = Point3d.Origin; _radius = 1.0; }

        public AngularDimension(Plane plane, Point3d center, double startAngle, double endAngle, double radius)
            : base(plane, $"{(endAngle - startAngle) * 180.0 / Math.PI:F2}°")
        {
            _center = center;
            _startAngle = startAngle;
            _endAngle = endAngle;
            _radius = radius;
        }

        public override bool Transform(Transform xform)
        {
            var c = _center; c.Transform(xform); _center = c;
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) => new(_center, _center);

        public override GeometryBase Duplicate() =>
            new AngularDimension(Plane, _center, _startAngle, _endAngle, _radius);
    }
}
