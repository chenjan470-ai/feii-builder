using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维点（双精度）
    /// 对标 Rhino.Geometry.Point2d
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 16)]
    [DebuggerDisplay("({X}, {Y})")]
    public struct Point2d : IEquatable<Point2d>, IComparable<Point2d>, IFormattable, IEpsilonComparable<Point2d>
    {
        internal double m_x;
        internal double m_y;

        /// <summary>坐标原点</summary>
        public static Point2d Origin => new(0.0, 0.0);

        /// <summary>未设置的无效点</summary>
        public static Point2d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X坐标</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y坐标</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>按索引访问坐标分量（0=X, 1=Y）</summary>
        public double this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { if (index == 0) m_x = value; else if (index == 1) m_y = value; else throw new ArgumentOutOfRangeException(nameof(index)); }
        }

        /// <summary>判断点坐标是否有效（非NaN、非无穷、非UnsetValue）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y);

        /// <summary>坐标绝对值的最小值</summary>
        public double MinimumCoordinate => Math.Min(Math.Abs(m_x), Math.Abs(m_y));

        /// <summary>坐标绝对值的最大值</summary>
        public double MaximumCoordinate => Math.Max(Math.Abs(m_x), Math.Abs(m_y));

        /// <summary>从x、y坐标构造二维点</summary>
        public Point2d(double x, double y) { m_x = x; m_y = y; }

        /// <summary>从二维向量构造二维点</summary>
        public Point2d(Vector2d vector) { m_x = vector.m_x; m_y = vector.m_y; }

        public static Point2d operator +(Point2d a, Point2d b) => new(a.m_x + b.m_x, a.m_y + b.m_y);
        public static Point2d operator +(Point2d point, Vector2d vector) => new(point.m_x + vector.m_x, point.m_y + vector.m_y);
        public static Vector2d operator -(Point2d a, Point2d b) => new(a.m_x - b.m_x, a.m_y - b.m_y);
        public static Point2d operator -(Point2d point, Vector2d vector) => new(point.m_x - vector.m_x, point.m_y - vector.m_y);
        public static Point2d operator -(Point2d point) => new(-point.m_x, -point.m_y);
        public static Point2d operator *(Point2d point, double t) => new(point.m_x * t, point.m_y * t);
        public static Point2d operator *(double t, Point2d point) => new(point.m_x * t, point.m_y * t);
        public static Point2d operator /(Point2d point, double t) => new(point.m_x / t, point.m_y / t);
        public static bool operator ==(Point2d a, Point2d b) => a.m_x == b.m_x && a.m_y == b.m_y;
        public static bool operator !=(Point2d a, Point2d b) => !(a == b);

        /// <summary>从Point2f隐式转换为Point2d</summary>
        public static implicit operator Point2d(Point2f point) => new(point.m_x, point.m_y);

        /// <summary>从Point2d隐式转换为Point3d（Z=0）</summary>
        public static implicit operator Point3d(Point2d point) => new(point.m_x, point.m_y, 0.0);

        /// <summary>
        /// 计算到目标点的欧几里得距离
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离值</returns>
        public double DistanceTo(Point2d other) =>
            GeometryMath.Hypot(other.m_x - m_x, other.m_y - m_y);

        /// <summary>
        /// 计算到目标点的距离平方
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离平方值</returns>
        public double DistanceToSquared(Point2d other)
        {
            double dx = other.m_x - m_x, dy = other.m_y - m_y;
            return dx * dx + dy * dy;
        }

        /// <summary>
        /// 使用二维变换矩阵变换此点
        /// </summary>
        /// <param name="xform">二维变换矩阵</param>
        public void Transform(Transform2d xform)
        {
            var (x, y) = xform.Apply(m_x, m_y);
            m_x = x; m_y = y;
        }

        /// <summary>
        /// 判断两个点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Point2d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon;

        public bool Equals(Point2d other) => this == other;
        public override bool Equals(object? obj) => obj is Point2d p && this == p;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y);
        public int CompareTo(Point2d other) { int c = m_x.CompareTo(other.m_x); return c != 0 ? c : m_y.CompareTo(other.m_y); }

        public static bool operator <(Point2d left, Point2d right) => left.CompareTo(right) < 0;
        public static bool operator <=(Point2d left, Point2d right) => left.CompareTo(right) <= 0;
        public static bool operator >(Point2d left, Point2d right) => left.CompareTo(right) > 0;
        public static bool operator >=(Point2d left, Point2d right) => left.CompareTo(right) >= 0;
        public override string ToString() => $"{m_x},{m_y}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)}";
    }
}
