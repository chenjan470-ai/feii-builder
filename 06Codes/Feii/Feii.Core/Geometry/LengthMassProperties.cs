namespace Feii.Core.Geometry
{
    /// <summary>
    /// 长度质量属性
    /// 对标 Rhino.Geometry.LengthMassProperties
    /// </summary>
    public class LengthMassProperties
    {
        /// <summary>长度</summary>
        public double Length { get; private set; }

        /// <summary>长度误差</summary>
        public double LengthError { get; private set; }

        /// <summary>质心</summary>
        public Point3d Centroid { get; private set; }

        /// <summary>世界坐标系一阶矩</summary>
        public Vector3d WorldCoordinatesFirstMoments { get; private set; }

        /// <summary>世界坐标系二阶矩</summary>
        public Vector3d WorldCoordinatesSecondMoments { get; private set; }

        /// <summary>世界坐标系惯性矩</summary>
        public Vector3d WorldCoordinatesMomentsOfInertia { get; private set; }

        /// <summary>世界坐标系回转半径</summary>
        public Vector3d WorldCoordinatesRadiiOfGyration { get; private set; }

        /// <summary>质心坐标系二阶矩</summary>
        public Vector3d CentroidCoordinatesSecondMoments { get; private set; }

        /// <summary>质心坐标系惯性矩</summary>
        public Vector3d CentroidCoordinatesMomentsOfInertia { get; private set; }

        /// <summary>质心坐标系回转半径</summary>
        public Vector3d CentroidCoordinatesRadiiOfGyration { get; private set; }

        private LengthMassProperties() { }

        /// <summary>
        /// 从曲线计算长度质量属性
        /// </summary>
        public static LengthMassProperties Compute(Curves.Curve curve)
        {
            var result = new LengthMassProperties();
            if (curve == null) return result;

            int segments = 1000;
            double dt = (curve.Domain.T1 - curve.Domain.T0) / segments;
            double totalLength = 0;
            Vector3d weightedCentroid = Vector3d.Zero;

            for (int i = 0; i < segments; i++)
            {
                double t0 = curve.Domain.T0 + i * dt;
                double t1 = curve.Domain.T0 + (i + 1) * dt;
                Point3d p0 = curve.PointAt(t0);
                Point3d p1 = curve.PointAt(t1);
                double segLen = p0.DistanceTo(p1);
                totalLength += segLen;
                Point3d mid = new Point3d((p0.X + p1.X) / 2.0, (p0.Y + p1.Y) / 2.0, (p0.Z + p1.Z) / 2.0);
                weightedCentroid += new Vector3d(mid) * segLen;
            }

            result.Length = totalLength;
            result.LengthError = totalLength * 1e-6;

            if (totalLength > 1e-20)
            {
                result.Centroid = new Point3d(weightedCentroid / totalLength);
                result.WorldCoordinatesFirstMoments = weightedCentroid;

                double Ixx = 0, Iyy = 0, Izz = 0;
                for (int i = 0; i < segments; i++)
                {
                    double t0 = curve.Domain.T0 + i * dt;
                    double t1 = curve.Domain.T0 + (i + 1) * dt;
                    Point3d p0 = curve.PointAt(t0);
                    Point3d p1 = curve.PointAt(t1);
                    double segLen = p0.DistanceTo(p1);
                    Point3d mid = new Point3d((p0.X + p1.X) / 2.0, (p0.Y + p1.Y) / 2.0, (p0.Z + p1.Z) / 2.0);
                    Ixx += segLen * mid.X * mid.X;
                    Iyy += segLen * mid.Y * mid.Y;
                    Izz += segLen * mid.Z * mid.Z;
                }
                result.WorldCoordinatesSecondMoments = new Vector3d(Ixx, Iyy, Izz);
                result.WorldCoordinatesMomentsOfInertia = new Vector3d(Iyy + Izz, Izz + Ixx, Ixx + Iyy);
                result.WorldCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(result.WorldCoordinatesMomentsOfInertia, totalLength);
                result.CentroidCoordinatesSecondMoments = new Vector3d(
                    Ixx - totalLength * result.Centroid.X * result.Centroid.X,
                    Iyy - totalLength * result.Centroid.Y * result.Centroid.Y,
                    Izz - totalLength * result.Centroid.Z * result.Centroid.Z);
                result.CentroidCoordinatesMomentsOfInertia = ComputeCentroidMomentsOfInertia(
                    result.WorldCoordinatesMomentsOfInertia, totalLength, result.Centroid);
                result.CentroidCoordinatesRadiiOfGyration = ComputeRadiiOfGyration(
                    result.CentroidCoordinatesMomentsOfInertia, totalLength);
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
