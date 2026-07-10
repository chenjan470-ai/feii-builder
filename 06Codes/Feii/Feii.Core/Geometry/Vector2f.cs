using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维向量（单精度）
    /// 对标 Rhino.Geometry.Vector2f
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4, Size = 8)]
    [DebuggerDisplay("({X}, {Y})")]
    public struct Vector2f : IEquatable<Vector2f>, IFormattable, IEpsilonComparable<Vector2f>
    {
        internal float m_x;
        internal float m_y;

        /// <summary>零向量</summary>
        public static Vector2f Zero => default;

        /// <summary>X轴单位向量</summary>
        public static Vector2f XAxis => new(1.0f, 0.0f);

        /// <summary>Y轴单位向量</summary>
        public static Vector2f YAxis => new(0.0f, 1.0f);

        /// <summary>未设置值</summary>
        public static Vector2f Unset => new(float.NaN, float.NaN);

        /// <summary>X分量</summary>
        public float X { get => m_x; set => m_x = value; }

        /// <summary>Y分量</summary>
        public float Y { get => m_y; set => m_y = value; }

        /// <summary>按索引访问分量（0=X, 1=Y）</summary>
        public float this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set
            {
                switch (index)
                {
                    case 0: m_x = value; break;
                    case 1: m_y = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(index));
                }
            }
        }

        /// <summary>向量是否有效（非NaN、非无穷）</summary>
        public bool IsValid => !float.IsNaN(m_x) && !float.IsInfinity(m_x) && !float.IsNaN(m_y) && !float.IsInfinity(m_y);

        /// <summary>向量长度</summary>
        public float Length => MathF.Sqrt(m_x * m_x + m_y * m_y);

        /// <summary>向量长度平方</summary>
        public float LengthSquared => m_x * m_x + m_y * m_y;

        /// <summary>是否为单位向量</summary>
        public bool IsUnitVector => MathF.Abs(Length - 1.0f) <= GeometryMath.SingleEpsilon;

        /// <summary>是否为零向量</summary>
        public bool IsZero => m_x == 0.0f && m_y == 0.0f;

        /// <summary>所有分量是否为有限值（非NaN、非无穷）</summary>
        public bool IsFinite => float.IsFinite(m_x) && float.IsFinite(m_y);

        /// <summary>归一化向量（只读属性）</summary>
        public Vector2f Normalized
        {
            get
            {
                float len = Length;
                if (len <= 0.0f) return Unset;
                float inv = 1.0f / len;
                return new Vector2f(m_x * inv, m_y * inv);
            }
        }

        /// <summary>从x、y分量构造向量</summary>
        public Vector2f(float x, float y) { m_x = x; m_y = y; }

        public static Vector2f operator +(Vector2f a, Vector2f b) => new(a.m_x + b.m_x, a.m_y + b.m_y);
        public static Vector2f operator -(Vector2f a, Vector2f b) => new(a.m_x - b.m_x, a.m_y - b.m_y);
        public static Vector2f operator -(Vector2f v) => new(-v.m_x, -v.m_y);
        public static Vector2f operator *(Vector2f v, float t) => new(v.m_x * t, v.m_y * t);
        public static Vector2f operator *(float t, Vector2f v) => new(v.m_x * t, v.m_y * t);
        public static Vector2f operator /(Vector2f v, float t) => new(v.m_x / t, v.m_y / t);
        public static bool operator ==(Vector2f a, Vector2f b) => a.m_x == b.m_x && a.m_y == b.m_y;
        public static bool operator !=(Vector2f a, Vector2f b) => !(a == b);

        /// <summary>从Vector2f隐式转换为Vector2d</summary>
        public static implicit operator Vector2d(Vector2f v) => new(v);

        /// <summary>
        /// 二维叉积（返回标量，即z分量）
        /// </summary>
        public static float CrossProduct(Vector2f a, Vector2f b) => a.m_x * b.m_y - a.m_y * b.m_x;

        /// <summary>
        /// 点积（静态方法）
        /// </summary>
        public static float DotProduct(Vector2f a, Vector2f b) => a.m_x * b.m_x + a.m_y * b.m_y;

        /// <summary>
        /// 计算与另一个向量的点积（实例方法）
        /// </summary>
        public float Dot(Vector2f other) => DotProduct(this, other);

        /// <summary>
        /// 计算与另一个向量的叉积（实例方法）
        /// </summary>
        public float Cross(Vector2f other) => CrossProduct(this, other);

        /// <summary>
        /// 计算两个向量之间的夹角（弧度）
        /// </summary>
        public static float AngleBetween(Vector2f a, Vector2f b)
        {
            var ua = a.Normalized;
            var ub = b.Normalized;
            if (!ua.IsValid || !ub.IsValid) return float.NaN;
            float d = Math.Clamp(DotProduct(ua, ub), -1.0f, 1.0f);
            return MathF.Acos(d);
        }

        /// <summary>
        /// 单位化向量（原地修改）
        /// </summary>
        /// <returns>是否成功单位化</returns>
        public bool Unitize()
        {
            if (!IsValid) return false;
            float len = Length;
            if (len <= 0.0f) return false;
            float inv = 1.0f / len;
            m_x *= inv; m_y *= inv;
            return true;
        }

        /// <summary>
        /// 反转向量方向（原地修改）
        /// </summary>
        public bool Reverse()
        {
            if (!IsValid) return false;
            m_x = -m_x; m_y = -m_y;
            return true;
        }

        /// <summary>
        /// 判断与另一个向量是否平行
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>1=同向平行, -1=反向平行, 0=不平行</returns>
        public int IsParallelTo(Vector2f other, float angleTolerance = MathF.PI / 180.0f)
        {
            if (!IsValid || !other.IsValid) return 0;
            float lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0f || lenOther <= 0.0f) return 0;
            float d = DotProduct(this, other) / (lenThis * lenOther);
            if (d > 1.0f - MathF.Sin(angleTolerance)) return 1;
            if (d < -(1.0f - MathF.Sin(angleTolerance))) return -1;
            return 0;
        }

        /// <summary>
        /// 判断与另一个向量是否垂直
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        public bool IsPerpendicularTo(Vector2f other, float angleTolerance = MathF.PI / 180.0f)
        {
            if (!IsValid || !other.IsValid) return false;
            float lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0f || lenOther <= 0.0f) return false;
            float d = MathF.Abs(DotProduct(this, other)) / (lenThis * lenOther);
            return d <= MathF.Sin(angleTolerance);
        }

        /// <summary>
        /// 将此向量设为与指定向量垂直的向量
        /// 二维版本：交换分量并取反一个分量，得到垂直向量
        /// </summary>
        public bool PerpendicularTo(Vector2f other)
        {
            if (!other.IsValid || other.IsZero) return false;
            // 二维垂直向量：将(x,y)旋转90度得到(-y,x)
            m_x = -other.m_y;
            m_y = other.m_x;
            return true;
        }

        /// <summary>
        /// 判断两个向量是否在给定容差范围内相等
        /// </summary>
        public bool EpsilonEquals(Vector2f other, double epsilon) =>
            MathF.Abs(m_x - other.m_x) <= epsilon && MathF.Abs(m_y - other.m_y) <= epsilon;

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="a">起始向量</param>
        /// <param name="b">目标向量</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        public static Vector2f Lerp(Vector2f a, Vector2f b, float t)
        {
            float s = 1.0f - t;
            return new Vector2f(s * a.m_x + t * b.m_x, s * a.m_y + t * b.m_y);
        }

        /// <summary>
        /// 逐分量取最小值
        /// </summary>
        public static Vector2f Min(Vector2f a, Vector2f b) =>
            new(MathF.Min(a.m_x, b.m_x), MathF.Min(a.m_y, b.m_y));

        /// <summary>
        /// 逐分量取最大值
        /// </summary>
        public static Vector2f Max(Vector2f a, Vector2f b) =>
            new(MathF.Max(a.m_x, b.m_x), MathF.Max(a.m_y, b.m_y));

        /// <summary>
        /// 逐分量取绝对值
        /// </summary>
        public static Vector2f Abs(Vector2f v) =>
            new(MathF.Abs(v.m_x), MathF.Abs(v.m_y));

        public bool Equals(Vector2f other) => this == other;
        public override bool Equals(object? obj) => obj is Vector2f v && this == v;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y);
        public override string ToString() => $"{m_x},{m_y}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)}";
    }
}
