using Feii.Core.Geometry.Breps;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IBooleanOperator
    {
        Result<Brep> Union(Brep first, Brep second);
        Result<Brep> Intersection(Brep first, Brep second);
        Result<Brep> Difference(Brep first, Brep second);
    }
}
