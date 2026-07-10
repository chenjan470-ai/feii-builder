using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IOffsetOperator
    {
        Result<Curve> OffsetCurve(Curve curve, Vector3d normal, double distance, double tolerance);
        Result<Surface> OffsetSurface(Surface surface, double distance, double tolerance);
    }
}
