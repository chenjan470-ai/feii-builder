using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface ICurveAnalyzer
    {
        Result<double> ComputeLength(Curve curve);
        Result<double> ComputeCurvatureAt(Curve curve, double t);
    }
}
