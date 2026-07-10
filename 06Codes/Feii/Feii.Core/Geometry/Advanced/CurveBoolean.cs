using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 曲线布尔运算
    /// 使用正式的 Geometry.BooleanOperation 枚举
    /// </summary>
    public class CurveBoolean
    {
        private readonly List<Curve> _curves = [];
        private Geometry.BooleanOperation _operation = Geometry.BooleanOperation.Union;

        public Geometry.BooleanOperation Operation { get => _operation; set => _operation = value; }
        public IReadOnlyList<Curve> Curves => _curves;

        public void AddCurve(Curve curve)
        {
            ArgumentNullException.ThrowIfNull(curve);
            _curves.Add(curve);
        }

        public void Clear() => _curves.Clear();

        public List<Curve> Compute()
        {
            if (_curves.Count < 2) return [.. _curves];

            return _operation switch
            {
                Geometry.BooleanOperation.Union => ComputeUnion(),
                Geometry.BooleanOperation.Intersection => ComputeIntersection(),
                Geometry.BooleanOperation.Difference => ComputeDifference(),
                _ => [.. _curves]
            };
        }

        public Result<Curve[]> BooleanUnion(Curve[] subjects)
        {
            ArgumentNullException.ThrowIfNull(subjects);

            if (subjects.Length < 2)
                return Result<Curve[]>.Failure(ErrorCodes.Geom.InvalidGeometry, "at least 2 curves required for union");

            _curves.Clear();
            _operation = Geometry.BooleanOperation.Union;
            foreach (var c in subjects) AddCurve(c);
            var result = Compute();
            return Result<Curve[]>.Success([.. result]);
        }

        public Result<Curve[]> BooleanDifference(Curve[] subjects, Curve[] clips)
        {
            ArgumentNullException.ThrowIfNull(subjects);
            ArgumentNullException.ThrowIfNull(clips);

            if (subjects.Length == 0)
                return Result<Curve[]>.Failure(ErrorCodes.Geom.InvalidGeometry, "no subject curves");

            _curves.Clear();
            _operation = Geometry.BooleanOperation.Difference;
            foreach (var c in subjects) AddCurve(c);
            foreach (var c in clips) AddCurve(c);
            var result = Compute();
            return Result<Curve[]>.Success([.. result]);
        }

        public Result<Curve[]> BooleanIntersection(Curve[] subjects, Curve[] clips)
        {
            ArgumentNullException.ThrowIfNull(subjects);
            ArgumentNullException.ThrowIfNull(clips);

            if (subjects.Length == 0 || clips.Length == 0)
                return Result<Curve[]>.Failure(ErrorCodes.Geom.InvalidGeometry, "no curve input");

            _curves.Clear();
            _operation = Geometry.BooleanOperation.Intersection;
            foreach (var c in subjects) AddCurve(c);
            foreach (var c in clips) AddCurve(c);
            var result = Compute();
            return Result<Curve[]>.Success([.. result]);
        }

        private List<Curve> ComputeUnion()
        {
            var result = new List<Curve>();
            var processed = new bool[_curves.Count];

            for (int i = 0; i < _curves.Count; i++)
            {
                if (processed[i]) continue;

                var segments = new List<Curve> { _curves[i] };
                processed[i] = true;

                for (int j = 0; j < _curves.Count; j++)
                {
                    if (processed[j]) continue;

                    var intersections = FindCurveIntersections(_curves[i], _curves[j]);
                    if (intersections.Count == 0) continue;

                    processed[j] = true;

                    foreach (var t in intersections)
                    {
                        var splitParts = SplitCurveAt(_curves[j], t);
                        foreach (var part in splitParts)
                        {
                            if (!IsCurveInsideRegion(part, _curves[i]))
                                segments.Add(part);
                        }
                    }
                }

                result.AddRange(segments);
            }

            for (int i = 0; i < _curves.Count; i++)
            {
                if (!processed[i])
                    result.Add(_curves[i]);
            }

            return result;
        }

        private List<Curve> ComputeIntersection()
        {
            var result = new List<Curve>();

            for (int i = 0; i < _curves.Count; i++)
            {
                for (int j = i + 1; j < _curves.Count; j++)
                {
                    var intersections = FindCurveIntersections(_curves[i], _curves[j]);
                    if (intersections.Count < 2) continue;

                    var sortedParams = new List<double>(intersections);
                    sortedParams.Sort();

                    for (int k = 0; k < sortedParams.Count - 1; k++)
                    {
                        double t0 = sortedParams[k];
                        double t1 = sortedParams[k + 1];
                        double tMid = (t0 + t1) / 2;
                        Point3d midPt = _curves[i].PointAt(tMid);

                        if (IsPointNearCurve(midPt, _curves[j]))
                        {
                            var segment = ExtractCurveSegment(_curves[i], t0, t1);
                            if (segment is not null)
                                result.Add(segment);
                        }
                    }
                }
            }

            return result;
        }

        private List<Curve> ComputeDifference()
        {
            if (_curves.Count < 2) return [];

            var result = new List<Curve>();
            var baseCurve = _curves[0];

            for (int j = 1; j < _curves.Count; j++)
            {
                var intersections = FindCurveIntersections(baseCurve, _curves[j]);
                if (intersections.Count == 0) continue;

                var sortedParams = new List<double>(intersections);
                sortedParams.Sort();

                for (int k = 0; k < sortedParams.Count - 1; k++)
                {
                    double t0 = sortedParams[k];
                    double t1 = sortedParams[k + 1];
                    double tMid = (t0 + t1) / 2;
                    Point3d midPt = baseCurve.PointAt(tMid);

                    if (!IsPointNearCurve(midPt, _curves[j]))
                    {
                        var segment = ExtractCurveSegment(baseCurve, t0, t1);
                        if (segment is not null)
                            result.Add(segment);
                    }
                }
            }

            if (result.Count == 0)
                result.Add(baseCurve);

            return result;
        }

        private static List<double> FindCurveIntersections(Curve curveA, Curve curveB)
        {
            var result = new List<double>();
            int samples = 100;
            double tol = 1e-6;

            for (int i = 0; i <= samples; i++)
            {
                double tA = curveA.Domain.T0 + (curveA.Domain.T1 - curveA.Domain.T0) * i / samples;
                Point3d ptA = curveA.PointAt(tA);

                if (curveB.ClosestPointTo(ptA, out double tB, tol))
                {
                    Point3d ptB = curveB.PointAt(tB);
                    if (ptA.DistanceTo(ptB) < tol * 10)
                    {
                        bool isDuplicate = false;
                        foreach (var existing in result)
                        {
                            if (Math.Abs(tA - existing) < tol * 100)
                            {
                                isDuplicate = true;
                                break;
                            }
                        }
                        if (!isDuplicate)
                            result.Add(tA);
                    }
                }
            }

            return result;
        }

        private static List<Curve> SplitCurveAt(Curve curve, double t)
        {
            if (curve is NurbsCurve nurbsCurve)
            {
                var splitResult = nurbsCurve.Split(t);
                return splitResult is not null
                    ? [.. splitResult.Select(c => (Curve)c)]
                    : [curve];
            }

            return [curve];
        }

        private static bool IsCurveInsideRegion(Curve curve, Curve boundary)
        {
            double tMid = (curve.Domain.T0 + curve.Domain.T1) / 2;
            Point3d midPt = curve.PointAt(tMid);
            return IsPointNearCurve(midPt, boundary);
        }

        private static bool IsPointNearCurve(Point3d point, Curve curve, double tolerance = 1e-3)
        {
            if (!curve.ClosestPointTo(point, out double t, tolerance))
                return false;

            Point3d closest = curve.PointAt(t);
            return point.DistanceTo(closest) < tolerance;
        }

        private static Curve? ExtractCurveSegment(Curve curve, double t0, double t1)
        {
            if (curve is NurbsCurve nurbsCurve)
            {
                var split1 = nurbsCurve.Split(t0);
                if (split1 is null || split1.Count < 2) return null;

                if (split1[1] is not NurbsCurve nurbsRight) return null;

                double newT1 = t1 - t0;
                double domainLen = nurbsRight.Domain.T1 - nurbsRight.Domain.T0;
                if (domainLen < 1e-15) return null;

                double normalizedT1 = nurbsRight.Domain.T0 + newT1 / (nurbsCurve.Domain.T1 - nurbsCurve.Domain.T0) * domainLen;
                normalizedT1 = Math.Clamp(normalizedT1, nurbsRight.Domain.T0, nurbsRight.Domain.T1);

                var split2 = nurbsRight.Split(normalizedT1);
                if (split2 is null || split2.Count < 1) return null;

                return split2[0];
            }

            return null;
        }
    }
}
