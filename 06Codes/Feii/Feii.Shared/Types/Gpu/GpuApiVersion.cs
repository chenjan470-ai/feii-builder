namespace Feii.Shared.Types
{

    /// <summary>GPU API 版本</summary>
    public readonly struct GpuApiVersion : IEquatable<GpuApiVersion>, IComparable<GpuApiVersion>
    {
        public int Major { get; }
        public int Minor { get; }
        public int Patch { get; }

        public GpuApiVersion(int major, int minor, int patch = 0) { Major = major; Minor = minor; Patch = patch; }

        /// <summary>判断版本是否不低于指定版本</summary>
        public bool IsAtLeast(int major, int minor) => Major > major || (Major == major && Minor >= minor);

        public int CompareTo(GpuApiVersion other)
        {
            int cmp = Major.CompareTo(other.Major);
            if (cmp != 0) return cmp;
            cmp = Minor.CompareTo(other.Minor);
            if (cmp != 0) return cmp;
            return Patch.CompareTo(other.Patch);
        }

        public bool Equals(GpuApiVersion other) => Major == other.Major && Minor == other.Minor && Patch == other.Patch;
        public override bool Equals(object? obj) => obj is GpuApiVersion other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch);
        public override string ToString() => $"{Major}.{Minor}.{Patch}";

        public static bool operator ==(GpuApiVersion left, GpuApiVersion right) => left.Equals(right);
        public static bool operator !=(GpuApiVersion left, GpuApiVersion right) => !left.Equals(right);
        public static bool operator <(GpuApiVersion left, GpuApiVersion right) => left.CompareTo(right) < 0;
        public static bool operator >(GpuApiVersion left, GpuApiVersion right) => left.CompareTo(right) > 0;
        public static bool operator <=(GpuApiVersion left, GpuApiVersion right) => left.CompareTo(right) <= 0;
        public static bool operator >=(GpuApiVersion left, GpuApiVersion right) => left.CompareTo(right) >= 0;
    }

}
