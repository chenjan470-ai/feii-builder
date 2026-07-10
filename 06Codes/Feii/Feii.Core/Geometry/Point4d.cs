using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 四维点（双精度）
    /// 对标 Rhino.Geometry.Point4d
    /// 用于齐次坐标表示
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 32)]
    [DebuggerDisplay("({X}, {Y}, {Z}, {W})")]
    public struct Point4d : IEquatable<Point4d>, IComparable<Point4d>, IFormattable, IEpsilonComparable<Point4d>
    {
        internal double m_x;
        internal double m_y;
        internal double m_z;
        internal double m_w;

        /// <summary>坐标原点（W=1）</summary>
        public static Point4d Origin => new(0.0, 0.0, 0.0, 1.0);

        /// <summary>未设置的无效点</summary>
        public static Point4d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X坐标</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y坐标</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>Z坐标</summary>
        public double Z { get => m_z; set => m_z = value; }

        /// <summary>W分量（齐次权重）</summary>
        public double W { get => m_w; set => m_w = value; }

        /// <summary>按索引访问坐标分量（0=X, 1=Y, 2=Z, 3=W）</summary>
        public double this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, 2 => m_z, 3 => m_w, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { switch (index) { case 0: m_x = value; break; case 1: m_y = value; break; case 2: m_z = value; break; case 3: m_w = value; break; default: throw new ArgumentOutOfRangeException(nameof(index)); } }
        }

        /// <summary>判断点坐标是否有效（非NaN、非无穷、非UnsetValue）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y) && GeometryMath.IsValidDouble(m_z) && GeometryMath.IsValidDouble(m_w);

        /// <summary>坐标绝对值的最小值</summary>
        public double MinimumCoordinate => Math.Min(Math.Abs(m_x), Math.Min(Math.Abs(m_y), Math.Min(Math.Abs(m_z), Math.Abs(m_w))));

        /// <summary>坐标绝对值的最大值</summary>
        public double MaximumCoordinate => Math.Max(Math.Abs(m_x), Math.Max(Math.Abs(m_y), Math.Max(Math.Abs(m_z), Math.Abs(m_w))));

        /// <summary>从x、y、z、w坐标构造四维点</summary>
        public Point4d(double x, double y, double z, double w) { m_x = x; m_y = y; m_z = z; m_w = w; }

        /// <summary>从三维点和权重w构造四维齐次坐标点</summary>
        public Point4d(Point3d point, double w) { m_x = point.X; m_y = point.Y; m_z = point.Z; m_w = w; }

        public static Point4d operator +(Point4d a, Point4d b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z, a.m_w + b.m_w);
        public static Point4d operator -(Point4d a, Point4d b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z, a.m_w - b.m_w);
        public static Point4d operator *(Point4d point, double t) => new(point.m_x * t, point.m_y * t, point.m_z * t, point.m_w * t);
        public static Point4d operator *(double t, Point4d point) => new(point.m_x * t, point.m_y * t, point.m_z * t, point.m_w * t);
        public static Point4d operator /(Point4d point, double t) => new(point.m_x / t, point.m_y / t, point.m_z / t, point.m_w / t);
        public static bool operator ==(Point4d a, Point4d b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z && a.m_w == b.m_w;
        public static bool operator !=(Point4d a, Point4d b) => !(a == b);

        public static bool operator <(Point4d left, Point4d right) => left.CompareTo(right) < 0;
        public static bool operator <=(Point4d left, Point4d right) => left.CompareTo(right) <= 0;
        public static bool operator >(Point4d left, Point4d right) => left.CompareTo(right) > 0;
        public static bool operator >=(Point4d left, Point4d right) => left.CompareTo(right) >= 0;

        /// <summary>
        /// 判断两个点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Point4d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon &&
            Math.Abs(m_z - other.m_z) <= epsilon && Math.Abs(m_w - other.m_w) <= epsilon;

        public bool Equals(Point4d other) => this == other;
        public override bool Equals(object? obj) => obj is Point4d p && this == p;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z, m_w);
        public int CompareTo(Point4d other) { int c = m_x.CompareTo(other.m_x); if (c != 0) return c; c = m_y.CompareTo(other.m_y); if (c != 0) return c; c = m_z.CompareTo(other.m_z); return c != 0 ? c : m_w.CompareTo(other.m_w); }
        public override string ToString() => $"{m_x},{m_y},{m_z},{m_w}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)},{m_z.ToString(format, formatProvider)},{m_w.ToString(format, formatProvider)}";
    }
}
