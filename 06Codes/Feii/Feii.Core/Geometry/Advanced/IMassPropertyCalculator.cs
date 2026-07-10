using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public interface IMassPropertyCalculator
    {
        Result<double> Volume(Brep brep);
        Result<double> Area(Brep brep);
        Result<Point3d> Centroid(Brep brep);
        Result<Vector3d> VolumeMoments(Brep brep);
        Result<double> MeshArea(Mesh mesh);
        Result<Point3d> MeshCentroid(Mesh mesh);
    }
}
