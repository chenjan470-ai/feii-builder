using System.Globalization;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 线性标注
    /// 对标 Rhino.Geometry.LinearDimension
    /// </summary>
    public class LinearDimension : Dimension
    {
        private Point3d _startPoint;
        private Point3d _endPoint;

        /// <summary>标注起点</summary>
        public Point3d StartPoint { get => _startPoint; set => _startPoint = value; }

        /// <summary>标注终点</summary>
        public Point3d EndPoint { get => _endPoint; set => _endPoint = value; }

        /// <summary>测量值（两点之间的距离）</summary>
        public override double Measurement => _startPoint.DistanceTo(_endPoint);

        public LinearDimension() { _startPoint = Point3d.Origin; _endPoint = Point3d.Origin; }

        public LinearDimension(Plane plane, Point3d startPoint, Point3d endPoint)
            : base(plane, startPoint.DistanceTo(endPoint).ToString("F2", CultureInfo.InvariantCulture))
        {
            _startPoint = startPoint;
            _endPoint = endPoint;
        }

        public override bool Transform(Transform xform)
        {
            var sp = _startPoint; sp.Transform(xform); _startPoint = sp;
            var ep = _endPoint; ep.Transform(xform); _endPoint = ep;
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate) =>
            new BoundingBox(new[] { _startPoint, _endPoint }.AsSpan());

        public override GeometryBase Duplicate() =>
            new LinearDimension(Plane, _startPoint, _endPoint);
    }
}
