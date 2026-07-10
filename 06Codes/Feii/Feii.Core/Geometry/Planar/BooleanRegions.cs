using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Planar
{
    public class CurveRegionBoundary : List<CurveSegment>
    {
        public CurveRegionBoundary() : base() { }
        public CurveRegionBoundary(IEnumerable<CurveSegment> segments) : base(segments) { }
    }

    public class CurveRegion : List<CurveRegionBoundary>
    {
        public CurveRegion() : base() { }
        public CurveRegion(IEnumerable<CurveRegionBoundary> boundaries) : base(boundaries) { }
    }

    public class CurveBooleanRegions : IDisposable
    {
        private bool _disposed;
        private Curve[] _planarCurves;
        private CurveRegion[] _curveRegions;
        private int[] _pointIndices;
        private double _tolerance;

        public bool IsValid => _planarCurves != null && _curveRegions != null;

        public int RegionCount => _curveRegions?.Length ?? 0;

        public int PlanarCurveCount => _planarCurves?.Length ?? 0;

        public double Tolerance => _tolerance;

        internal CurveBooleanRegions(Curve[] planarCurves, CurveRegion[] curveRegions, int[] pointIndices, double tolerance)
        {
            _planarCurves = planarCurves;
            _curveRegions = curveRegions;
            _pointIndices = pointIndices;
            _tolerance = tolerance;
        }

        public Curve[] RegionCurves(int regionIndex)
        {
            var list = new List<Curve>();
            if (!IsValid || regionIndex < 0 || regionIndex >= _curveRegions.Length)
                return list.ToArray();

            foreach (var boundary in _curveRegions[regionIndex])
            {
                var curves = new List<Curve>();
                foreach (var segment in boundary)
                {
                    curves.Add(segment.ToCurve());
                }
                var joined = Curve.JoinCurves(curves, 2.1 * _tolerance);
                list.AddRange(joined);
            }
            return list.ToArray();
        }

        public int BoundaryCount(int regionIndex)
        {
            if (!IsValid || regionIndex < 0 || regionIndex >= _curveRegions.Length)
                return 0;
            return _curveRegions[regionIndex].Count;
        }

        public int SegmentCount(int regionIndex, int boundaryIndex)
        {
            if (!IsValid || regionIndex < 0 || regionIndex >= _curveRegions.Length)
                return 0;
            var region = _curveRegions[regionIndex];
            if (boundaryIndex < 0 || boundaryIndex >= region.Count)
                return 0;
            return region[boundaryIndex].Count;
        }

        public int RegionPointIndex(int pointIndex)
        {
            if (_pointIndices == null || pointIndex < 0 || pointIndex >= _pointIndices.Length)
                return -1;
            return _pointIndices[pointIndex];
        }

        public Curve? PlanarCurve(int planarCurveIndex)
        {
            if (_planarCurves == null || planarCurveIndex < 0 || planarCurveIndex >= _planarCurves.Length)
                return null;
            return _planarCurves[planarCurveIndex].DuplicateCurve();
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                _disposed = true;
            }
        }
    }
}
