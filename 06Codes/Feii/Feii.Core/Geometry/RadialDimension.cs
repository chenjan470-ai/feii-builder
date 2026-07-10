using System.Globalization;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 径向标注
    /// 对标 Rhino.Geometry.RadialDimension
    /// </summary>
    public class RadialDimension : Dimension
    {
        private Point3d _center;
        private Point3d _radiusPoint;

        /// <summary>圆心</summary>
        public Point3d Center { get => _center; set => _center = value; }

        /// <summary>半径点</summary>
        public Point3d RadiusPoint { get => _radiusPoint; set => _radiusPoint = value; }

        /// <summary>半径值</summary>
        public double Radius => _center.DistanceTo(_radiusPoint);

        /// <summary>测量值（半径）</summary>
        public override double Measurement => Radius;

        public RadialDimension() { _center = Point3d.Origin; _radiusPoint = Point3d.Origin; }

        public RadialDimension(Plane plane, Point3d center, Point3d radiusPoint)
            : base(plane, center.DistanceTo(radiusPoint).ToString("F2", CultureInfo.InvariantCulture))
        {
            _center = center;
            _radiusPoint = radiusPoint;
        }

        public override bool Transform(Transform xform)
        {
            var c = _center; c.Transform(xform); _center = c;
            var r = _radiusPoint; r.Transform(xform); _radiusPoint = r;
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) =>
            new BoundingBox(new[] { _center, _radiusPoint }.AsSpan());

        public override GeometryBase Duplicate() =>
            new RadialDimension(Plane, _center, _radiusPoint);
    }
}
