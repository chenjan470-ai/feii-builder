using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 四维向量（双精度）
    /// 用于NURBS计算中的齐次坐标表示
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 32)]
    [DebuggerDisplay("({X}, {Y}, {Z}, {W})")]
    public struct Vector4d : IEquatable<Vector4d>, IEpsilonComparable<Vector4d>
    {
        internal double m_x;
        internal double m_y;
        internal double m_z;
        internal double m_w;

        /// <summary>零向量</summary>
        public static Vector4d Zero => new(0.0, 0.0, 0.0, 0.0);

        /// <summary>未设置值</summary>
        public static Vector4d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X分量</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y分量</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>Z分量</summary>
        public double Z { get => m_z; set => m_z = value; }

        /// <summary>W分量（齐次权重）</summary>
        public double W { get => m_w; set => m_w = value; }

        /// <summary>按索引访问分量（0=X, 1=Y, 2=Z, 3=W）</summary>
        public double this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, 2 => m_z, 3 => m_w, _ => throw new IndexOutOfRangeException() };
            set
            {
                switch (index)
                {
                    case 0: m_x = value; break;
                    case 1: m_y = value; break;
                    case 2: m_z = value; break;
                    case 3: m_w = value; break;
                    default: throw new IndexOutOfRangeException();
                }
            }
        }

        /// <summary>向量是否有效（非NaN、非无穷、非Unset）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y) && GeometryMath.IsValidDouble(m_z) && GeometryMath.IsValidDouble(m_w);

        /// <summary>向量长度</summary>
        public double Length => Math.Sqrt(m_x * m_x + m_y * m_y + m_z * m_z + m_w * m_w);

        /// <summary>向量长度平方</summary>
        public double SquareLength => m_x * m_x + m_y * m_y + m_z * m_z + m_w * m_w;

        /// <summary>别名：LengthSquared与SquareLength等价</summary>
        public double LengthSquared => SquareLength;

        /// <summary>归一化向量（只读属性）</summary>
        public Vector4d Normalized
        {
            get
            {
                double len = Length;
                if (len <= 0.0) return Unset;
                double inv = 1.0 / len;
                return new Vector4d(m_x * inv, m_y * inv, m_z * inv, m_w * inv);
            }
        }

        /// <summary>是否为零向量</summary>
        public bool IsZero => m_x == 0.0 && m_y == 0.0 && m_z == 0.0 && m_w == 0.0;

        /// <summary>所有分量是否为有限值（非NaN、非无穷）</summary>
        public bool IsFinite => double.IsFinite(m_x) && double.IsFinite(m_y) && double.IsFinite(m_z) && double.IsFinite(m_w);

        /// <summary>从x、y、z、w分量构造向量</summary>
        public Vector4d(double x, double y, double z, double w) { m_x = x; m_y = y; m_z = z; m_w = w; }

        public static Vector4d operator +(Vector4d a, Vector4d b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z, a.m_w + b.m_w);
        public static Vector4d operator -(Vector4d a, Vector4d b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z, a.m_w - b.m_w);
        public static Vector4d operator -(Vector4d v) => new(-v.m_x, -v.m_y, -v.m_z, -v.m_w);
        public static Vector4d operator *(Vector4d v, double t) => new(v.m_x * t, v.m_y * t, v.m_z * t, v.m_w * t);
        public static Vector4d operator *(double t, Vector4d v) => new(v.m_x * t, v.m_y * t, v.m_z * t, v.m_w * t);
        public static Vector4d operator /(Vector4d v, double t) => new(v.m_x / t, v.m_y / t, v.m_z / t, v.m_w / t);
        public static bool operator ==(Vector4d a, Vector4d b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z && a.m_w == b.m_w;
        public static bool operator !=(Vector4d a, Vector4d b) => !(a == b);

        /// <summary>
        /// 点积（静态方法）
        /// </summary>
        public static double DotProduct(Vector4d a, Vector4d b) => a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z + a.m_w * b.m_w;

        /// <summary>
        /// 点积（实例方法）
        /// </summary>
        public double Dot(Vector4d other) => DotProduct(this, other);

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="a">起始向量</param>
        /// <param name="b">目标向量</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        public static Vector4d Lerp(Vector4d a, Vector4d b, double t)
        {
            double s = 1.0 - t;
            return new Vector4d(s * a.m_x + t * b.m_x, s * a.m_y + t * b.m_y, s * a.m_z + t * b.m_z, s * a.m_w + t * b.m_w);
        }

        /// <summary>
        /// 逐分量取最小值
        /// </summary>
        public static Vector4d Min(Vector4d a, Vector4d b) =>
            new(Math.Min(a.m_x, b.m_x), Math.Min(a.m_y, b.m_y), Math.Min(a.m_z, b.m_z), Math.Min(a.m_w, b.m_w));

        /// <summary>
        /// 逐分量取最大值
        /// </summary>
        public static Vector4d Max(Vector4d a, Vector4d b) =>
            new(Math.Max(a.m_x, b.m_x), Math.Max(a.m_y, b.m_y), Math.Max(a.m_z, b.m_z), Math.Max(a.m_w, b.m_w));

        /// <summary>
        /// 逐分量取绝对值
        /// </summary>
        public static Vector4d Abs(Vector4d v) =>
            new(Math.Abs(v.m_x), Math.Abs(v.m_y), Math.Abs(v.m_z), Math.Abs(v.m_w));

        /// <summary>
        /// 单位化向量（原地修改）
        /// </summary>
        /// <returns>是否成功单位化</returns>
        public bool Unitize()
        {
            if (!IsValid) return false;
            double len = Length;
            if (len <= 0.0) return false;
            double inv = 1.0 / len;
            m_x *= inv; m_y *= inv; m_z *= inv; m_w *= inv;
            return true;
        }

        /// <summary>
        /// 判断两个向量是否在给定容差范围内相等
        /// </summary>
        public bool EpsilonEquals(Vector4d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon &&
            Math.Abs(m_z - other.m_z) <= epsilon && Math.Abs(m_w - other.m_w) <= epsilon;

        public bool Equals(Vector4d other) => this == other;
        public override bool Equals(object? obj) => obj is Vector4d v && this == v;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z, m_w);
        public override string ToString() => $"({m_x}, {m_y}, {m_z}, {m_w})";
    }
}
