namespace Feii.Shared.Versioning
{
    /// <summary>
    /// 语义化版本结构体，支持 SemVer 格式解析
    /// </summary>
    public readonly struct VersionInfo : IEquatable<VersionInfo>, IComparable<VersionInfo>
    {
        /// <summary>主版本号</summary>
        public int Major { get; }

        /// <summary>次版本号</summary>
        public int Minor { get; }

        /// <summary>补丁版本号</summary>
        public int Patch { get; }

        /// <summary>预发布标识</summary>
        public string PreRelease { get; }

        /// <summary>构建元数据</summary>
        public string BuildMetadata { get; }

        public VersionInfo(int major, int minor, int patch, string? preRelease = null, string? buildMetadata = null)
        {
            Major = major;
            Minor = minor;
            Patch = patch;
            PreRelease = preRelease ?? string.Empty;
            BuildMetadata = buildMetadata ?? string.Empty;
        }

        /// <summary>是否为预发布版本</summary>
        public bool IsPreRelease => !string.IsNullOrEmpty(PreRelease);

        /// <summary>解析语义化版本号字符串</summary>
        public static VersionInfo Parse(string versionString)
        {
            ArgumentNullException.ThrowIfNull(versionString);

            if (string.IsNullOrWhiteSpace(versionString))
                throw new ArgumentException("版本号字符串不能为空", nameof(versionString));

            if (TryParse(versionString, out var result))
                return result;

            throw new FormatException($"无法解析版本号: {versionString}");
        }

        /// <summary>尝试解析语义化版本号字符串</summary>
        public static bool TryParse(string versionString, out VersionInfo version)
        {
            version = default;

            if (string.IsNullOrWhiteSpace(versionString))
                return false;

            var remaining = versionString;

            var buildMetadata = string.Empty;
            var metadataIndex = remaining.IndexOf('+');
            if (metadataIndex >= 0)
            {
                buildMetadata = remaining[(metadataIndex + 1)..];
                remaining = remaining[..metadataIndex];
            }

            var preRelease = string.Empty;
            var preReleaseIndex = remaining.IndexOf('-');
            if (preReleaseIndex >= 0)
            {
                preRelease = remaining[(preReleaseIndex + 1)..];
                remaining = remaining[..preReleaseIndex];
            }

            var parts = remaining.Split('.');
            if (parts.Length != 3) return false;
            if (!int.TryParse(parts[0], out int major)) return false;
            if (!int.TryParse(parts[1], out int minor)) return false;
            if (!int.TryParse(parts[2], out int patch)) return false;

            version = new VersionInfo(major, minor, patch, preRelease, buildMetadata);
            return true;
        }

        public override string ToString()
        {
            var result = $"{Major}.{Minor}.{Patch}";
            if (!string.IsNullOrEmpty(PreRelease))
                result += $"-{PreRelease}";
            if (!string.IsNullOrEmpty(BuildMetadata))
                result += $"+{BuildMetadata}";
            return result;
        }

        public bool Equals(VersionInfo other)
        {
            return Major == other.Major
                && Minor == other.Minor
                && Patch == other.Patch
                && PreRelease == other.PreRelease
                && BuildMetadata == other.BuildMetadata;
        }

        public override bool Equals(object? obj) => obj is VersionInfo other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(Major, Minor, Patch, PreRelease, BuildMetadata);

        public int CompareTo(VersionInfo other)
        {
            var cmp = Major.CompareTo(other.Major);
            if (cmp != 0) return cmp;

            cmp = Minor.CompareTo(other.Minor);
            if (cmp != 0) return cmp;

            cmp = Patch.CompareTo(other.Patch);
            if (cmp != 0) return cmp;

            if (string.IsNullOrEmpty(PreRelease) && !string.IsNullOrEmpty(other.PreRelease)) return 1;
            if (!string.IsNullOrEmpty(PreRelease) && string.IsNullOrEmpty(other.PreRelease)) return -1;

            return string.Compare(PreRelease, other.PreRelease, StringComparison.Ordinal);
        }

        public static bool operator ==(VersionInfo left, VersionInfo right) => left.Equals(right);
        public static bool operator !=(VersionInfo left, VersionInfo right) => !left.Equals(right);
        public static bool operator <(VersionInfo left, VersionInfo right) => left.CompareTo(right) < 0;
        public static bool operator <=(VersionInfo left, VersionInfo right) => left.CompareTo(right) <= 0;
        public static bool operator >(VersionInfo left, VersionInfo right) => left.CompareTo(right) > 0;
        public static bool operator >=(VersionInfo left, VersionInfo right) => left.CompareTo(right) >= 0;
    }
}
