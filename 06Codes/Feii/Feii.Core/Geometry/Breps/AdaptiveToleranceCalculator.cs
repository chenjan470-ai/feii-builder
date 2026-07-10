namespace Feii.Core.Geometry.Breps
{
    public class AdaptiveToleranceCalculator
    {
        private const double DefaultTolerance = 1e-6;
        private const double MinTolerance = 1e-9;
        private const double MaxTolerance = 1e-2;
        private const double ToleranceScale = 1e-6;

        private readonly double _userTolerance;

        public AdaptiveToleranceCalculator(double userTolerance = DefaultTolerance)
        {
            _userTolerance = Math.Clamp(userTolerance, MinTolerance, MaxTolerance);
        }

        public double Calculate(Brep brep1, Brep brep2)
        {
            if (brep1 == null && brep2 == null)
                return _userTolerance;

            double maxExtent = 0.0;

            if (brep1 != null)
            {
                var bbox1 = brep1.GetBoundingBox(false);
                maxExtent = Math.Max(maxExtent, GetBoundingBoxExtent(bbox1));
            }

            if (brep2 != null)
            {
                var bbox2 = brep2.GetBoundingBox(false);
                maxExtent = Math.Max(maxExtent, GetBoundingBoxExtent(bbox2));
            }

            return CalculateFromExtent(maxExtent);
        }

        public double Calculate(Meshes.Mesh mesh1, Meshes.Mesh mesh2)
        {
            if (mesh1 == null && mesh2 == null)
                return _userTolerance;

            double maxExtent = 0.0;

            if (mesh1 != null)
            {
                var bbox1 = mesh1.GetBoundingBox(true);
                maxExtent = Math.Max(maxExtent, GetBoundingBoxExtent(bbox1));
            }

            if (mesh2 != null)
            {
                var bbox2 = mesh2.GetBoundingBox(true);
                maxExtent = Math.Max(maxExtent, GetBoundingBoxExtent(bbox2));
            }

            return CalculateFromExtent(maxExtent);
        }

        private double CalculateFromExtent(double maxExtent)
        {
            if (maxExtent < 1e-9)
                return _userTolerance;

            double adaptiveTolerance = maxExtent * ToleranceScale;
            adaptiveTolerance = Math.Max(adaptiveTolerance, _userTolerance);
            adaptiveTolerance = Math.Min(adaptiveTolerance, MaxTolerance);

            return adaptiveTolerance;
        }

        private static double GetBoundingBoxExtent(BoundingBox bbox)
        {
            if (!bbox.IsValid)
                return 0.0;

            double dx = bbox.Max.X - bbox.Min.X;
            double dy = bbox.Max.Y - bbox.Min.Y;
            double dz = bbox.Max.Z - bbox.Min.Z;

            return Math.Max(dx, Math.Max(dy, dz));
        }

        public void ApplyToBrep(Brep brep)
        {
            if (brep == null) return;

            double tolerance = Calculate(brep, brep);

            foreach (var vertex in brep.Vertices)
                vertex.Tolerance = tolerance;

            foreach (var edge in brep.Edges)
                edge.Tolerance = tolerance;
        }
    }
}
