namespace Feii.Core.Geometry.Meshes
{
    public readonly struct MeshPoint : IEquatable<MeshPoint>
    {
        public int FaceIndex { get; }
        public double T0 { get; }
        public double T1 { get; }
        public double T2 { get; }
        public Point3d Point { get; }
        public Vector3d Normal { get; }
        public double Distance { get; }

        public MeshPoint(int faceIndex, double t0, double t1, double t2,
            Point3d point, Vector3d normal, double distance)
        {
            FaceIndex = faceIndex; T0 = t0; T1 = t1; T2 = t2;
            Point = point; Normal = normal; Distance = distance;
        }

        public bool Equals(MeshPoint other) =>
            FaceIndex == other.FaceIndex && T0 == other.T0 &&
            T1 == other.T1 && T2 == other.T2 &&
            Point == other.Point && Distance == other.Distance;

        public override bool Equals(object? obj) => obj is MeshPoint other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(FaceIndex, T0, T1, Point);
        public static bool operator ==(MeshPoint left, MeshPoint right) => left.Equals(right);
        public static bool operator !=(MeshPoint left, MeshPoint right) => !left.Equals(right);
    }
}
