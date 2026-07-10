using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface ISurfaceAnalyzer
    {
        Result<SurfaceCurvature> ComputeCurvature(Surface surface, double u, double v);
    }
}
