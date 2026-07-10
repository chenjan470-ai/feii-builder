using System;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    public class SurfaceCurvature
    {
        public double Gaussian { get; init; }
        public double Mean { get; init; }
        public double MaxPrincipal { get; init; }
        public double MinPrincipal { get; init; }
        public Vector3d MaxPrincipalDirection { get; init; }
        public Vector3d MinPrincipalDirection { get; init; }

        public static SurfaceCurvature Compute(Surface surface, double u, double v)
        {
            ArgumentNullException.ThrowIfNull(surface);

            var firstFundamental = ComputeFirstFundamentalForm(surface, u, v);
            var secondFundamental = ComputeSecondFundamentalForm(surface, u, v);

            double E = firstFundamental.E;
            double F = firstFundamental.F;
            double G = firstFundamental.G;
            double L = secondFundamental.L;
            double M = secondFundamental.M;
            double N = secondFundamental.N;

            double denominator = E * G - F * F;
            if (Math.Abs(denominator) < 1e-20)
            {
                return new SurfaceCurvature
                {
                    Gaussian = 0,
                    Mean = 0,
                    MaxPrincipal = 0,
                    MinPrincipal = 0,
                    MaxPrincipalDirection = Vector3d.XAxis,
                    MinPrincipalDirection = Vector3d.YAxis
                };
            }

            double gaussian = (L * N - M * M) / denominator;
            double mean = (E * N - 2.0 * F * M + G * L) / (2.0 * denominator);

            double discriminant = mean * mean - gaussian;
            double maxPrincipal, minPrincipal;

            if (discriminant >= 0)
            {
                double sqrtDisc = Math.Sqrt(discriminant);
                maxPrincipal = mean + sqrtDisc;
                minPrincipal = mean - sqrtDisc;
            }
            else
            {
                maxPrincipal = mean;
                minPrincipal = mean;
            }

            var principalDirections = ComputePrincipalDirections(
                surface, u, v, firstFundamental, secondFundamental);

            return new SurfaceCurvature
            {
                Gaussian = gaussian,
                Mean = mean,
                MaxPrincipal = maxPrincipal,
                MinPrincipal = minPrincipal,
                MaxPrincipalDirection = principalDirections.MaxDirection,
                MinPrincipalDirection = principalDirections.MinDirection
            };
        }

        private static (double E, double F, double G) ComputeFirstFundamentalForm(Surface surface, double u, double v)
        {
            double h = 1e-7;

            Point3d p = surface.PointAt(u, v);

            Point3d pu = surface.PointAt(u + h, v);
            Point3d puMinus = surface.PointAt(u - h, v);
            Vector3d du = (pu - puMinus) / (2.0 * h);

            Point3d pv = surface.PointAt(u, v + h);
            Point3d pvMinus = surface.PointAt(u, v - h);
            Vector3d dv = (pv - pvMinus) / (2.0 * h);

            double E = Vector3d.DotProduct(du, du);
            double F = Vector3d.DotProduct(du, dv);
            double G = Vector3d.DotProduct(dv, dv);

            return (E, F, G);
        }

        private static (double L, double M, double N) ComputeSecondFundamentalForm(Surface surface, double u, double v)
        {
            double h = 1e-5;

            Vector3d normal = surface.NormalAt(u, v);
            if (normal.Length < 1e-15)
                return (0, 0, 0);
            normal = normal.Normalized;

            Point3d p = surface.PointAt(u, v);

            Point3d puu = surface.PointAt(u + h, v);
            Point3d puuMinus = surface.PointAt(u - h, v);
            Vector3d d2u = ((puu - p) - (p - puuMinus)) / (h * h);

            Point3d pvv = surface.PointAt(u, v + h);
            Point3d pvvMinus = surface.PointAt(u, v - h);
            Vector3d d2v = ((pvv - p) - (p - pvvMinus)) / (h * h);

            Point3d puv = surface.PointAt(u + h, v + h);
            Point3d puvM = surface.PointAt(u - h, v - h);
            Point3d puMv = surface.PointAt(u + h, v - h);
            Point3d pumV = surface.PointAt(u - h, v + h);
            Vector3d duv = ((puv - puMv) - (pumV - puvM)) / (4.0 * h * h);

            double L = Vector3d.DotProduct(d2u, normal);
            double M = Vector3d.DotProduct(duv, normal);
            double N = Vector3d.DotProduct(d2v, normal);

            return (L, M, N);
        }

        private static (Vector3d MaxDirection, Vector3d MinDirection) ComputePrincipalDirections(
            Surface surface, double u, double v,
            (double E, double F, double G) firstForm,
            (double L, double M, double N) secondForm)
        {
            double h = 1e-7;

            Point3d pu = surface.PointAt(u + h, v);
            Point3d puMinus = surface.PointAt(u - h, v);
            Vector3d du = (pu - puMinus) / (2.0 * h);

            Point3d pv = surface.PointAt(u, v + h);
            Point3d pvMinus = surface.PointAt(u, v - h);
            Vector3d dv = (pv - pvMinus) / (2.0 * h);

            double E = firstForm.E, F = firstForm.F, G = firstForm.G;
            double L = secondForm.L, M = secondForm.M, N = secondForm.N;

            double denom = (E * G - F * F);
            if (Math.Abs(denom) < 1e-20)
                return (du.Length > 1e-15 ? du.Normalized : Vector3d.XAxis,
                        dv.Length > 1e-15 ? dv.Normalized : Vector3d.YAxis);

            double a = F * L - E * M;
            double b = G * L - E * N;
            double c = G * M - F * N;

            Vector3d maxDir, minDir;

            if (Math.Abs(a) > 1e-15)
            {
                double ratioMax = (-b + Math.Sqrt(Math.Max(0, b * b - 4 * a * c))) / (2 * a);
                double ratioMin = (-b - Math.Sqrt(Math.Max(0, b * b - 4 * a * c))) / (2 * a);

                maxDir = (du + dv * ratioMax);
                minDir = (du + dv * ratioMin);
            }
            else if (Math.Abs(b) > 1e-15)
            {
                double ratio = -c / b;
                maxDir = (du + dv * ratio);
                minDir = (du - dv * ratio);
            }
            else
            {
                maxDir = du;
                minDir = dv;
            }

            if (maxDir.Length > 1e-15) maxDir = maxDir.Normalized;
            if (minDir.Length > 1e-15) minDir = minDir.Normalized;

            return (maxDir, minDir);
        }
    }
}
