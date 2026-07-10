using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Breps
{
    public class SamplePoint
    {
        public double U;
        public double V;
        public Point3d Point;
        public double GaussianCurvature;
        public double MeanCurvature;
        public int DensityLevel;
    }

    public class AdaptiveMesher
    {
        public int MinResolution = 8;
        public int MaxResolution = 64;
        public double CurvatureThreshold = 0.1;
        public double IntersectionZoneRatio = 0.05;
        public int IntersectionZoneResolution = 64;

        public Mesh CreateAdaptiveMesh(Surfaces.Surface surface, out List<SamplePoint> adaptivePoints)
        {
            adaptivePoints = new List<SamplePoint>();

            var curvatureField = ComputeCurvatureField(surface);
            var densityMap = ComputeDensityMap(curvatureField, surface);
            return AdaptiveSample(surface, densityMap, adaptivePoints);
        }

        public Mesh CreateAdaptiveMesh(Surfaces.Surface surface,
            List<(double u, double v)>? intersectionCurves,
            out List<SamplePoint> adaptivePoints)
        {
            adaptivePoints = new List<SamplePoint>();

            var curvatureField = ComputeCurvatureField(surface);
            var densityMap = ComputeDensityMap(curvatureField, surface);

            if (intersectionCurves != null && intersectionCurves.Count > 0)
                MarkIntersectionZones(densityMap, intersectionCurves, surface);

            return AdaptiveSample(surface, densityMap, adaptivePoints);
        }

        private static double[,] ComputeCurvatureField(Surfaces.Surface surface)
        {
            int sampleRes = 16;
            double[,] field = new double[sampleRes, sampleRes];

            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;

            for (int i = 0; i < sampleRes; i++)
            {
                for (int j = 0; j < sampleRes; j++)
                {
                    double u = domainU.ParameterAt((i + 0.5) / sampleRes);
                    double v = domainV.ParameterAt((j + 0.5) / sampleRes);

                    double curvature = EstimateCurvature(surface, u, v);
                    field[i, j] = curvature;
                }
            }

            return field;
        }

        private static double EstimateCurvature(Surfaces.Surface surface, double u, double v)
        {
            double eps = 1e-4;
            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;

            double du = Math.Min(eps, (domainU.T1 - domainU.T0) * 0.01);
            double dv = Math.Min(eps, (domainV.T1 - domainV.T0) * 0.01);

            Point3d p00 = surface.PointAt(u, v);
            Point3d p10 = surface.PointAt(u + du, v);
            Point3d p01 = surface.PointAt(u, v + dv);
            Point3d p11 = surface.PointAt(u + du, v + dv);

            Vector3d duVec = (p10 - p00) / du;
            Vector3d dvVec = (p01 - p00) / dv;

            Vector3d normal = Vector3d.CrossProduct(duVec, dvVec);
            double normalLen = normal.Length;
            if (normalLen < GeometryMath.Epsilon)
                return 0;

            normal = normal / normalLen;

            Vector3d duuVec = (Vector3d)(p10 - 2 * p00 + surface.PointAt(u - du, v)) / (du * du);
            Vector3d dvvVec = (Vector3d)(p01 - 2 * p00 + surface.PointAt(u, v - dv)) / (dv * dv);
            Vector3d duvVec = ((p11 - p10) - (p01 - p00)) / (du * dv);

            double L = Vector3d.DotProduct(duuVec, normal);
            double M = Vector3d.DotProduct(duvVec, normal);
            double N = Vector3d.DotProduct(dvvVec, normal);

            double E = Vector3d.DotProduct(duVec, duVec);
            double F = Vector3d.DotProduct(duVec, dvVec);
            double G = Vector3d.DotProduct(dvVec, dvVec);

            double denom = E * G - F * F;
            if (Math.Abs(denom) < GeometryMath.Epsilon)
                return 0;

            double gaussianCurvature = (L * N - M * M) / denom;
            double meanCurvature = (E * N - 2 * F * M + G * L) / (2 * denom);

            return Math.Sqrt(Math.Abs(gaussianCurvature) + meanCurvature * meanCurvature);
        }

        private int[,] ComputeDensityMap(double[,] curvatureField, Surfaces.Surface surface)
        {
            int rows = curvatureField.GetLength(0);
            int cols = curvatureField.GetLength(1);
            int[,] densityMap = new int[rows, cols];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    double curvature = curvatureField[i, j];

                    if (curvature < CurvatureThreshold * 0.1)
                        densityMap[i, j] = MinResolution;
                    else if (curvature < CurvatureThreshold)
                        densityMap[i, j] = 16;
                    else if (curvature < CurvatureThreshold * 10)
                        densityMap[i, j] = 32;
                    else
                        densityMap[i, j] = MaxResolution;
                }
            }

            return densityMap;
        }

        private void MarkIntersectionZones(int[,] densityMap,
            List<(double u, double v)> intersectionCurves,
            Surfaces.Surface surface)
        {
            int rows = densityMap.GetLength(0);
            int cols = densityMap.GetLength(1);
            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;
            double zoneU = (domainU.T1 - domainU.T0) * IntersectionZoneRatio;
            double zoneV = (domainV.T1 - domainV.T0) * IntersectionZoneRatio;

            foreach (var (cu, cv) in intersectionCurves)
            {
                for (int i = 0; i < rows; i++)
                {
                    for (int j = 0; j < cols; j++)
                    {
                        double cellU = domainU.ParameterAt((i + 0.5) / rows);
                        double cellV = domainV.ParameterAt((j + 0.5) / cols);

                        double distU = Math.Abs(cellU - cu);
                        double distV = Math.Abs(cellV - cv);

                        if (distU < zoneU && distV < zoneV)
                            densityMap[i, j] = Math.Max(densityMap[i, j], IntersectionZoneResolution);
                    }
                }
            }
        }

        private Mesh AdaptiveSample(Surfaces.Surface surface, int[,] densityMap,
            List<SamplePoint> adaptivePoints)
        {
            Interval domainU = surface.DomainU;
            Interval domainV = surface.DomainV;

            int avgRes = 0;
            int count = 0;
            int rows = densityMap.GetLength(0);
            int cols = densityMap.GetLength(1);
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    avgRes += densityMap[i, j];
                    count++;
                }
            avgRes = count > 0 ? avgRes / count : 16;

            int uRes = Math.Clamp(avgRes, MinResolution, MaxResolution);
            int vRes = Math.Clamp(avgRes, MinResolution, MaxResolution);

            Mesh mesh = new();

            for (int j = 0; j <= vRes; j++)
            {
                for (int i = 0; i <= uRes; i++)
                {
                    double u = domainU.ParameterAt((double)i / uRes);
                    double v = domainV.ParameterAt((double)j / vRes);
                    Point3d pt = surface.PointAt(u, v);
                    mesh.Vertices.AddVertex(pt);

                    var sp = new SamplePoint
                    {
                        U = u, V = v, Point = pt,
                        GaussianCurvature = 0, MeanCurvature = 0,
                        DensityLevel = avgRes
                    };
                    adaptivePoints.Add(sp);
                }
            }

            for (int j = 0; j < vRes; j++)
            {
                for (int i = 0; i < uRes; i++)
                {
                    int idx00 = j * (uRes + 1) + i;
                    int idx10 = j * (uRes + 1) + i + 1;
                    int idx01 = (j + 1) * (uRes + 1) + i;
                    int idx11 = (j + 1) * (uRes + 1) + i + 1;

                    mesh.Faces.AddQuadFace(idx00, idx10, idx11, idx01);
                }
            }

            return mesh;
        }
    }
}
