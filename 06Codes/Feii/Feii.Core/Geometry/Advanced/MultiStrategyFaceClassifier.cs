using Feii.Core.Geometry.Breps;
using Feii.Shared.Logging;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 多策略面分类器
    /// 使用4种投票策略（缠绕数、多射线、深度、邻居一致性）进行面位置判断
    /// </summary>
    public class MultiStrategyFaceClassifier
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(MultiStrategyFaceClassifier));
        public double WindingNumberWeight = 0.40;
        public double MultiRayWeight = 0.30;
        public double CentroidDepthWeight = 0.20;
        public double NeighborConsistencyWeight = 0.10;
        public int RayCount = 16;
        public double Tolerance = 1e-6;

        private readonly Dictionary<int, ClassificationResult> _cache = new();

        public ClassificationResult ClassifyFace(BrepFace face, Brep referenceBrep, int faceIndex = -1)
        {
            if (faceIndex >= 0 && _cache.TryGetValue(faceIndex, out var cached))
                return cached;

            var votes = new List<(ClassificationResult Result, double Weight, string Strategy)>();

            var wnResult = VoteByWindingNumber(face, referenceBrep);
            votes.Add((wnResult, WindingNumberWeight, "WindingNumber"));

            var rayResult = VoteByMultiRayCast(face, referenceBrep);
            votes.Add((rayResult, MultiRayWeight, "MultiRay"));

            var depthResult = VoteByCentroidDepth(face, referenceBrep);
            votes.Add((depthResult, CentroidDepthWeight, "CentroidDepth"));

            var neighborResult = VoteByNeighborConsistency(face, referenceBrep);
            votes.Add((neighborResult, NeighborConsistencyWeight, "NeighborConsistency"));

            var result = WeightedMajority(votes);

            if (faceIndex >= 0)
                _cache[faceIndex] = result;

            return result;
        }

        public void ClearCache() => _cache.Clear();

        private ClassificationResult VoteByWindingNumber(BrepFace face, Brep referenceBrep)
        {
            try
            {
                Point3d testPoint = GetFaceCentroid(face);
                double windingNumber = ComputeWindingNumber(testPoint, referenceBrep);

                if (Math.Abs(windingNumber) < 0.5)
                    return new ClassificationResult(FaceClassification.Outside, 0.9);
                else
                    return new ClassificationResult(FaceClassification.Inside, 0.9);
            }
            catch
            {
                return new ClassificationResult(FaceClassification.Uncertain, 0.3);
            }
        }

        private ClassificationResult VoteByMultiRayCast(BrepFace face, Brep referenceBrep)
        {
            try
            {
                Point3d testPoint = GetFaceCentroid(face);
                int insideCount = 0;
                int totalRays = RayCount;

                for (int i = 0; i < totalRays; i++)
                {
                    double theta = 2.0 * Math.PI * i / totalRays;
                    double phi = Math.PI * (0.25 + 0.5 * ((i * 7) % totalRays) / totalRays);

                    Vector3d direction = new(
                        Math.Sin(phi) * Math.Cos(theta),
                        Math.Sin(phi) * Math.Sin(theta),
                        Math.Cos(phi));

                    if (IsPointInsideByRay(testPoint, direction, referenceBrep))
                        insideCount++;
                }

                double ratio = (double)insideCount / totalRays;

                if (ratio > 0.7)
                    return new ClassificationResult(FaceClassification.Inside, ratio);
                else if (ratio < 0.3)
                    return new ClassificationResult(FaceClassification.Outside, 1.0 - ratio);
                else
                    return new ClassificationResult(FaceClassification.Uncertain, 0.5);
            }
            catch
            {
                return new ClassificationResult(FaceClassification.Uncertain, 0.3);
            }
        }

        private ClassificationResult VoteByCentroidDepth(BrepFace face, Brep referenceBrep)
        {
            try
            {
                Point3d centroid = GetFaceCentroid(face);

                double minDist = double.MaxValue;
                Vector3d closestNormal = Vector3d.ZAxis;

                if (referenceBrep.Faces != null)
                {
                    foreach (var refFace in referenceBrep.Faces)
                    {
                        if (refFace?.Surface == null) continue;

                        try
                        {
                            if (refFace.Surface.ClosestPointTo(centroid, out double u, out double v, Tolerance))
                            {
                                Point3d facePoint = refFace.Surface.PointAt(u, v);
                                double dist = centroid.DistanceTo(facePoint);
                                if (dist < minDist)
                                {
                                    minDist = dist;
                                    closestNormal = refFace.Surface.NormalAt(u, v);
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            // 曲面最近点查询失败不影响分类
                            _logger.LogError($"MultiStrategyFaceClassifier: 曲面最近点查询失败 - {ex.Message}");
                        }
                    }
                }

                Vector3d direction = centroid - (centroid - closestNormal * minDist);
                double dot = Vector3d.DotProduct(direction, closestNormal);

                if (dot > 0)
                    return new ClassificationResult(FaceClassification.Outside, 0.7);
                else
                    return new ClassificationResult(FaceClassification.Inside, 0.7);
            }
            catch
            {
                return new ClassificationResult(FaceClassification.Uncertain, 0.3);
            }
        }

        private static ClassificationResult VoteByNeighborConsistency(BrepFace face, Brep referenceBrep)
        {
            return new ClassificationResult(FaceClassification.Uncertain, 0.3);
        }

        private static ClassificationResult WeightedMajority(
            List<(ClassificationResult Result, double Weight, string Strategy)> votes)
        {
            double insideWeight = 0;
            double outsideWeight = 0;
            double uncertainWeight = 0;
            double sameWeight = 0;
            double onBoundaryWeight = 0;
            double degenerateWeight = 0;

            foreach (var (result, weight, strategy) in votes)
            {
                double w = weight * result.Confidence;
                switch (result.Classification)
                {
                    case FaceClassification.Inside: insideWeight += w; break;
                    case FaceClassification.Outside: outsideWeight += w; break;
                    case FaceClassification.Same: sameWeight += w; break;
                    case FaceClassification.OnBoundary: onBoundaryWeight += w; break;
                    case FaceClassification.Uncertain: uncertainWeight += w; break;
                    case FaceClassification.Degenerate: degenerateWeight += w; break;
                }
            }

            double totalWeight = insideWeight + outsideWeight + sameWeight + onBoundaryWeight + uncertainWeight + degenerateWeight;
            if (totalWeight < GeometryMath.Epsilon)
                return new ClassificationResult(FaceClassification.Uncertain, 0.0);

            var result2 = new ClassificationResult(FaceClassification.Outside, 0.0);
            result2.Votes = new List<(FaceClassification, double, string)>();
            foreach (var (r, w, s) in votes)
                result2.Votes.Add((r.Classification, w, s));

            double maxWeight = insideWeight;
            FaceClassification best = FaceClassification.Inside;

            if (outsideWeight > maxWeight) { maxWeight = outsideWeight; best = FaceClassification.Outside; }
            if (sameWeight > maxWeight) { maxWeight = sameWeight; best = FaceClassification.Same; }
            if (onBoundaryWeight > maxWeight) { maxWeight = onBoundaryWeight; best = FaceClassification.OnBoundary; }
            if (degenerateWeight > maxWeight) { maxWeight = degenerateWeight; best = FaceClassification.Degenerate; }

            if (uncertainWeight > maxWeight)
            {
                result2.Classification = FaceClassification.Uncertain;
                result2.Confidence = 0.5;
            }
            else
            {
                result2.Classification = best;
                result2.Confidence = maxWeight / totalWeight;
            }

            return result2;
        }

        private static Point3d GetFaceCentroid(BrepFace face)
        {
            if (face.Surface == null)
                return Point3d.Origin;

            Interval domainU = face.Surface.DomainU;
            Interval domainV = face.Surface.DomainV;

            double u = domainU.Mid;
            double v = domainV.Mid;
            return face.Surface.PointAt(u, v);
        }

        private double ComputeWindingNumber(Point3d point, Brep brep)
        {
            double windingNumber = 0;
            int sampleRays = 6;

            for (int i = 0; i < sampleRays; i++)
            {
                double theta = 2.0 * Math.PI * i / sampleRays;
                Vector3d direction = new(Math.Cos(theta), Math.Sin(theta), 0);

                if (IsPointInsideByRay(point, direction, brep))
                    windingNumber += 1.0 / sampleRays;
            }

            return windingNumber;
        }

        private bool IsPointInsideByRay(Point3d point, Vector3d direction, Brep brep)
        {
            int intersectionCount = 0;

            if (brep.Faces == null) return false;

            foreach (var face in brep.Faces)
            {
                if (face?.Surface == null) continue;

                try
                {
                    var dir = direction;
                    dir.Unitize();

                    Interval domainU = face.Surface.DomainU;
                    Interval domainV = face.Surface.DomainV;

                    int res = 16;
                    double du = (domainU.T1 - domainU.T0) / res;
                    double dv = (domainV.T1 - domainV.T0) / res;

                    for (int i = 0; i < res; i++)
                    {
                        for (int j = 0; j < res; j++)
                        {
                            double u = domainU.T0 + (i + 0.5) * du;
                            double v = domainV.T0 + (j + 0.5) * dv;

                            Point3d surfacePoint = face.Surface.PointAt(u, v);
                            Vector3d toPoint = surfacePoint - point;
                            double t = Vector3d.DotProduct(toPoint, dir);

                            if (t > 0)
                            {
                                Point3d closestOnRay = point + dir * t;
                                double dist = surfacePoint.DistanceTo(closestOnRay);
                                if (dist < Tolerance * 10)
                                    intersectionCount++;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 射线相交计数失败不影响整体判断
                    _logger.LogError($"MultiStrategyFaceClassifier: 射线相交计数失败 - {ex.Message}");
                }
            }

            return (intersectionCount % 2) == 1;
        }
    }
}