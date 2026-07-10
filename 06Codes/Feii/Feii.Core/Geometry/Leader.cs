namespace Feii.Core.Geometry
{
    /// <summary>
    /// 引线
    /// 对标 Rhino.Geometry.Leader
    /// </summary>
    public class Leader : AnnotationBase
    {
        private Point3d[] _points = [];

        /// <summary>引线点集合</summary>
        public Point3d[] Points { get => _points; set => _points = value ?? []; }

        public Leader() { }

        public Leader(Plane plane, Point3d[] points)
            : base(plane, string.Empty)
        {
            _points = points ?? [];
        }

        public Leader(Plane plane, Point3d[] points, string text)
            : base(plane, text)
        {
            _points = points ?? [];
        }

        public override bool Transform(Transform xform)
        {
            for (int i = 0; i < _points.Length; i++)
            {
                var p = _points[i]; p.Transform(xform); _points[i] = p;
            }
            base.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate)
        {
            if (_points == null || _points.Length == 0) return BoundingBox.Empty;
            return new BoundingBox(_points.ToArray().AsSpan());
        }

        public override GeometryBase Duplicate()
        {
            var pts = new Point3d[_points.Length];
            Array.Copy(_points, pts, _points.Length);
            return new Leader(Plane, pts, Text);
        }
    }
}
