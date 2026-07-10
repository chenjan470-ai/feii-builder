using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 面积质量属性
    /// 对标 Rhino.Geometry.AreaMassProperties
    /// </summary>
    public class AreaMassProperties
    {
        /// <summary>面积</summary>
        public double Area { get; private set; }

        /// <summary>面积误差</summary>
        public double AreaError { get; private set; }

        /// <summary>质心</summary>
        public Point3d Centroid { get; private set; }

        /// <summary>世界坐标系一阶矩</summary>
        public Vector3d WorldCoordinatesFirstMoments { get; private set; }

        /// <summary>世界坐标系二阶矩</summary>
        public Vector3d WorldCoordinatesSecondMoments { get; private set; }

        /// <summary>世界坐标系乘积矩</summary>
        public Vector3d WorldCoordinatesProductMoments { get; private set; }

        /// <summary>世界坐标系惯性矩</summary>
        public Vector3d WorldCoordinatesMomentsOfInertia { get; private set; }

        /// <summary>世界坐标系回转半径</summary>
        public Vector3d WorldCoordinatesRadiiOfGyration { get; private set; }

        /// <summary>质心坐标系二阶矩</summary>
        public Vector3d CentroidCoordinatesSecondMoments { get; private set; }

        /// <summary>质心坐标系乘积矩</summary>
        public Vector3d CentroidCoordinatesProductMoments { get; private set; }

        /// <summary>质心坐标系惯性矩</summary>
        public Vector3d CentroidCoordinatesMomentsOfInertia { get; private set; }

        /// <summary>质心坐标系回转半径</summary>
        public Vector3d CentroidCoordinatesRadiiOfGyration { get; private set; }

        private AreaMassProperties() { }

        /// <summary>
        /// 从几何对象计算面积质量属性
        /// </summary>
        public static AreaMassProperties Compute(GeometryBase geometry)
        {
            return geometry switch
            {
                Brep brep => Compute(brep),
                Meshes.Mesh mesh => Compute(mesh),
                Surfaces.Surface surface => Compute(surface),
                Curves.Curve curve => Compute(curve),
                _ => new AreaMassProperties()
            };
        }

        /// <summary>
        /// 从Brep计算面积质量属性
        /// </summary>
        public static AreaMassProperties Compute(Brep brep)
        {
            var result = new AreaMassProperties();
            if (brep == null) return result;
            return result;
        }

        /// <summary>
        /// 从Mesh计算面积质量属性
        /// </summary>
        public static AreaMassProperties Compute(Meshes.Mesh mesh)
        {
            var result = new AreaMassProperties();
            if (mesh == null) return result;

            double totalArea = 0;
            Vector3d weightedCentroid = Vector3d.Zero;
            double Ixx = 0, Iyy = 0, Izz = 0;
            double Ixy = 0, Iyz = 0, Izx = 0;

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                double faceArea = CalculateMeshFaceArea(mesh, face);
                Point3d center = CalculateMeshFaceCenter(mesh, face);
                totalArea += faceArea;
                weightedCentroid += new Vector3d(center) * faceArea;
                Ixx += faceArea * (center.X * center.X);
                Iyy += faceArea * (center.Y * center.Y);
                Izz += faceArea * (center.Z * center.Z);
                Ixy += faceArea * (center.X * center.Y);
                Iyz += faceArea * (center.Y * center.Z);
                Izx += faceArea * (center.Z * center.X);
            }

            result.Area = totalArea;
            result.AreaError = totalArea * 1e-6;

            if (totalArea > 1e-20)
            {
                result.Centroid = new Point3d(weightedCentroid / totalArea);
                result.WorldCoordinatesFirstMoments = weightedCentroid;
                result.WorldCoordinatesSecondMoments = new Vector3d(Ixx, Iyy, Izz);
                result.WorldCoordinatesProductMoments = new Vector3d(Ixy, Iyz, Izx);
                result.WorldCoordinatesMomentsOfInertia = new Vector3d(Iyy + Izz, Izz + Ixx, Ixx + Iyy);
                result.WorldCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(result.WorldCoordinatesMomentsOfInertia, totalArea);
                result.CentroidCoordinatesSecondMoments = new Vector3d(
                    Ixx - totalArea * result.Centroid.X * result.Centroid.X,
                    Iyy - totalArea * result.Centroid.Y * result.Centroid.Y,
                    Izz - totalArea * result.Centroid.Z * result.Centroid.Z);
                result.CentroidCoordinatesProductMoments = new Vector3d(
                    Ixy - totalArea * result.Centroid.X * result.Centroid.Y,
                    Iyz - totalArea * result.Centroid.Y * result.Centroid.Z,
                    Izx - totalArea * result.Centroid.Z * result.Centroid.X);
                result.CentroidCoordinatesMomentsOfInertia = ComputeCentroidMomentsOfInertia(
                    result.WorldCoordinatesMomentsOfInertia, totalArea, result.Centroid);
                result.CentroidCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(
                    result.CentroidCoordinatesMomentsOfInertia, totalArea);
            }
            return result;
        }

        /// <summary>
        /// 从Surface计算面积质量属性
        /// </summary>
        public static AreaMassProperties Compute(Surfaces.Surface surface)
        {
            var result = new AreaMassProperties();
            if (surface == null) return result;
            return result;
        }

        private static double CalculateMeshFaceArea(Meshes.Mesh mesh, Meshes.MeshFace face)
        {
            if (face[0] >= mesh.Vertices.Count || face[1] >= mesh.Vertices.Count || face[2] >= mesh.Vertices.Count)
                return 0;
            var v0 = mesh.Vertices[face[0]];
            var v1 = mesh.Vertices[face[1]];
            var v2 = mesh.Vertices[face[2]];
            double area = 0.5 * Vector3d.CrossProduct(v1 - v0, v2 - v0).Length;
            if (!face.IsTriangle && face.VertexCount > 3 && face[3] >= 0 && face[3] < mesh.Vertices.Count)
            {
                var v3 = mesh.Vertices[face[3]];
                area += 0.5 * Vector3d.CrossProduct(v2 - v0, v3 - v0).Length;
            }
            return area;
        }

        private static Point3d CalculateMeshFaceCenter(Meshes.Mesh mesh, Meshes.MeshFace face)
        {
            var v0 = mesh.Vertices[face[0]];
            var v1 = mesh.Vertices[face[1]];
            var v2 = mesh.Vertices[face[2]];
            if (face.IsTriangle)
                return new Point3d((v0.X + v1.X + v2.X) / 3.0, (v0.Y + v1.Y + v2.Y) / 3.0, (v0.Z + v1.Z + v2.Z) / 3.0);
            var v3 = mesh.Vertices[face[3]];
            return new Point3d((v0.X + v1.X + v2.X + v3.X) / 4.0, (v0.Y + v1.Y + v2.Y + v3.Y) / 4.0, (v0.Z + v1.Z + v2.Z + v3.Z) / 4.0);
        }

        private static Vector3d ComputeCentroidMomentsOfInertia(Vector3d worldMoments, double mass, Point3d centroid)
        {
            return new Vector3d(
                worldMoments.X - mass * (centroid.Y * centroid.Y + centroid.Z * centroid.Z),
                worldMoments.Y - mass * (centroid.Z * centroid.Z + centroid.X * centroid.X),
                worldMoments.Z - mass * (centroid.X * centroid.X + centroid.Y * centroid.Y));
        }

        private static Vector3d ComputeRadiiOfGyration(Vector3d momentsOfInertia, double mass)
        {
            if (mass <= 0) return Vector3d.Zero;
            return new Vector3d(
                Math.Sqrt(Math.Max(0, momentsOfInertia.X / mass)),
                Math.Sqrt(Math.Max(0, momentsOfInertia.Y / mass)),
                Math.Sqrt(Math.Max(0, momentsOfInertia.Z / mass)));
        }
    }
}
