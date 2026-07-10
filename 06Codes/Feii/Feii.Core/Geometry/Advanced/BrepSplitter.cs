using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep分割器
    /// 根据交集结果分割边和面
    /// </summary>
    public class BrepSplitter
    {
        private double _tolerance = 1e-6;

        public double Tolerance
        {
            get => _tolerance;
            set => _tolerance = value;
        }

        public Brep? SplitBrep(Brep brep, BrepIntersectionCalculator intersections)
        {
            if (brep == null || intersections == null)
                return brep;

            Brep? result = brep.Duplicate() as Brep;

            SplitEdges(result, intersections);
            SplitFaces(result, intersections);

            return result;
        }

        private void SplitEdges(Brep? brep, BrepIntersectionCalculator intersections)
        {
            var edgesToSplit = new Dictionary<int, List<double>>();

            foreach (var edgeFace in intersections.EdgeFaceIntersections)
            {
                if (edgeFace.HasIntersection && edgeFace.IntersectionPoints.Count > 0)
                {
                    if (!edgesToSplit.ContainsKey(edgeFace.EdgeIndex))
                        edgesToSplit[edgeFace.EdgeIndex] = new();

                    if (brep == null) continue;
                    var edge = brep.Edges[edgeFace.EdgeIndex];
                    if (edge.Curve == null) continue;
                    foreach (var point in edgeFace.IntersectionPoints)
                    {
                        double t = FindParameterOnCurve(edge.Curve, point);
                        if (t >= edge.Domain.T0 + _tolerance && t <= edge.Domain.T1 - _tolerance)
                            edgesToSplit[edgeFace.EdgeIndex].Add(t);
                    }
                }
            }

            foreach (var edgeEdge in intersections.EdgeEdgeIntersections)
            {
                if (edgeEdge.HasIntersection && edgeEdge.IntersectionEvents.Count > 0)
                {
                    if (!edgesToSplit.ContainsKey(edgeEdge.EdgeIndexA))
                        edgesToSplit[edgeEdge.EdgeIndexA] = new();

                    if (brep == null) continue;
                    foreach (var evt in edgeEdge.IntersectionEvents)
                    {
                        if (evt.ParameterA >= brep.Edges[edgeEdge.EdgeIndexA].Domain.T0 + _tolerance &&
                            evt.ParameterA <= brep.Edges[edgeEdge.EdgeIndexA].Domain.T1 - _tolerance)
                        {
                            edgesToSplit[edgeEdge.EdgeIndexA].Add(evt.ParameterA);
                        }
                    }
                }
            }

            foreach (var kvp in edgesToSplit)
            {
                var parameters = kvp.Value;
                parameters.Sort();
                var uniqueParams = RemoveDuplicateParameters(parameters);
                edgesToSplit[kvp.Key] = uniqueParams;
            }

            PerformEdgeSplits(brep, edgesToSplit);
        }

        private static void PerformEdgeSplits(Brep? brep, Dictionary<int, List<double>> edgesToSplit)
        {
            foreach (var kvp in edgesToSplit)
            {
                int edgeIdx = kvp.Key;
                var parameters = kvp.Value;

                if (brep == null || edgeIdx < 0 || edgeIdx >= brep.Edges.Count) continue;
                if (parameters.Count == 0) continue;

                var edge = brep.Edges[edgeIdx];
                var curve = edge.Curve;
                if (curve == null) continue;

                var splitParams = new List<double> { edge.Domain.T0 };
                splitParams.AddRange(parameters);
                splitParams.Add(edge.Domain.T1);

                int currentStartVertex = edge.StartVertex;

                for (int i = 0; i < splitParams.Count - 1; i++)
                {
                    double t0 = splitParams[i];
                    double t1 = splitParams[i + 1];

                    if (i == 0)
                    {
                        edge.Domain = new Interval(t0, t1);
                    }
                    else
                    {
                        Point3d splitPoint = curve.PointAt(t0);
                        var newVertex = brep.AddVertex(splitPoint);
                        var newEdge = brep.AddEdge(curve, currentStartVertex, newVertex.VertexIndex, new Interval(t0, t1));
                        newEdge.Tolerance = edge.Tolerance;
                        currentStartVertex = newVertex.VertexIndex;
                    }
                }

                if (splitParams.Count > 2)
                    edge.EndVertex = currentStartVertex;
            }
        }

        private void SplitFaces(Brep? brep, BrepIntersectionCalculator intersections)
        {
            foreach (var faceFace in intersections.FaceFaceIntersections)
            {
                if (faceFace.HasIntersection && faceFace.IntersectionCurves.Count > 0)
                    SplitFaceWithCurves(brep, faceFace.FaceIndexA, faceFace.IntersectionCurves);
            }
        }

        private void SplitFaceWithCurves(Brep? brep, int faceIndex, List<Curve> curves)
        {
            if (brep == null) return;
            if (faceIndex < 0 || faceIndex >= brep.Faces.Count)
                return;

            var face = brep.Faces[faceIndex];
            var surface = face.Surface;

            foreach (var curve in curves)
            {
                var curveOnSurface = ProjectCurveToSurface(curve, surface!);
                if (curveOnSurface == null) continue;

                Point3d trimStart = curveOnSurface.PointAt(curveOnSurface.Domain.T0);
                Point3d trimEnd = curveOnSurface.PointAt(curveOnSurface.Domain.T1);

                bool isClosedTrim = trimStart.DistanceTo(trimEnd) < _tolerance;

                if (isClosedTrim)
                {
                    var newLoop = brep.AddLoop(faceIndex);
                    var newVertex = brep.AddVertex(surface!.PointAt(trimStart.X, trimStart.Y));
                    var newEdge = brep.AddEdge(curveOnSurface!, newVertex.VertexIndex, newVertex.VertexIndex, curveOnSurface!.Domain);
                    brep.AddTrim(newEdge.EdgeIndex, newLoop.LoopIndex, curveOnSurface, false);
                }
                else
                {
                    var startVertex = brep.AddVertex(surface!.PointAt(trimStart.X, trimStart.Y));
                    var endVertex = brep.AddVertex(surface.PointAt(trimEnd.X, trimEnd.Y));
                    var splitEdge = brep.AddEdge(curve, startVertex.VertexIndex, endVertex.VertexIndex, curve.Domain);

                    var newFace = brep.AddFace(surface);
                    var newLoop = brep.AddLoop(newFace.FaceIndex);

                    brep.AddTrim(splitEdge.EdgeIndex, newLoop.LoopIndex, curveOnSurface, false);

                    var outerLoopIdx = face.LoopIndices.Count > 0 ? face.LoopIndices[0] : -1;
                    if (outerLoopIdx >= 0)
                        brep.AddTrim(splitEdge.EdgeIndex, outerLoopIdx, curveOnSurface, true);

                    CopyAllTrimsToNewFace(brep, faceIndex, newFace.FaceIndex, splitEdge.EdgeIndex);
                }
            }
        }

        private static void CopyAllTrimsToNewFace(Brep brep, int originalFaceIndex, int newFaceIndex, int splitEdgeIndex)
        {
            if (originalFaceIndex < 0 || originalFaceIndex >= brep.Faces.Count) return;
            if (newFaceIndex < 0 || newFaceIndex >= brep.Faces.Count) return;

            var originalFace = brep.Faces[originalFaceIndex];
            var newFace = brep.Faces[newFaceIndex];

            bool hasOuterLoop = newFace.LoopIndices.Count > 0;
            int newOuterLoopIdx = hasOuterLoop ? newFace.LoopIndices[0] : -1;

            foreach (var loopIdx in originalFace.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                var loop = brep.Loops[loopIdx];

                bool isOuterLoop = (loopIdx == originalFace.LoopIndices[0]);

                if (isOuterLoop && hasOuterLoop)
                {
                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        var trim = brep.Trims[trimIdx];
                        if (trim.EdgeIndex == splitEdgeIndex) continue;
                        brep.AddTrim(trim.EdgeIndex, newOuterLoopIdx, trim.TrimCurve2d, trim.IsReversed);
                    }
                }
                else if (!isOuterLoop)
                {
                    var innerLoop = brep.AddLoop(newFaceIndex);
                    foreach (int trimIdx in loop.TrimIndices)
                    {
                        var trim = brep.Trims[trimIdx];
                        brep.AddTrim(trim.EdgeIndex, innerLoop.LoopIndex, trim.TrimCurve2d, trim.IsReversed);
                    }
                }
            }
        }

        private double FindParameterOnCurve(Curve curve, Point3d point)
        {
            double minT = curve.Domain.T0;
            double maxT = curve.Domain.T1;

            double bestT = FindParameterAdaptive(curve, point, minT, maxT, 0, 8);

            return RefineParameter(curve, point, bestT);
        }

        private double FindParameterAdaptive(Curve curve, Point3d point, double t0, double t1, int depth, int maxDepth)
        {
            if (depth >= maxDepth || (t1 - t0) < _tolerance * 0.01)
                return (t0 + t1) * 0.5;

            int segmentCount = 4;
            double step = (t1 - t0) / segmentCount;

            double bestT = t0;
            double minDist = double.MaxValue;

            var candidates = new List<(double T, double Dist)>();
            for (int i = 0; i <= segmentCount; i++)
            {
                double t = t0 + i * step;
                Point3d pt = curve.PointAt(t);
                double dist = pt.DistanceTo(point);
                candidates.Add((t, dist));

                if (dist < minDist)
                {
                    minDist = dist;
                    bestT = t;
                }
            }

            if (minDist < _tolerance)
                return bestT;

            int bestIdx = 0;
            for (int i = 0; i < candidates.Count; i++)
            {
                if (candidates[i].Dist == minDist)
                {
                    bestIdx = i;
                    break;
                }
            }

            double newT0 = bestIdx > 0 ? candidates[bestIdx - 1].T : t0;
            double newT1 = bestIdx < segmentCount ? candidates[bestIdx + 1].T : t1;

            return FindParameterAdaptive(curve, point, newT0, newT1, depth + 1, maxDepth);
        }

        private double RefineParameter(Curve curve, Point3d point, double initialT)
        {
            double t = initialT;
            int maxIterations = 20;

            for (int i = 0; i < maxIterations; i++)
            {
                Point3d pt = curve.PointAt(t);
                Vector3d tangent = curve.TangentAt(t);
                Vector3d diff = point - pt;

                double distance = diff.Length;
                if (distance < _tolerance)
                    break;

                double dot = Vector3d.DotProduct(tangent, diff);
                double tangentLengthSq = tangent.Length * tangent.Length;

                if (tangentLengthSq > 1e-15)
                {
                    double delta = dot / tangentLengthSq;
                    t += delta;

                    if (t < curve.Domain.T0 || t > curve.Domain.T1)
                        break;
                }
                else
                {
                    break;
                }
            }

            return t;
        }

        private List<double> RemoveDuplicateParameters(List<double> parameters)
        {
            var result = new List<double>();

            foreach (var t in parameters)
            {
                bool isDuplicate = false;
                foreach (var existing in result)
                {
                    if (Math.Abs(t - existing) < _tolerance)
                    {
                        isDuplicate = true;
                        break;
                    }
                }

                if (!isDuplicate)
                    result.Add(t);
            }

            return result;
        }

        private Curve? ProjectCurveToSurface(Curve curve, Surface surface)
        {
            if (curve == null || surface == null)
                return null;

            var uvPoints = new List<Point2d>();
            var domain = curve.Domain;

            var sampleParams = AdaptiveSampleCurve(curve, domain, 8, _tolerance);

            foreach (double t in sampleParams)
            {
                Point3d point = curve.PointAt(t);

                if (FindClosestUVOnSurface(surface, point, out double u, out double v))
                    uvPoints.Add(new Point2d(u, v));
            }

            if (uvPoints.Count < 2)
                return null;

            var polylinePoints = uvPoints.Select(p => new Point3d(p.X, p.Y, 0.0)).ToList();
            var polyline = new Polyline(polylinePoints);
            return new PolylineCurve(polyline);
        }

        private static List<double> AdaptiveSampleCurve(Curve curve, Interval domain, int maxDepth, double tolerance)
        {
            var result = new List<double> { domain.T0 };
            AdaptiveSampleRecursive(curve, domain.T0, domain.T1, 0, maxDepth, tolerance, result);
            result.Add(domain.T1);
            return result;
        }

        private static void AdaptiveSampleRecursive(Curve curve, double t0, double t1, int depth, int maxDepth, double tolerance, List<double> result)
        {
            if (depth >= maxDepth)
                return;

            double tMid = (t0 + t1) * 0.5;

            Vector3d tangent0 = curve.TangentAt(t0);
            Vector3d tangent1 = curve.TangentAt(t1);
            Vector3d tangentMid = curve.TangentAt(tMid);

            double angle0 = Vector3d.AngleBetween(tangent0, tangentMid);
            double angle1 = Vector3d.AngleBetween(tangentMid, tangent1);

            if (angle0 > tolerance || angle1 > tolerance)
            {
                AdaptiveSampleRecursive(curve, t0, tMid, depth + 1, maxDepth, tolerance, result);
                result.Add(tMid);
                AdaptiveSampleRecursive(curve, tMid, t1, depth + 1, maxDepth, tolerance, result);
            }
        }

        private bool FindClosestUVOnSurface(Surface surface, Point3d point, out double u, out double v)
        {
            u = (surface.DomainU.T0 + surface.DomainU.T1) * 0.5;
            v = (surface.DomainV.T0 + surface.DomainV.T1) * 0.5;

            int maxIterations = 20;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                Point3d surfacePt = surface.PointAt(u, v);
                Vector3d diff = point - surfacePt;

                if (diff.Length < _tolerance)
                    return true;

                Vector3d du = surface.DerivativeAt(u, v, 1, 0);
                Vector3d dv = surface.DerivativeAt(u, v, 0, 1);

                double f1 = Vector3d.DotProduct(du, diff);
                double f2 = Vector3d.DotProduct(dv, diff);

                double a11 = Vector3d.DotProduct(du, du);
                double a12 = Vector3d.DotProduct(du, dv);
                double a22 = Vector3d.DotProduct(dv, dv);

                double det = a11 * a22 - a12 * a12;
                if (Math.Abs(det) < 1e-15)
                    break;

                double deltaU = (a22 * f1 - a12 * f2) / det;
                double deltaV = (a11 * f2 - a12 * f1) / det;

                u += deltaU;
                v += deltaV;

                u = Math.Clamp(u, surface.DomainU.T0, surface.DomainU.T1);
                v = Math.Clamp(v, surface.DomainV.T0, surface.DomainV.T1);
            }

            Point3d finalPt = surface.PointAt(u, v);
            return point.DistanceTo(finalPt) < _tolerance * 100;
        }
    }
}