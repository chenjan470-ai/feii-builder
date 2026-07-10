using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维点（单精度）
    /// 对标 Rhino.Geometry.Point3f
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4, Size = 12)]
    [DebuggerDisplay("({X}, {Y}, {Z})")]
    public struct Point3f : IEquatable<Point3f>, IComparable<Point3f>, IFormattable, IEpsilonComparable<Point3f>
    {
        internal float m_x;
        internal float m_y;
        internal float m_z;

        /// <summary>坐标原点</summary>
        public static Point3f Origin => new(0.0f, 0.0f, 0.0f);

        /// <summary>未设置的无效点</summary>
        public static Point3f Unset => new(float.NaN, float.NaN, float.NaN);

        /// <summary>X坐标</summary>
        public float X { get => m_x; set => m_x = value; }

        /// <summary>Y坐标</summary>
        public float Y { get => m_y; set => m_y = value; }

        /// <summary>Z坐标</summary>
        public float Z { get => m_z; set => m_z = value; }

        /// <summary>按索引访问坐标分量（0=X, 1=Y, 2=Z）</summary>
        public float this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, 2 => m_z, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { switch (index) { case 0: m_x = value; break; case 1: m_y = value; break; case 2: m_z = value; break; default: throw new ArgumentOutOfRangeException(nameof(index)); } }
        }

        /// <summary>判断点坐标是否有效（非NaN、非无穷）</summary>
        public bool IsValid => !float.IsNaN(m_x) && !float.IsInfinity(m_x) && !float.IsNaN(m_y) && !float.IsInfinity(m_y) && !float.IsNaN(m_z) && !float.IsInfinity(m_z);

        /// <summary>坐标绝对值的最小值</summary>
        public float MinimumCoordinate => MathF.Min(MathF.Abs(m_x), MathF.Min(MathF.Abs(m_y), MathF.Abs(m_z)));

        /// <summary>坐标绝对值的最大值</summary>
        public float MaximumCoordinate => MathF.Max(MathF.Abs(m_x), MathF.Max(MathF.Abs(m_y), MathF.Abs(m_z)));

        /// <summary>从x、y、z坐标构造三维单精度点</summary>
        public Point3f(float x, float y, float z) { m_x = x; m_y = y; m_z = z; }

        public static Point3f operator +(Point3f a, Point3f b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z);
        public static Point3f operator -(Point3f a, Point3f b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z);
        public static Point3f operator +(Point3f point, Vector3f vec) => new(point.m_x + vec.m_x, point.m_y + vec.m_y, point.m_z + vec.m_z);
        public static Point3f operator -(Point3f point, Vector3f vec) => new(point.m_x - vec.m_x, point.m_y - vec.m_y, point.m_z - vec.m_z);
        public static Point3f operator *(Point3f point, float t) => new(point.m_x * t, point.m_y * t, point.m_z * t);
        public static bool operator ==(Point3f a, Point3f b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z;
        public static bool operator !=(Point3f a, Point3f b) => !(a == b);

        public static bool operator <(Point3f left, Point3f right) => left.CompareTo(right) < 0;
        public static bool operator <=(Point3f left, Point3f right) => left.CompareTo(right) <= 0;
        public static bool operator >(Point3f left, Point3f right) => left.CompareTo(right) > 0;
        public static bool operator >=(Point3f left, Point3f right) => left.CompareTo(right) >= 0;

        /// <summary>从Point3f隐式转换为Point3d</summary>
        public static implicit operator Point3d(Point3f point) => new(point.m_x, point.m_y, point.m_z);

        /// <summary>
        /// 计算到目标点的欧几里得距离
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离值</returns>
        public float DistanceTo(Point3f other)
        {
            float dx = other.m_x - m_x, dy = other.m_y - m_y, dz = other.m_z - m_z;
            return MathF.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        /// <summary>
        /// 计算到目标点的距离平方
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离平方值</returns>
        public float DistanceToSquared(Point3f other)
        {
            float dx = other.m_x - m_x, dy = other.m_y - m_y, dz = other.m_z - m_z;
            return dx * dx + dy * dy + dz * dz;
        }

        /// <summary>
        /// 计算多点重心
        /// </summary>
        /// <param name="points">点集</param>
        /// <returns>重心点</returns>
        public static Point3f BaryCenter(ReadOnlySpan<Point3f> points)
        {
            if (points.Length == 0) return Unset;
            float sx = 0, sy = 0, sz = 0;
            for (int i = 0; i < points.Length; i++)
            {
                sx += points[i].m_x; sy += points[i].m_y; sz += points[i].m_z;
            }
            float inv = 1.0f / points.Length;
            return new Point3f(sx * inv, sy * inv, sz * inv);
        }

        /// <summary>
        /// 计算带权重心
        /// </summary>
        /// <param name="points">点集</param>
        /// <param name="weights">权重（与点集等长）</param>
        /// <returns>带权重心</returns>
        public static Point3f BaryCenter(ReadOnlySpan<Point3f> points, ReadOnlySpan<float> weights)
        {
            if (points.Length == 0 || points.Length != weights.Length) return Unset;
            float sx = 0, sy = 0, sz = 0, sw = 0;
            for (int i = 0; i < points.Length; i++)
            {
                float w = weights[i];
                sx += points[i].m_x * w; sy += points[i].m_y * w; sz += points[i].m_z * w;
                sw += w;
            }
            if (MathF.Abs(sw) < GeometryMath.SingleEpsilon) return Unset;
            float inv = 1.0f / sw;
            return new Point3f(sx * inv, sy * inv, sz * inv);
        }

        /// <summary>
        /// 判断两个点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Point3f other, double epsilon) =>
            MathF.Abs(m_x - other.m_x) <= epsilon && MathF.Abs(m_y - other.m_y) <= epsilon && MathF.Abs(m_z - other.m_z) <= epsilon;

        public bool Equals(Point3f other) => this == other;
        public override bool Equals(object? obj) => obj is Point3f p && this == p;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z);
        public int CompareTo(Point3f other) { int c = m_x.CompareTo(other.m_x); if (c != 0) return c; c = m_y.CompareTo(other.m_y); return c != 0 ? c : m_z.CompareTo(other.m_z); }
        public override string ToString() => $"{m_x},{m_y},{m_z}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)},{m_z.ToString(format, formatProvider)}";
    }
}
