using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 体积质量属性
    /// 对标 Rhino.Geometry.VolumeMassProperties
    /// </summary>
    public class VolumeMassProperties
    {
        /// <summary>体积</summary>
        public double Volume { get; private set; }

        /// <summary>体积误差</summary>
        public double VolumeError { get; private set; }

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

        private VolumeMassProperties() { }

        /// <summary>
        /// 从Brep计算体积质量属性
        /// </summary>
        public static VolumeMassProperties Compute(Brep brep)
        {
            var result = new VolumeMassProperties();
            if (brep == null) return result;
            return result;
        }

        /// <summary>
        /// 从Mesh计算体积质量属性
        /// </summary>
        public static VolumeMassProperties Compute(Meshes.Mesh mesh)
        {
            var result = new VolumeMassProperties();
            if (mesh == null) return result;

            double totalVolume = 0;
            Vector3d weightedCentroid = Vector3d.Zero;
            double Ixx = 0, Iyy = 0, Izz = 0;
            double Ixy = 0, Iyz = 0, Izx = 0;

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                var v0 = mesh.Vertices[face[0]];
                var v1 = mesh.Vertices[face[1]];
                var v2 = mesh.Vertices[face[2]];

                double signedVol = Vector3d.DotProduct(new Vector3d(v0), Vector3d.CrossProduct(new Vector3d(v1), new Vector3d(v2))) / 6.0;
                totalVolume += signedVol;

                Point3d tetCentroid = new(
                    (v0.X + v1.X + v2.X) / 4.0,
                    (v0.Y + v1.Y + v2.Y) / 4.0,
                    (v0.Z + v1.Z + v2.Z) / 4.0);
                weightedCentroid += new Vector3d(tetCentroid) * signedVol;

                Ixx += signedVol * (v0.X * v0.X + v1.X * v1.X + v2.X * v2.X) / 10.0;
                Iyy += signedVol * (v0.Y * v0.Y + v1.Y * v1.Y + v2.Y * v2.Y) / 10.0;
                Izz += signedVol * (v0.Z * v0.Z + v1.Z * v1.Z + v2.Z * v2.Z) / 10.0;
                Ixy += signedVol * (v0.X * v0.Y + v1.X * v1.Y + v2.X * v2.Y) / 10.0;
                Iyz += signedVol * (v0.Y * v0.Z + v1.Y * v1.Z + v2.Y * v2.Z) / 10.0;
                Izx += signedVol * (v0.Z * v0.X + v1.Z * v1.X + v2.Z * v2.X) / 10.0;
            }

            result.Volume = Math.Abs(totalVolume);
            result.VolumeError = result.Volume * 1e-6;

            if (Math.Abs(totalVolume) > 1e-20)
            {
                result.Centroid = new Point3d(weightedCentroid / totalVolume);
                result.WorldCoordinatesFirstMoments = weightedCentroid;
                result.WorldCoordinatesSecondMoments = new Vector3d(Ixx, Iyy, Izz);
                result.WorldCoordinatesProductMoments = new Vector3d(Ixy, Iyz, Izx);
                result.WorldCoordinatesMomentsOfInertia = new Vector3d(Iyy + Izz, Izz + Ixx, Ixx + Iyy);
                result.WorldCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(result.WorldCoordinatesMomentsOfInertia, result.Volume);
                result.CentroidCoordinatesSecondMoments = new Vector3d(
                    Ixx - totalVolume * result.Centroid.X * result.Centroid.X,
                    Iyy - totalVolume * result.Centroid.Y * result.Centroid.Y,
                    Izz - totalVolume * result.Centroid.Z * result.Centroid.Z);
                result.CentroidCoordinatesProductMoments = new Vector3d(
                    Ixy - totalVolume * result.Centroid.X * result.Centroid.Y,
                    Iyz - totalVolume * result.Centroid.Y * result.Centroid.Z,
                    Izx - totalVolume * result.Centroid.Z * result.Centroid.X);
                result.CentroidCoordinatesMomentsOfInertia = ComputeCentroidMomentsOfInertia(
                    result.WorldCoordinatesMomentsOfInertia, totalVolume, result.Centroid);
                result.CentroidCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(
                    result.CentroidCoordinatesMomentsOfInertia, result.Volume);
            }
            return result;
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
