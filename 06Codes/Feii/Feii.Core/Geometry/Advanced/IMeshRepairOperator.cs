using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IMeshRepairOperator
    {
        Result<Mesh> Repair(Mesh mesh);
        Result<Mesh> FillHoles(Mesh mesh);
        Result<Mesh> UnifyNormals(Mesh mesh);
        Result<Mesh> RemoveDegenerateFaces(Mesh mesh);
        Result<Mesh> RemoveDuplicateVertices(Mesh mesh, double tolerance);
    }
}
