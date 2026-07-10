using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 二维向量（双精度）
    /// 对标 Rhino.Geometry.Vector2d
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 16)]
    [DebuggerDisplay("({X}, {Y})")]
    public struct Vector2d : IEquatable<Vector2d>, IFormattable, IEpsilonComparable<Vector2d>
    {
        internal double m_x;
        internal double m_y;

        /// <summary>零向量</summary>
        public static Vector2d Zero => default;

        /// <summary>X轴单位向量</summary>
        public static Vector2d XAxis => new(1.0, 0.0);

        /// <summary>Y轴单位向量</summary>
        public static Vector2d YAxis => new(0.0, 1.0);

        /// <summary>未设置值</summary>
        public static Vector2d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X分量</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y分量</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>按索引访问分量（0=X, 1=Y）</summary>
        public double this[int index]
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

        /// <summary>向量是否有效（非NaN、非无穷、非Unset）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y);

        /// <summary>向量长度</summary>
        public double Length => GeometryMath.Hypot(m_x, m_y);

        /// <summary>向量长度平方</summary>
        public double SquareLength => m_x * m_x + m_y * m_y;

        /// <summary>是否为单位向量</summary>
        public bool IsUnitVector => Math.Abs(Length - 1.0) <= Precision.Confusion;

        /// <summary>是否为零向量</summary>
        public bool IsZero => m_x == 0.0 && m_y == 0.0;

        /// <summary>所有分量是否为有限值（非NaN、非无穷）</summary>
        public bool IsFinite => double.IsFinite(m_x) && double.IsFinite(m_y);

        /// <summary>归一化向量（只读属性）</summary>
        public Vector2d Normalized
        {
            get
            {
                double len = Length;
                if (len <= 0.0) return Unset;
                double inv = 1.0 / len;
                return new Vector2d(m_x * inv, m_y * inv);
            }
        }

        /// <summary>从x、y分量构造向量</summary>
        public Vector2d(double x, double y) { m_x = x; m_y = y; }

        /// <summary>从二维单精度向量构造</summary>
        public Vector2d(Vector2f vector) { m_x = vector.X; m_y = vector.Y; }

        public static Vector2d operator +(Vector2d a, Vector2d b) => new(a.m_x + b.m_x, a.m_y + b.m_y);
        public static Vector2d operator -(Vector2d a, Vector2d b) => new(a.m_x - b.m_x, a.m_y - b.m_y);
        public static Vector2d operator -(Vector2d v) => new(-v.m_x, -v.m_y);
        public static Vector2d operator *(Vector2d v, double t) => new(v.m_x * t, v.m_y * t);
        public static Vector2d operator *(double t, Vector2d v) => new(v.m_x * t, v.m_y * t);
        public static Vector2d operator /(Vector2d v, double t) => new(v.m_x / t, v.m_y / t);

        /// <summary>点积运算符</summary>
        public static double operator *(Vector2d a, Vector2d b) => a.m_x * b.m_x + a.m_y * b.m_y;

        public static bool operator ==(Vector2d a, Vector2d b) => a.m_x == b.m_x && a.m_y == b.m_y;
        public static bool operator !=(Vector2d a, Vector2d b) => !(a == b);

        /// <summary>从Vector2f隐式转换为Vector2d</summary>
        public static implicit operator Vector2d(Vector2f v) => new(v);

        /// <summary>
        /// 二维叉积（返回标量，即z分量）
        /// </summary>
        public static double CrossProduct(Vector2d a, Vector2d b) => a.m_x * b.m_y - a.m_y * b.m_x;

        /// <summary>
        /// 点积
        /// </summary>
        public static double DotProduct(Vector2d a, Vector2d b) => a.m_x * b.m_x + a.m_y * b.m_y;

        /// <summary>
        /// 计算与另一个向量的点积（实例方法）
        /// </summary>
        public double Dot(Vector2d other) => DotProduct(this, other);

        /// <summary>
        /// 计算与另一个向量的叉积（实例方法）
        /// </summary>
        public double Cross(Vector2d other) => CrossProduct(this, other);

        /// <summary>
        /// 计算两个向量之间的夹角（弧度）
        /// </summary>
        public static double AngleBetween(Vector2d a, Vector2d b)
        {
            var ua = a.Normalized;
            var ub = b.Normalized;
            if (!ua.IsValid || !ub.IsValid) return double.NaN;
            return GeometryMath.SafeAcos(ua * ub);
        }

        /// <summary>
        /// 单位化向量（原地修改）
        /// 参考 RhinoCommon：零长度向量时返回 false，向量变为 Unset
        /// </summary>
        /// <returns>是否成功单位化</returns>
        public bool Unitize()
        {
            if (!IsValid) return false;
            double len = Length;
            if (len <= 0.0)
            {
                // 零长度向量：设为Unset，对标RhinoCommon返回Unset向量
                m_x = GeometryMath.UnsetValue;
                m_y = GeometryMath.UnsetValue;
                return false;
            }
            double inv = 1.0 / len;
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
        /// 应用二维变换矩阵
        /// </summary>
        public void Transform(Transform2d xform)
        {
            var (x, y) = xform.Apply(m_x, m_y);
            m_x = x; m_y = y;
        }

        /// <summary>
        /// 判断与另一个向量是否平行
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>1=同向平行, -1=反向平行, 0=不平行</returns>
        public int IsParallelTo(Vector2d other, double angleTolerance = Math.PI / 180.0)
        {
            if (!IsValid || !other.IsValid) return 0;
            double lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0 || lenOther <= 0.0) return 0;
            double d = DotProduct(this, other) / (lenThis * lenOther);
            if (d > 1.0 - Math.Sin(angleTolerance)) return 1;
            if (d < -(1.0 - Math.Sin(angleTolerance))) return -1;
            return 0;
        }

        /// <summary>
        /// 判断与另一个向量是否垂直
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        public bool IsPerpendicularTo(Vector2d other, double angleTolerance = Math.PI / 180.0)
        {
            if (!IsValid || !other.IsValid) return false;
            double lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0 || lenOther <= 0.0) return false;
            double d = Math.Abs(DotProduct(this, other)) / (lenThis * lenOther);
            return d <= Math.Sin(angleTolerance);
        }

        /// <summary>
        /// 将此向量设为与指定向量垂直的向量
        /// 二维版本：交换分量并取反一个分量，得到垂直向量
        /// </summary>
        public bool PerpendicularTo(Vector2d other)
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
        public bool EpsilonEquals(Vector2d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon;

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="a">起始向量</param>
        /// <param name="b">目标向量</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        public static Vector2d Lerp(Vector2d a, Vector2d b, double t)
        {
            double s = 1.0 - t;
            return new Vector2d(s * a.m_x + t * b.m_x, s * a.m_y + t * b.m_y);
        }

        /// <summary>
        /// 逐分量取最小值
        /// </summary>
        public static Vector2d Min(Vector2d a, Vector2d b) =>
            new(Math.Min(a.m_x, b.m_x), Math.Min(a.m_y, b.m_y));

        /// <summary>
        /// 逐分量取最大值
        /// </summary>
        public static Vector2d Max(Vector2d a, Vector2d b) =>
            new(Math.Max(a.m_x, b.m_x), Math.Max(a.m_y, b.m_y));

        /// <summary>
        /// 逐分量取绝对值
        /// </summary>
        public static Vector2d Abs(Vector2d v) =>
            new(Math.Abs(v.m_x), Math.Abs(v.m_y));

        public bool Equals(Vector2d other) => this == other;
        public override bool Equals(object? obj) => obj is Vector2d v && this == v;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y);
        public override string ToString() => $"{m_x},{m_y}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)}";
    }
}
