using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IGpuGeometryKernel
    {
        Result<Mesh> ComputeBooleanUnion(Mesh meshA, Mesh meshB);
        Result<Mesh> ComputeBooleanDifference(Mesh meshA, Mesh meshB);
        Result<Mesh> ComputeBooleanIntersection(Mesh meshA, Mesh meshB);
    }
}
