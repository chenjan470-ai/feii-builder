using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维点（单精度）
    /// 对标 Rhino.Geometry.Point2f
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4, Size = 8)]
    [DebuggerDisplay("({X}, {Y})")]
    public struct Point2f : IEquatable<Point2f>, IComparable<Point2f>, IFormattable, IEpsilonComparable<Point2f>
    {
        internal float m_x;
        internal float m_y;

        /// <summary>坐标原点</summary>
        public static Point2f Origin => new(0.0f, 0.0f);

        /// <summary>未设置的无效点</summary>
        public static Point2f Unset => new(float.NaN, float.NaN);

        /// <summary>X坐标</summary>
        public float X { get => m_x; set => m_x = value; }

        /// <summary>Y坐标</summary>
        public float Y { get => m_y; set => m_y = value; }

        /// <summary>按索引访问坐标分量（0=X, 1=Y）</summary>
        public float this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { if (index == 0) m_x = value; else if (index == 1) m_y = value; else throw new ArgumentOutOfRangeException(nameof(index)); }
        }

        /// <summary>判断点坐标是否有效（非NaN、非无穷）</summary>
        public bool IsValid => !float.IsNaN(m_x) && !float.IsInfinity(m_x) && !float.IsNaN(m_y) && !float.IsInfinity(m_y);

        /// <summary>坐标绝对值的最小值</summary>
        public float MinimumCoordinate => MathF.Min(MathF.Abs(m_x), MathF.Abs(m_y));

        /// <summary>坐标绝对值的最大值</summary>
        public float MaximumCoordinate => MathF.Max(MathF.Abs(m_x), MathF.Abs(m_y));

        /// <summary>从x、y坐标构造二维单精度点</summary>
        public Point2f(float x, float y) { m_x = x; m_y = y; }

        public static Point2f operator +(Point2f a, Point2f b) => new(a.m_x + b.m_x, a.m_y + b.m_y);
        public static Point2f operator -(Point2f a, Point2f b) => new(a.m_x - b.m_x, a.m_y - b.m_y);
        public static Point2f operator +(Point2f point, Vector2f vec) => new(point.m_x + vec.m_x, point.m_y + vec.m_y);
        public static Point2f operator -(Point2f point, Vector2f vec) => new(point.m_x - vec.m_x, point.m_y - vec.m_y);
        public static Point2f operator *(Point2f point, float t) => new(point.m_x * t, point.m_y * t);
        public static Point2f operator /(Point2f point, float t) => new(point.m_x / t, point.m_y / t);
        public static bool operator ==(Point2f a, Point2f b) => a.m_x == b.m_x && a.m_y == b.m_y;
        public static bool operator !=(Point2f a, Point2f b) => !(a == b);

        public static bool operator <(Point2f left, Point2f right) => left.CompareTo(right) < 0;
        public static bool operator <=(Point2f left, Point2f right) => left.CompareTo(right) <= 0;
        public static bool operator >(Point2f left, Point2f right) => left.CompareTo(right) > 0;
        public static bool operator >=(Point2f left, Point2f right) => left.CompareTo(right) >= 0;

        /// <summary>从Point2f隐式转换为Point2d</summary>
        public static implicit operator Point2d(Point2f point) => new(point.m_x, point.m_y);

        /// <summary>
        /// 计算到目标点的欧几里得距离
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离值</returns>
        public float DistanceTo(Point2f other)
        {
            float dx = other.m_x - m_x, dy = other.m_y - m_y;
            return MathF.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// 计算到目标点的距离平方
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离平方值</returns>
        public float DistanceToSquared(Point2f other)
        {
            float dx = other.m_x - m_x, dy = other.m_y - m_y;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// 判断两个点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Point2f other, double epsilon) =>
            MathF.Abs(m_x - other.m_x) <= epsilon && MathF.Abs(m_y - other.m_y) <= epsilon;

        public bool Equals(Point2f other) => this == other;
        public override bool Equals(object? obj) => obj is Point2f p && this == p;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y);
        public int CompareTo(Point2f other) { int c = m_x.CompareTo(other.m_x); return c != 0 ? c : m_y.CompareTo(other.m_y); }
        public override string ToString() => $"{m_x},{m_y}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)}";
    }
}
