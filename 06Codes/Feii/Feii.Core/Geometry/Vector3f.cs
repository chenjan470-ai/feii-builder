using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维向量（单精度）
    /// 对标 Rhino.Geometry.Vector3f
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 4, Size = 12)]
    [DebuggerDisplay("({X}, {Y}, {Z})")]
    public struct Vector3f : IEquatable<Vector3f>, IFormattable, IEpsilonComparable<Vector3f>
    {
        internal float m_x;
        internal float m_y;
        internal float m_z;

        /// <summary>零向量</summary>
        public static Vector3f Zero => default;

        /// <summary>X轴单位向量</summary>
        public static Vector3f XAxis => new(1.0f, 0.0f, 0.0f);

        /// <summary>Y轴单位向量</summary>
        public static Vector3f YAxis => new(0.0f, 1.0f, 0.0f);

        /// <summary>Z轴单位向量</summary>
        public static Vector3f ZAxis => new(0.0f, 0.0f, 1.0f);

        /// <summary>未设置值</summary>
        public static Vector3f Unset => new(float.NaN, float.NaN, float.NaN);

        /// <summary>X分量</summary>
        public float X { get => m_x; set => m_x = value; }

        /// <summary>Y分量</summary>
        public float Y { get => m_y; set => m_y = value; }

        /// <summary>Z分量</summary>
        public float Z { get => m_z; set => m_z = value; }

        /// <summary>按索引访问分量（0=X, 1=Y, 2=Z）</summary>
        public float this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, 2 => m_z, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set
            {
                switch (index)
                {
                    case 0: m_x = value; break;
                    case 1: m_y = value; break;
                    case 2: m_z = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(index));
                }
            }
        }

        /// <summary>向量是否有效（非NaN、非无穷）</summary>
        public bool IsValid => !float.IsNaN(m_x) && !float.IsInfinity(m_x) && !float.IsNaN(m_y) && !float.IsInfinity(m_y) && !float.IsNaN(m_z) && !float.IsInfinity(m_z);

        /// <summary>向量长度</summary>
        public float Length => MathF.Sqrt(m_x * m_x + m_y * m_y + m_z * m_z);

        /// <summary>向量长度平方</summary>
        public float LengthSquared => m_x * m_x + m_y * m_y + m_z * m_z;

        /// <summary>是否为单位向量</summary>
        public bool IsUnitVector => MathF.Abs(Length - 1.0f) <= GeometryMath.SingleEpsilon;

        /// <summary>是否为零向量</summary>
        public bool IsZero => m_x == 0.0f && m_y == 0.0f && m_z == 0.0f;

        /// <summary>所有分量是否为有限值（非NaN、非无穷）</summary>
        public bool IsFinite => float.IsFinite(m_x) && float.IsFinite(m_y) && float.IsFinite(m_z);

        /// <summary>归一化向量（只读属性）</summary>
        public Vector3f Normalized
        {
            get
            {
                float len = Length;
                if (len <= 0.0f) return Unset;
                float inv = 1.0f / len;
                return new Vector3f(m_x * inv, m_y * inv, m_z * inv);
            }
        }

        /// <summary>单位向量（归一化向量的别名，与 Normalized 功能相同）</summary>
        public Vector3f UnitVector => Normalized;

        /// <summary>最小坐标绝对值</summary>
        public float MinimumCoordinate => MathF.Min(MathF.Abs(m_x), MathF.Min(MathF.Abs(m_y), MathF.Abs(m_z)));

        /// <summary>最大坐标绝对值</summary>
        public float MaximumCoordinate => MathF.Max(MathF.Abs(m_x), MathF.Max(MathF.Abs(m_y), MathF.Abs(m_z)));

        /// <summary>从x、y、z分量构造向量</summary>
        public Vector3f(float x, float y, float z) { m_x = x; m_y = y; m_z = z; }

        public static Vector3f operator +(Vector3f a, Vector3f b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z);
        public static Vector3f operator -(Vector3f a, Vector3f b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z);
        public static Vector3f operator -(Vector3f v) => new(-v.m_x, -v.m_y, -v.m_z);
        public static Vector3f operator *(Vector3f v, float t) => new(v.m_x * t, v.m_y * t, v.m_z * t);
        public static Vector3f operator *(float t, Vector3f v) => new(v.m_x * t, v.m_y * t, v.m_z * t);
        public static Vector3f operator /(Vector3f v, float t) => new(v.m_x / t, v.m_y / t, v.m_z / t);
        public static bool operator ==(Vector3f a, Vector3f b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z;
        public static bool operator !=(Vector3f a, Vector3f b) => !(a == b);

        /// <summary>叉积
        /// </summary>
        public static Vector3f CrossProduct(Vector3f a, Vector3f b) =>
            new(a.m_y * b.m_z - b.m_y * a.m_z, a.m_z * b.m_x - b.m_z * a.m_x, a.m_x * b.m_y - b.m_x * a.m_y);

        /// <summary>
        /// 点积（静态方法）
        /// </summary>
        public static float DotProduct(Vector3f a, Vector3f b) => a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z;

        /// <summary>
        /// 计算与另一个向量的点积（实例方法）
        /// </summary>
        public float Dot(Vector3f other) => DotProduct(this, other);

        /// <summary>
        /// 计算与另一个向量的叉积（实例方法）
        /// </summary>
        public Vector3f Cross(Vector3f other) => CrossProduct(this, other);

        /// <summary>
        /// 计算两个向量之间的夹角（弧度）
        /// </summary>
        public static float AngleBetween(Vector3f a, Vector3f b)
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
            m_x *= inv; m_y *= inv; m_z *= inv;
            return true;
        }

        /// <summary>
        /// 尝试单位化向量（原地修改）
        /// 与 Unitize 不同，失败时不修改向量，保持原值
        /// 适用于需要保留原始向量的场景
        /// </summary>
        /// <returns>是否成功单位化</returns>
        public bool TryUnitize()
        {
            if (!IsValid) return false;
            float len = Length;
            if (len < GeometryMath.SingleEpsilon) return false;
            float inv = 1.0f / len;
            m_x *= inv; m_y *= inv; m_z *= inv;
            return true;
        }

        /// <summary>
        /// 判断向量是否为微小向量（长度小于给定容差）
        /// </summary>
        /// <param name="tolerance">容差</param>
        /// <returns>向量长度是否小于容差</returns>
        public bool IsTiny(double tolerance)
        {
            if (!IsValid) return false;
            return Length < tolerance;
        }

        /// <summary>
        /// 反转向量方向（原地修改）
        /// </summary>
        public bool Reverse()
        {
            if (!IsValid) return false;
            m_x = -m_x; m_y = -m_y; m_z = -m_z;
            return true;
        }

        /// <summary>
        /// 应用三维变换矩阵
        /// </summary>
        public void Transform(Transform xform)
        {
            float x = (float)(xform[0, 0] * m_x + xform[0, 1] * m_y + xform[0, 2] * m_z);
            float y = (float)(xform[1, 0] * m_x + xform[1, 1] * m_y + xform[1, 2] * m_z);
            float z = (float)(xform[2, 0] * m_x + xform[2, 1] * m_y + xform[2, 2] * m_z);
            m_x = x; m_y = y; m_z = z;
        }

        /// <summary>
        /// 绕指定轴旋转向量
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="rotationAxis">旋转轴</param>
        public bool Rotate(float angleRadians, Vector3f rotationAxis)
        {
            if (!IsValid || !rotationAxis.IsValid) return false;
            var axis = new Vector3d(rotationAxis);
            axis.Unitize();
            var xform = Feii.Core.Geometry.Transform.Rotation(angleRadians, axis, Point3d.Origin);
            double dx = xform[0, 0] * m_x + xform[0, 1] * m_y + xform[0, 2] * m_z;
            double dy = xform[1, 0] * m_x + xform[1, 1] * m_y + xform[1, 2] * m_z;
            double dz = xform[2, 0] * m_x + xform[2, 1] * m_y + xform[2, 2] * m_z;
            m_x = (float)dx; m_y = (float)dy; m_z = (float)dz;
            return true;
        }

        /// <summary>
        /// 判断与另一个向量是否平行
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>1=同向平行, -1=反向平行, 0=不平行</returns>
        public int IsParallelTo(Vector3f other, float angleTolerance = MathF.PI / 180.0f)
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
        public bool IsPerpendicularTo(Vector3f other, float angleTolerance = MathF.PI / 180.0f)
        {
            if (!IsValid || !other.IsValid) return false;
            float lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0f || lenOther <= 0.0f) return false;
            float d = MathF.Abs(DotProduct(this, other)) / (lenThis * lenOther);
            return d <= MathF.Sin(angleTolerance);
        }

        /// <summary>
        /// 将此向量设为与指定向量垂直的向量
        /// </summary>
        public bool PerpendicularTo(Vector3f other)
        {
            if (!other.IsValid || other.IsZero) return false;
            float ax = MathF.Abs(other.m_x), ay = MathF.Abs(other.m_y), az = MathF.Abs(other.m_z);
            if (ax >= ay && ax >= az)
                m_x = -(other.m_y + other.m_z) / other.m_x;
            else if (ay >= ax && ay >= az)
                m_y = -(other.m_x + other.m_z) / other.m_y;
            else
                m_z = -(other.m_x + other.m_y) / other.m_z;
            return true;
        }

        /// <summary>
        /// 判断两个向量是否在给定容差范围内相等
        /// </summary>
        public bool EpsilonEquals(Vector3f other, double epsilon) =>
            MathF.Abs(m_x - other.m_x) <= epsilon && MathF.Abs(m_y - other.m_y) <= epsilon && MathF.Abs(m_z - other.m_z) <= epsilon;

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="a">起始向量</param>
        /// <param name="b">目标向量</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        public static Vector3f Lerp(Vector3f a, Vector3f b, float t)
        {
            float s = 1.0f - t;
            return new Vector3f(s * a.m_x + t * b.m_x, s * a.m_y + t * b.m_y, s * a.m_z + t * b.m_z);
        }

        /// <summary>
        /// 逐分量取最小值
        /// </summary>
        public static Vector3f Min(Vector3f a, Vector3f b) =>
            new(MathF.Min(a.m_x, b.m_x), MathF.Min(a.m_y, b.m_y), MathF.Min(a.m_z, b.m_z));

        /// <summary>
        /// 逐分量取最大值
        /// </summary>
        public static Vector3f Max(Vector3f a, Vector3f b) =>
            new(MathF.Max(a.m_x, b.m_x), MathF.Max(a.m_y, b.m_y), MathF.Max(a.m_z, b.m_z));

        /// <summary>
        /// 逐分量取绝对值
        /// </summary>
        public static Vector3f Abs(Vector3f v) =>
            new(MathF.Abs(v.m_x), MathF.Abs(v.m_y), MathF.Abs(v.m_z));

        public bool Equals(Vector3f other) => this == other;
        public override bool Equals(object? obj) => obj is Vector3f v && this == v;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z);
        public override string ToString() => $"{m_x},{m_y},{m_z}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)},{m_z.ToString(format, formatProvider)}";
    }
}
