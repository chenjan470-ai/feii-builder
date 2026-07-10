namespace Feii.Core.Geometry.Curves
{
    public class CurveSegment
    {
        private readonly Curve _curve;
        private readonly Interval _domain;

        public Curve Curve => _curve;

        public Interval Domain => _domain;

        public Point3d StartPoint => _curve.PointAt(_domain.T0);

        public Point3d EndPoint => _curve.PointAt(_domain.T1);

        public double Length
        {
            get
            {
                double fullLength = _curve.Length;
                double ratio = _domain.Length / _curve.Domain.Length;
                return fullLength * ratio;
            }
        }

        public bool IsValid => _curve != null && _domain.IsValid;

        public CurveSegment(Curve curve, Interval domain)
        {
            _curve = curve;
            _domain = domain;
        }

        public CurveSegment(Curve curve)
        {
            _curve = curve;
            _domain = curve.Domain;
        }

        public Curve ToCurve()
        {
            if (_domain.T0 <= _curve.Domain.T0 + 1e-15 &&
                _domain.T1 >= _curve.Domain.T1 - 1e-15)
            {
                return _curve.DuplicateCurve();
            }

            var nurbsCurve = _curve.ToNurbsCurve();
            if (nurbsCurve == null)
                return _curve.DuplicateCurve();

            nurbsCurve = nurbsCurve.DuplicateCurve() as NurbsCurve ?? nurbsCurve;

            double t0 = _domain.T0;
            double t1 = _domain.T1;

            int knotCount = nurbsCurve.Knots.Count;
            if (knotCount == 0) return nurbsCurve;

            var knotList = nurbsCurve.Knots.ToList();
            for (int i = 0; i < nurbsCurve.Degree; i++)
            {
                knotList.Insert(0, t0);
                knotList.Add(t1);
            }

            knotList.Sort();

            while (knotList.Count > 0 && knotList[0] < t0 - 1e-15)
                knotList.RemoveAt(0);
            while (knotList.Count > 0 && knotList[knotList.Count - 1] > t1 + 1e-15)
                knotList.RemoveAt(knotList.Count - 1);

            nurbsCurve.SetKnots(knotList);

            int startIdx = -1;
            int endIdx = -1;
            for (int i = 0; i < nurbsCurve.ControlPoints.Count; i++)
            {
                double param = nurbsCurve.Knots.Count > i + nurbsCurve.Degree
                    ? nurbsCurve.Knots[i + nurbsCurve.Degree]
                    : t1;
                if (startIdx < 0 && param >= t0 - 1e-15)
                    startIdx = i;
                if (param <= t1 + 1e-15)
                    endIdx = i;
            }

            if (startIdx < 0) startIdx = 0;
            if (endIdx < 0) endIdx = nurbsCurve.ControlPoints.Count - 1;

            var trimmedCurve = new NurbsCurve(
                nurbsCurve.Degree,
                endIdx - startIdx + 1
            );

            for (int i = startIdx; i <= endIdx; i++)
            {
                trimmedCurve.ControlPoints[i - startIdx] = nurbsCurve.ControlPoints[i];
            }

            var trimmedKnots = new List<double>();
            for (int i = startIdx; i <= endIdx + nurbsCurve.Degree; i++)
            {
                if (i < nurbsCurve.Knots.Count)
                    trimmedKnots.Add(nurbsCurve.Knots[i]);
            }
            trimmedCurve.Knots.Clear();
            trimmedCurve.Knots.AddRange(trimmedKnots);

            trimmedCurve.Domain = new Interval(t0, t1);
            return trimmedCurve;
        }

        public Point3d PointAt(double t)
        {
            return _curve.PointAt(_domain.ParameterAt(t));
        }
    }
}
