namespace Feii.Core.Geometry
{
    /// <summary>
    /// 填充图案
    /// 对标 Rhino.Geometry.Hatch
    /// </summary>
    public class Hatch : GeometryBase
    {
        private int _patternIndex;
        private double _rotation;
        private double _scale;
        private Point3d _patternOffset;
        private Curves.Curve? _outerCurve;
        private Curves.Curve[] _innerCurves = Array.Empty<Curves.Curve>();

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.Hatch;

        /// <summary>图案索引</summary>
        public int PatternIndex { get => _patternIndex; set => _patternIndex = value; }

        /// <summary>旋转角度（弧度）</summary>
        public double Rotation { get => _rotation; set => _rotation = value; }

        /// <summary>缩放比例</summary>
        public new double Scale { get => _scale; set => _scale = value; }

        /// <summary>图案偏移</summary>
        public Point3d PatternOffset { get => _patternOffset; set => _patternOffset = value; }

        /// <summary>外边界曲线</summary>
        public Curves.Curve? OuterCurve => _outerCurve;

        /// <summary>内边界曲线数组</summary>
        public Curves.Curve[] InnerCurves => _innerCurves;

        public Hatch() { _patternIndex = 0; _rotation = 0; _scale = 1.0; _patternOffset = Point3d.Origin; }

        public Hatch(Curves.Curve outerCurve, int patternIndex, double rotation, double scale)
        {
            _outerCurve = outerCurve;
            _patternIndex = patternIndex;
            _rotation = rotation;
            _scale = scale;
            _patternOffset = Point3d.Origin;
        }

        public Hatch(Curves.Curve outerCurve, Curves.Curve[] innerCurves, int patternIndex, double rotation, double scale)
        {
            _outerCurve = outerCurve;
            _innerCurves = innerCurves ?? Array.Empty<Curves.Curve>();
            _patternIndex = patternIndex;
            _rotation = rotation;
            _scale = scale;
            _patternOffset = Point3d.Origin;
        }

        public override bool Transform(Transform xform)
        {
            if (_outerCurve != null) _outerCurve.Transform(xform);
            for (int i = 0; i < _innerCurves.Length; i++) _innerCurves[i].Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate)
        {
            if (_outerCurve == null) return BoundingBox.Unset;
            var bbox = _outerCurve.GetBoundingBox(accurate);
            foreach (var inner in _innerCurves)
                bbox = bbox.Union(inner.GetBoundingBox(accurate));
            return bbox;
        }

        public override GeometryBase Duplicate()
        {
            var outerDup = _outerCurve != null ? (Curves.Curve)_outerCurve.Duplicate() : null;
            var innerDup = new Curves.Curve[_innerCurves.Length];
            for (int i = 0; i < _innerCurves.Length; i++)
                innerDup[i] = (Curves.Curve)_innerCurves[i].Duplicate();
            return new Hatch(outerDup!, innerDup, _patternIndex, _rotation, _scale);
        }
    }
}
