using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维向量（双精度）
    /// 对标 Rhino.Geometry.Vector3d
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 24)]
    [DebuggerDisplay("({X}, {Y}, {Z})")]
    public struct Vector3d : IEquatable<Vector3d>, IComparable<Vector3d>, IFormattable, IEpsilonComparable<Vector3d>
    {
        internal double m_x;
        internal double m_y;
        internal double m_z;

        /// <summary>零向量</summary>
        public static Vector3d Zero => default;

        /// <summary>X轴单位向量</summary>
        public static Vector3d XAxis => new(1.0, 0.0, 0.0);

        /// <summary>Y轴单位向量</summary>
        public static Vector3d YAxis => new(0.0, 1.0, 0.0);

        /// <summary>Z轴单位向量</summary>
        public static Vector3d ZAxis => new(0.0, 0.0, 1.0);

        /// <summary>未设置值</summary>
        public static Vector3d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X分量</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y分量</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>Z分量</summary>
        public double Z { get => m_z; set => m_z = value; }

        /// <summary>按索引访问分量（0=X, 1=Y, 2=Z）</summary>
        public double this[int index]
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

        /// <summary>向量是否有效（非NaN、非无穷、非Unset）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y) && GeometryMath.IsValidDouble(m_z);

        /// <summary>向量长度</summary>
        public double Length => GeometryMath.Hypot(m_x, m_y, m_z);

        /// <summary>向量长度平方</summary>
        public double SquareLength => m_x * m_x + m_y * m_y + m_z * m_z;

        /// <summary>是否为单位向量</summary>
        public bool IsUnitVector => Math.Abs(Length - 1.0) <= Precision.Confusion;

        /// <summary>是否为零向量</summary>
        public bool IsZero => m_x == 0.0 && m_y == 0.0 && m_z == 0.0;

        /// <summary>所有分量是否为有限值（非NaN、非无穷）</summary>
        public bool IsFinite => double.IsFinite(m_x) && double.IsFinite(m_y) && double.IsFinite(m_z);

        /// <summary>最小坐标绝对值</summary>
        public double MinimumCoordinate => Math.Min(Math.Abs(m_x), Math.Min(Math.Abs(m_y), Math.Abs(m_z)));

        /// <summary>最大坐标绝对值</summary>
        public double MaximumCoordinate => Math.Max(Math.Abs(m_x), Math.Max(Math.Abs(m_y), Math.Abs(m_z)));

        /// <summary>归一化向量（只读属性）</summary>
        public Vector3d Normalized
        {
            get
            {
                double len = Length;
                if (len <= 0.0) return Unset;
                double inv = 1.0 / len;
                return new Vector3d(m_x * inv, m_y * inv, m_z * inv);
            }
        }

        /// <summary>单位向量（归一化向量的别名，与 Normalized 功能相同）</summary>
        public Vector3d UnitVector => Normalized;

        /// <summary>从x、y、z分量构造向量</summary>
        public Vector3d(double x, double y, double z) { m_x = x; m_y = y; m_z = z; }

        /// <summary>从Point3d构造向量</summary>
        public Vector3d(Point3d point) { m_x = point.X; m_y = point.Y; m_z = point.Z; }

        /// <summary>从Vector3f构造向量</summary>
        public Vector3d(Vector3f vector) { m_x = vector.X; m_y = vector.Y; m_z = vector.Z; }

        public static Vector3d operator +(Vector3d a, Vector3d b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z);
        public static Vector3d operator -(Vector3d a, Vector3d b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z);
        public static Vector3d operator -(Vector3d v) => new(-v.m_x, -v.m_y, -v.m_z);
        public static Vector3d operator *(Vector3d v, double t) => new(v.m_x * t, v.m_y * t, v.m_z * t);
        public static Vector3d operator *(double t, Vector3d v) => new(v.m_x * t, v.m_y * t, v.m_z * t);
        public static Vector3d operator /(Vector3d v, double t) => new(v.m_x / t, v.m_y / t, v.m_z / t);

        /// <summary>点积运算符</summary>
        public static double operator *(Vector3d a, Vector3d b) => a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z;

        public static bool operator ==(Vector3d a, Vector3d b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z;
        public static bool operator !=(Vector3d a, Vector3d b) => !(a == b);

        /// <summary>从Vector3f隐式转换为Vector3d</summary>
        public static implicit operator Vector3d(Vector3f v) => new(v);

        /// <summary>
        /// 叉积
        /// </summary>
        public static Vector3d CrossProduct(Vector3d a, Vector3d b) =>
            new(a.m_y * b.m_z - b.m_y * a.m_z, a.m_z * b.m_x - b.m_z * a.m_x, a.m_x * b.m_y - b.m_x * a.m_y);

        /// <summary>
        /// 点积
        /// </summary>
        public static double DotProduct(Vector3d a, Vector3d b) => a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z;

        /// <summary>
        /// 计算与另一个向量的点积（实例方法）
        /// </summary>
        public double Dot(Vector3d other) => DotProduct(this, other);

        /// <summary>
        /// 计算与另一个向量的叉积（实例方法）
        /// </summary>
        public Vector3d Cross(Vector3d other) => CrossProduct(this, other);

        /// <summary>
        /// 计算此向量在指定方向上的拒绝分量（与 Projection 配对）
        /// 公式：v - onto * (v·onto / onto²)
        /// 几何意义：去除 onto 方向的投影后剩余的垂直分量
        /// </summary>
        /// <param name="onto">投影方向向量</param>
        /// <returns>onto 为零向量时返回 this，否则返回拒绝分量</returns>
        public Vector3d Rejection(Vector3d onto)
        {
            double s = onto.SquareLength;
            if (s <= 0.0) return this;
            double d = DotProduct(this, onto) / s;
            return new Vector3d(m_x - onto.m_x * d, m_y - onto.m_y * d, m_z - onto.m_z * d);
        }

        /// <summary>
        /// 计算两个向量之间的夹角（弧度）
        /// </summary>
        public static double AngleBetween(Vector3d a, Vector3d b)
        {
            var ua = a.Normalized;
            var ub = b.Normalized;
            if (!ua.IsValid || !ub.IsValid) return double.NaN;
            return GeometryMath.SafeAcos(ua * ub);
        }

        /// <summary>
        /// 计算两个向量之间的有符号夹角（弧度），以法向量确定符号
        /// </summary>
        public static double AngleBetween(Vector3d a, Vector3d b, Vector3d normal)
        {
            double angle = AngleBetween(a, b);
            if (double.IsNaN(angle)) return double.NaN;
            var ua = a.Normalized;
            var ub = b.Normalized;
            Vector3d cross = CrossProduct(ua, ub);
            if (DotProduct(cross, normal) < 0) angle = 2.0 * Math.PI - angle;
            return angle;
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
            if (len < GeometryMath.Epsilon)
            {
                // 零长度或近零向量：设为Unset，对标RhinoCommon返回Unset向量
                m_x = GeometryMath.UnsetValue;
                m_y = GeometryMath.UnsetValue;
                m_z = GeometryMath.UnsetValue;
                return false;
            }
            double inv = 1.0 / len;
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
            double len = Length;
            if (len < GeometryMath.Epsilon) return false;
            double inv = 1.0 / len;
            m_x *= inv; m_y *= inv; m_z *= inv;
            return true;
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
            double x = xform[0, 0] * m_x + xform[0, 1] * m_y + xform[0, 2] * m_z;
            double y = xform[1, 0] * m_x + xform[1, 1] * m_y + xform[1, 2] * m_z;
            double z = xform[2, 0] * m_x + xform[2, 1] * m_y + xform[2, 2] * m_z;
            m_x = x; m_y = y; m_z = z;
        }

        /// <summary>
        /// 绕指定轴旋转向量
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        /// <param name="rotationAxis">旋转轴</param>
        public bool Rotate(double angleRadians, Vector3d rotationAxis)
        {
            if (!IsValid || !rotationAxis.IsValid) return false;
            var axis = rotationAxis;
            axis.Unitize();
            var xform = Feii.Core.Geometry.Transform.Rotation(angleRadians, axis, Point3d.Origin);
            this.Transform(xform);
            return true;
        }

        /// <summary>
        /// 判断与另一个向量是否平行
        /// </summary>
        /// <param name="other">比较向量</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>1=同向平行, -1=反向平行, 0=不平行</returns>
        public int IsParallelTo(Vector3d other, double angleTolerance = Math.PI / 180.0)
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
        public bool IsPerpendicularTo(Vector3d other, double angleTolerance = Math.PI / 180.0)
        {
            if (!IsValid || !other.IsValid) return false;
            double lenThis = Length, lenOther = other.Length;
            if (lenThis <= 0.0 || lenOther <= 0.0) return false;
            double d = Math.Abs(DotProduct(this, other)) / (lenThis * lenOther);
            return d <= Math.Sin(angleTolerance);
        }

        /// <summary>
        /// 将此向量设为与指定向量垂直的向量
        /// </summary>
        public bool PerpendicularTo(Vector3d other)
        {
            if (!other.IsValid || other.IsZero) return false;
            double ax = Math.Abs(other.m_x), ay = Math.Abs(other.m_y), az = Math.Abs(other.m_z);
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
        public bool EpsilonEquals(Vector3d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon && Math.Abs(m_z - other.m_z) <= epsilon;

        /// <summary>
        /// 线性插值
        /// </summary>
        /// <param name="a">起始向量</param>
        /// <param name="b">目标向量</param>
        /// <param name="t">插值参数（0=a, 1=b）</param>
        public static Vector3d Lerp(Vector3d a, Vector3d b, double t)
        {
            double s = 1.0 - t;
            return new Vector3d(s * a.m_x + t * b.m_x, s * a.m_y + t * b.m_y, s * a.m_z + t * b.m_z);
        }

        /// <summary>
        /// 向量反射
        /// 计算向量在法向量方向的反射向量
        /// 公式：r = v - 2 * (v · n) * n
        /// </summary>
        /// <param name="v">入射向量</param>
        /// <param name="n">法向量（必须为单位向量）</param>
        /// <returns>反射向量</returns>
        public static Vector3d Reflect(Vector3d v, Vector3d n)
        {
            // 确保法向量是单位向量
            var normal = n.Normalized;
            if (!normal.IsValid) return Unset;

            // 反射公式：r = v - 2 * (v · n) * n
            double dot = DotProduct(v, normal);
            return new Vector3d(
                v.m_x - 2.0 * dot * normal.m_x,
                v.m_y - 2.0 * dot * normal.m_y,
                v.m_z - 2.0 * dot * normal.m_z);
        }

        /// <summary>
        /// 逐分量取最小值
        /// </summary>
        public static Vector3d Min(Vector3d a, Vector3d b) =>
            new(Math.Min(a.m_x, b.m_x), Math.Min(a.m_y, b.m_y), Math.Min(a.m_z, b.m_z));

        /// <summary>
        /// 逐分量取最大值
        /// </summary>
        public static Vector3d Max(Vector3d a, Vector3d b) =>
            new(Math.Max(a.m_x, b.m_x), Math.Max(a.m_y, b.m_y), Math.Max(a.m_z, b.m_z));

        /// <summary>
        /// 逐分量取绝对值
        /// </summary>
        public static Vector3d Abs(Vector3d v) =>
            new(Math.Abs(v.m_x), Math.Abs(v.m_y), Math.Abs(v.m_z));

        #region 线性组合（SetLinearForm）

        /// <summary>
        /// 线性组合：a1 * v1
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1) =>
            new(a1 * v1.m_x, a1 * v1.m_y, a1 * v1.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + v2
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, Vector3d v2) =>
            new(a1 * v1.m_x + v2.m_x, a1 * v1.m_y + v2.m_y, a1 * v1.m_z + v2.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + a2 * v2
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, double a2, Vector3d v2) =>
            new(a1 * v1.m_x + a2 * v2.m_x, a1 * v1.m_y + a2 * v2.m_y, a1 * v1.m_z + a2 * v2.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + a2 * v2 + v3
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, double a2, Vector3d v2, Vector3d v3) =>
            new(a1 * v1.m_x + a2 * v2.m_x + v3.m_x,
                a1 * v1.m_y + a2 * v2.m_y + v3.m_y,
                a1 * v1.m_z + a2 * v2.m_z + v3.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + a2 * v2 + a3 * v3
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, double a2, Vector3d v2, double a3, Vector3d v3) =>
            new(a1 * v1.m_x + a2 * v2.m_x + a3 * v3.m_x,
                a1 * v1.m_y + a2 * v2.m_y + a3 * v3.m_y,
                a1 * v1.m_z + a2 * v2.m_z + a3 * v3.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + a2 * v2 + a3 * v3 + v4
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, double a2, Vector3d v2, double a3, Vector3d v3, Vector3d v4) =>
            new(a1 * v1.m_x + a2 * v2.m_x + a3 * v3.m_x + v4.m_x,
                a1 * v1.m_y + a2 * v2.m_y + a3 * v3.m_y + v4.m_y,
                a1 * v1.m_z + a2 * v2.m_z + a3 * v3.m_z + v4.m_z);

        /// <summary>
        /// 线性组合：a1 * v1 + a2 * v2 + a3 * v3 + a4 * v4
        /// 参考 OCCT gp_Vec::SetLinearForm，避免创建临时对象
        /// </summary>
        public static Vector3d SetLinearForm(double a1, Vector3d v1, double a2, Vector3d v2, double a3, Vector3d v3, double a4, Vector3d v4) =>
            new(a1 * v1.m_x + a2 * v2.m_x + a3 * v3.m_x + a4 * v4.m_x,
                a1 * v1.m_y + a2 * v2.m_y + a3 * v3.m_y + a4 * v4.m_y,
                a1 * v1.m_z + a2 * v2.m_z + a3 * v3.m_z + a4 * v4.m_z);

        #endregion

        #region 高级向量运算

        /// <summary>
        /// 二重叉积：a × (b × c) = b * (a · c) - c * (a · b)
        /// 利用向量恒等式展开，避免两次叉积带来的精度损失
        /// </summary>
        public static Vector3d CrossCross(Vector3d a, Vector3d b, Vector3d c)
        {
            double ac = a.m_x * c.m_x + a.m_y * c.m_y + a.m_z * c.m_z;
            double ab = a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z;
            return new Vector3d(b.m_x * ac - c.m_x * ab, b.m_y * ac - c.m_y * ab, b.m_z * ac - c.m_z * ab);
        }

        /// <summary>
        /// 混合积（标量三重积）：a · (b × c)
        /// 几何意义为以 a、b、c 为棱的平行六面体的有向体积
        /// </summary>
        public static double DotCross(Vector3d a, Vector3d b, Vector3d c)
        {
            return a.m_x * (b.m_y * c.m_z - b.m_z * c.m_y)
                 + a.m_y * (b.m_z * c.m_x - b.m_x * c.m_z)
                 + a.m_z * (b.m_x * c.m_y - b.m_y * c.m_x);
        }

        /// <summary>
        /// 生成与给定法向量正交的向量对（Duff et al. 方法，Pixar 论文）
        /// 算法：找到 n 的最小分量，将该分量置零，交换并取反其余两个分量得到 u，
        /// 然后 u × n 得到 v，保证 (u, v, n) 构成右手正交系
        /// </summary>
        /// <param name="n">输入法向量（不需要单位化）</param>
        /// <param name="u">输出：与 n 正交的第一个向量</param>
        /// <param name="v">输出：与 n 和 u 均正交的第二个向量</param>
        /// <returns>是否成功生成正交向量对（n 为零向量时返回 false）</returns>
        public static bool MakePerpVectors(Vector3d n, out Vector3d u, out Vector3d v)
        {
            // 找到绝对值最小的分量，以获得数值最稳定的垂直向量
            double ax = Math.Abs(n.m_x), ay = Math.Abs(n.m_y), az = Math.Abs(n.m_z);

            if (ax <= ay && ax <= az)
            {
                // X 分量最小：置零 X，交换并取反 Y 和 Z
                u = new Vector3d(0.0, -n.m_z, n.m_y);
            }
            else if (ay <= ax && ay <= az)
            {
                // Y 分量最小：置零 Y，交换并取反 Z 和 X
                u = new Vector3d(-n.m_z, 0.0, n.m_x);
            }
            else
            {
                // Z 分量最小：置零 Z，交换并取反 X 和 Y
                u = new Vector3d(-n.m_y, n.m_x, 0.0);
            }

            double uLenSq = u.SquareLength;
            if (uLenSq < GeometryMath.Epsilon)
            {
                // n 为零向量，无法生成正交向量
                u = Zero;
                v = Zero;
                return false;
            }

            // 归一化 u
            double invLen = 1.0 / Math.Sqrt(uLenSq);
            u = new Vector3d(u.m_x * invLen, u.m_y * invLen, u.m_z * invLen);

            // v = u × n，保证右手系 (u, v, n)
            v = CrossProduct(u, n);

            // 归一化 v（n 可能不是单位向量，所以 v 不一定是单位长度）
            double vLen = v.Length;
            if (vLen > GeometryMath.Epsilon)
            {
                double invV = 1.0 / vLen;
                v = new Vector3d(v.m_x * invV, v.m_y * invV, v.m_z * invV);
            }

            return true;
        }

        /// <summary>
        /// 计算单位向量的正交补（GTEngine 方法）
        /// 给定一个单位向量 v，计算两个与之正交的单位向量 u 和 w，
        /// 使得 (u, w, v) 构成右手正交坐标系
        /// </summary>
        /// <param name="v">输入单位向量</param>
        /// <param name="u">输出：与 v 正交的第一个单位向量</param>
        /// <param name="w">输出：与 v 和 u 均正交的第二个单位向量</param>
        public static void ComputeOrthogonalComplement(Vector3d v, out Vector3d u, out Vector3d w)
        {
            MakePerpVectors(v, out u, out w);
            // 确保右手系：w = v × u
            w = CrossProduct(v, u);
            double wLen = w.Length;
            if (wLen > GeometryMath.Epsilon)
            {
                double inv = 1.0 / wLen;
                w = new Vector3d(w.m_x * inv, w.m_y * inv, w.m_z * inv);
            }
        }

        /// <summary>
        /// 向量余切：cot(θ) = (a · b) / |a × b|
        /// 用于离散微分几何（如余切拉普拉斯权重计算）
        /// </summary>
        /// <param name="a">第一个向量</param>
        /// <param name="b">第二个向量</param>
        /// <returns>两向量夹角的余切值；若叉积为零（平行）返回 double.NaN</returns>
        public static double VectorCot(Vector3d a, Vector3d b)
        {
            double crossLenSq = a.m_y * b.m_z - a.m_z * b.m_y;
            double cy = a.m_z * b.m_x - a.m_x * b.m_z;
            double cz = a.m_x * b.m_y - a.m_y * b.m_x;
            double crossLen = Math.Sqrt(crossLenSq * crossLenSq + cy * cy + cz * cz);
            if (crossLen < GeometryMath.Epsilon) return double.NaN;
            return (a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z) / crossLen;
        }

        /// <summary>
        /// 向量正切：tan(θ) = |a × b| / (a · b)
        /// 用于离散微分几何
        /// </summary>
        /// <param name="a">第一个向量</param>
        /// <param name="b">第二个向量</param>
        /// <returns>两向量夹角的正切值；若点积为零（垂直）返回 double.NaN</returns>
        public static double VectorTan(Vector3d a, Vector3d b)
        {
            double dot = a.m_x * b.m_x + a.m_y * b.m_y + a.m_z * b.m_z;
            if (Math.Abs(dot) < GeometryMath.Epsilon) return double.NaN;
            double crossLenSq = a.m_y * b.m_z - a.m_z * b.m_y;
            double cy = a.m_z * b.m_x - a.m_x * b.m_z;
            double cz = a.m_x * b.m_y - a.m_y * b.m_x;
            double crossLen = Math.Sqrt(crossLenSq * crossLenSq + cy * cy + cz * cz);
            return crossLen / dot;
        }

        #endregion

        public bool Equals(Vector3d other) => this == other;
        public override bool Equals(object? obj) => obj is Vector3d v && this == v;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z);
        public int CompareTo(Vector3d other)
        {
            int c = m_x.CompareTo(other.m_x);
            if (c != 0) return c;
            c = m_y.CompareTo(other.m_y);
            return c != 0 ? c : m_z.CompareTo(other.m_z);
        }

        public static bool operator <(Vector3d left, Vector3d right) => left.CompareTo(right) < 0;
        public static bool operator <=(Vector3d left, Vector3d right) => left.CompareTo(right) <= 0;
        public static bool operator >(Vector3d left, Vector3d right) => left.CompareTo(right) > 0;
        public static bool operator >=(Vector3d left, Vector3d right) => left.CompareTo(right) >= 0;
        public override string ToString() => $"{m_x},{m_y},{m_z}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)},{m_z.ToString(format, formatProvider)}";

        #region SIMD 批量运算

        /// <summary>
        /// 批量向量加法（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量分别进行向量化加法。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void AddBatch(ReadOnlySpan<Vector3d> a, ReadOnlySpan<Vector3d> b, Span<Vector3d> result)
        {
            int count = Math.Min(Math.Min(a.Length, b.Length), result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> ax = stackalloc double[vectorSize];
                Span<double> ay = stackalloc double[vectorSize];
                Span<double> az = stackalloc double[vectorSize];
                Span<double> bx = stackalloc double[vectorSize];
                Span<double> by = stackalloc double[vectorSize];
                Span<double> bz = stackalloc double[vectorSize];

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        ax[j] = a[i + j].X; ay[j] = a[i + j].Y; az[j] = a[i + j].Z;
                        bx[j] = b[i + j].X; by[j] = b[i + j].Y; bz[j] = b[i + j].Z;
                    }

                    // SIMD批量加法：对X/Y/Z三个分量分别进行向量化运算
                    var vx = new System.Numerics.Vector<double>(ax) + new System.Numerics.Vector<double>(bx);
                    var vy = new System.Numerics.Vector<double>(ay) + new System.Numerics.Vector<double>(by);
                    var vz = new System.Numerics.Vector<double>(az) + new System.Numerics.Vector<double>(bz);

                    // 写回结果
                    for (int j = 0; j < vectorSize; j++)
                    {
                        result[i + j] = new Vector3d(vx[j], vy[j], vz[j]);
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = new Vector3d(a[i].X + b[i].X, a[i].Y + b[i].Y, a[i].Z + b[i].Z);
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = new Vector3d(a[i].X + b[i].X, a[i].Y + b[i].Y, a[i].Z + b[i].Z);
                }
            }
        }

        /// <summary>
        /// 批量向量缩放（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量分别进行向量化缩放。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void ScaleBatch(ReadOnlySpan<Vector3d> vectors, double scalar, Span<Vector3d> result)
        {
            int count = Math.Min(vectors.Length, result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> vx = stackalloc double[vectorSize];
                Span<double> vy = stackalloc double[vectorSize];
                Span<double> vz = stackalloc double[vectorSize];

                var vScalar = new System.Numerics.Vector<double>(scalar);

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        vx[j] = vectors[i + j].X;
                        vy[j] = vectors[i + j].Y;
                        vz[j] = vectors[i + j].Z;
                    }

                    // SIMD批量缩放
                    var rx = new System.Numerics.Vector<double>(vx) * vScalar;
                    var ry = new System.Numerics.Vector<double>(vy) * vScalar;
                    var rz = new System.Numerics.Vector<double>(vz) * vScalar;

                    // 写回结果
                    for (int j = 0; j < vectorSize; j++)
                    {
                        result[i + j] = new Vector3d(rx[j], ry[j], rz[j]);
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = new Vector3d(vectors[i].X * scalar, vectors[i].Y * scalar, vectors[i].Z * scalar);
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = new Vector3d(vectors[i].X * scalar, vectors[i].Y * scalar, vectors[i].Z * scalar);
                }
            }
        }

        /// <summary>
        /// 批量点积计算（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量分别相乘后求和。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void DotProductBatch(ReadOnlySpan<Vector3d> a, ReadOnlySpan<Vector3d> b, Span<double> result)
        {
            int count = Math.Min(Math.Min(a.Length, b.Length), result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> ax = stackalloc double[vectorSize];
                Span<double> ay = stackalloc double[vectorSize];
                Span<double> az = stackalloc double[vectorSize];
                Span<double> bx = stackalloc double[vectorSize];
                Span<double> by = stackalloc double[vectorSize];
                Span<double> bz = stackalloc double[vectorSize];

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        ax[j] = a[i + j].X; ay[j] = a[i + j].Y; az[j] = a[i + j].Z;
                        bx[j] = b[i + j].X; by[j] = b[i + j].Y; bz[j] = b[i + j].Z;
                    }

                    // SIMD批量点积：Xa*Xb + Ya*Yb + Za*Zb
                    var dot = new System.Numerics.Vector<double>(ax) * new System.Numerics.Vector<double>(bx)
                            + new System.Numerics.Vector<double>(ay) * new System.Numerics.Vector<double>(by)
                            + new System.Numerics.Vector<double>(az) * new System.Numerics.Vector<double>(bz);

                    // 写回结果
                    for (int j = 0; j < vectorSize; j++)
                    {
                        result[i + j] = dot[j];
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = a[i].X * b[i].X + a[i].Y * b[i].Y + a[i].Z * b[i].Z;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = a[i].X * b[i].X + a[i].Y * b[i].Y + a[i].Z * b[i].Z;
                }
            }
        }

        /// <summary>
        /// 批量叉积计算（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量分别进行向量化叉积运算。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void CrossProductBatch(ReadOnlySpan<Vector3d> a, ReadOnlySpan<Vector3d> b, Span<Vector3d> result)
        {
            int count = Math.Min(Math.Min(a.Length, b.Length), result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> ax = stackalloc double[vectorSize];
                Span<double> ay = stackalloc double[vectorSize];
                Span<double> az = stackalloc double[vectorSize];
                Span<double> bx = stackalloc double[vectorSize];
                Span<double> by = stackalloc double[vectorSize];
                Span<double> bz = stackalloc double[vectorSize];

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        ax[j] = a[i + j].X; ay[j] = a[i + j].Y; az[j] = a[i + j].Z;
                        bx[j] = b[i + j].X; by[j] = b[i + j].Y; bz[j] = b[i + j].Z;
                    }

                    var vax = new System.Numerics.Vector<double>(ax);
                    var vay = new System.Numerics.Vector<double>(ay);
                    var vaz = new System.Numerics.Vector<double>(az);
                    var vbx = new System.Numerics.Vector<double>(bx);
                    var vby = new System.Numerics.Vector<double>(by);
                    var vbz = new System.Numerics.Vector<double>(bz);

                    // SIMD批量叉积：X = ay*bz - az*by, Y = az*bx - ax*bz, Z = ax*by - ay*bx
                    var rx = vay * vbz - vaz * vby;
                    var ry = vaz * vbx - vax * vbz;
                    var rz = vax * vby - vay * vbx;

                    // 写回结果
                    for (int j = 0; j < vectorSize; j++)
                    {
                        result[i + j] = new Vector3d(rx[j], ry[j], rz[j]);
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = new Vector3d(
                        a[i].Y * b[i].Z - a[i].Z * b[i].Y,
                        a[i].Z * b[i].X - a[i].X * b[i].Z,
                        a[i].X * b[i].Y - a[i].Y * b[i].X);
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = new Vector3d(
                        a[i].Y * b[i].Z - a[i].Z * b[i].Y,
                        a[i].Z * b[i].X - a[i].X * b[i].Z,
                        a[i].X * b[i].Y - a[i].Y * b[i].X);
                }
            }
        }

        /// <summary>
        /// 批量长度计算（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量进行向量化长度计算。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void LengthBatch(ReadOnlySpan<Vector3d> vectors, Span<double> result)
        {
            int count = Math.Min(vectors.Length, result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> vx = stackalloc double[vectorSize];
                Span<double> vy = stackalloc double[vectorSize];
                Span<double> vz = stackalloc double[vectorSize];

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        vx[j] = vectors[i + j].X;
                        vy[j] = vectors[i + j].Y;
                        vz[j] = vectors[i + j].Z;
                    }

                    var svx = new System.Numerics.Vector<double>(vx);
                    var svy = new System.Numerics.Vector<double>(vy);
                    var svz = new System.Numerics.Vector<double>(vz);

                    // SIMD批量长度：sqrt(X*X + Y*Y + Z*Z)
                    var lenSq = svx * svx + svy * svy + svz * svz;
                    var len = System.Numerics.Vector.SquareRoot(lenSq);

                    // 写回结果
                    for (int j = 0; j < vectorSize; j++)
                    {
                        result[i + j] = len[j];
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = vectors[i].Length;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = vectors[i].Length;
                }
            }
        }

        /// <summary>
        /// 批量归一化（SIMD加速）
        /// 使用Vector&lt;double&gt;对X/Y/Z分量进行向量化归一化。
        /// SoA临时缓冲区在方法入口一次性分配，循环中复用，避免重复分配开销。
        /// </summary>
        public static void NormalizeBatch(ReadOnlySpan<Vector3d> vectors, Span<Vector3d> result)
        {
            int count = Math.Min(vectors.Length, result.Length);

            if (System.Numerics.Vector.IsHardwareAccelerated && count >= System.Numerics.Vector<double>.Count)
            {
                int vectorSize = System.Numerics.Vector<double>.Count;
                int simdCount = count - (count % vectorSize);

                // SoA临时缓冲区，方法入口一次性分配，循环中复用
                Span<double> vx = stackalloc double[vectorSize];
                Span<double> vy = stackalloc double[vectorSize];
                Span<double> vz = stackalloc double[vectorSize];

                int i = 0;
                for (; i < simdCount; i += vectorSize)
                {
                    // 从AoS布局提取到SoA临时缓冲区
                    for (int j = 0; j < vectorSize; j++)
                    {
                        vx[j] = vectors[i + j].X;
                        vy[j] = vectors[i + j].Y;
                        vz[j] = vectors[i + j].Z;
                    }

                    var svx = new System.Numerics.Vector<double>(vx);
                    var svy = new System.Numerics.Vector<double>(vy);
                    var svz = new System.Numerics.Vector<double>(vz);

                    // SIMD批量归一化：计算长度平方、长度、逆长度，然后乘以各分量
                    var lenSq = svx * svx + svy * svy + svz * svz;
                    var len = System.Numerics.Vector.SquareRoot(lenSq);
                    // 零长度向量设为Unset，与Unitize行为一致
                    var invLen = System.Numerics.Vector.ConditionalSelect(
                        System.Numerics.Vector.Equals(len, System.Numerics.Vector<double>.Zero),
                        System.Numerics.Vector<double>.Zero,
                        System.Numerics.Vector<double>.One / len);

                    // 标记零长度向量的位置
                    var isZeroLen = System.Numerics.Vector.Equals(len, System.Numerics.Vector<double>.Zero);

                    var rx = svx * invLen;
                    var ry = svy * invLen;
                    var rz = svz * invLen;

                    // 写回结果，零长度向量设为Unset
                    for (int j = 0; j < vectorSize; j++)
                    {
                        if (isZeroLen[j] != 0)
                            result[i + j] = Vector3d.Unset;
                        else
                            result[i + j] = new Vector3d(rx[j], ry[j], rz[j]);
                    }
                }

                // 标量处理剩余元素
                for (; i < count; i++)
                {
                    result[i] = vectors[i].Normalized;
                }
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    result[i] = vectors[i].Normalized;
                }
            }
        }

        #endregion
    }
}
