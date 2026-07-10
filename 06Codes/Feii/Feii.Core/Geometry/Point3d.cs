using System.Diagnostics;
using System.Runtime.InteropServices;
using Feii.Core.Geometry.Spatial;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 三维点（双精度）
    /// 对标 Rhino.Geometry.Point3d
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 24)]
    [DebuggerDisplay("({X}, {Y}, {Z})")]
    public struct Point3d : IEquatable<Point3d>, IComparable<Point3d>, IFormattable, IEpsilonComparable<Point3d>
    {
        internal double m_x;
        internal double m_y;
        internal double m_z;

        /// <summary>坐标原点</summary>
        public static Point3d Origin => new(0.0, 0.0, 0.0);

        /// <summary>未设置的无效点</summary>
        public static Point3d Unset => new(GeometryMath.UnsetValue, GeometryMath.UnsetValue, GeometryMath.UnsetValue);

        /// <summary>X坐标</summary>
        public double X { get => m_x; set => m_x = value; }

        /// <summary>Y坐标</summary>
        public double Y { get => m_y; set => m_y = value; }

        /// <summary>Z坐标</summary>
        public double Z { get => m_z; set => m_z = value; }

        /// <summary>按索引访问坐标分量（0=X, 1=Y, 2=Z）</summary>
        public double this[int index]
        {
            get => index switch { 0 => m_x, 1 => m_y, 2 => m_z, _ => throw new ArgumentOutOfRangeException(nameof(index)) };
            set { switch (index) { case 0: m_x = value; break; case 1: m_y = value; break; case 2: m_z = value; break; default: throw new ArgumentOutOfRangeException(nameof(index)); } }
        }

        /// <summary>判断点坐标是否有效（非NaN、非无穷、非UnsetValue）</summary>
        public bool IsValid => GeometryMath.IsValidDouble(m_x) && GeometryMath.IsValidDouble(m_y) && GeometryMath.IsValidDouble(m_z);

        /// <summary>坐标绝对值的最小值</summary>
        public double MinimumCoordinate => Math.Min(Math.Abs(m_x), Math.Min(Math.Abs(m_y), Math.Abs(m_z)));

        /// <summary>坐标绝对值的最大值</summary>
        public double MaximumCoordinate => Math.Max(Math.Abs(m_x), Math.Max(Math.Abs(m_y), Math.Abs(m_z)));

        /// <summary>从x、y、z坐标构造三维点</summary>
        public Point3d(double x, double y, double z) { m_x = x; m_y = y; m_z = z; }

        /// <summary>
        /// 创建坐标值经过验证的Point3d
        /// 将NaN替换为0，将无穷大钳制到有效范围
        /// </summary>
        public static Point3d CreateValidated(double x, double y, double z)
        {
            return new Point3d(
                GeometryMath.ClampCoordinate(x),
                GeometryMath.ClampCoordinate(y),
                GeometryMath.ClampCoordinate(z));
        }

        /// <summary>从三维向量构造三维点</summary>
        public Point3d(Vector3d vector) { m_x = vector.m_x; m_y = vector.m_y; m_z = vector.m_z; }

        /// <summary>从单精度三维点构造双精度三维点</summary>
        public Point3d(Point3f point) { m_x = point.m_x; m_y = point.m_y; m_z = point.m_z; }

        /// <summary>从四维齐次坐标点构造三维点（透视除法）</summary>
        public Point3d(Point4d point)
        {
            if (point.W == 0.0)
            {
                this = Unset;
            }
            else
            {
                double w = 1.0 / point.W;
                m_x = point.X * w; m_y = point.Y * w; m_z = point.Z * w;
            }
        }

        public static Point3d operator +(Point3d a, Point3d b) => new(a.m_x + b.m_x, a.m_y + b.m_y, a.m_z + b.m_z);
        public static Point3d operator +(Point3d point, Vector3d vector) => new(point.m_x + vector.m_x, point.m_y + vector.m_y, point.m_z + vector.m_z);
        public static Point3d operator +(Vector3d vector, Point3d point) => new(point.m_x + vector.m_x, point.m_y + vector.m_y, point.m_z + vector.m_z);
        public static Vector3d operator -(Point3d a, Point3d b) => new(a.m_x - b.m_x, a.m_y - b.m_y, a.m_z - b.m_z);
        public static Point3d operator -(Point3d point, Vector3d vector) => new(point.m_x - vector.m_x, point.m_y - vector.m_y, point.m_z - vector.m_z);
        public static Point3d operator -(Point3d point) => new(-point.m_x, -point.m_y, -point.m_z);
        public static Point3d operator *(Point3d point, double t) => new(point.m_x * t, point.m_y * t, point.m_z * t);
        public static Point3d operator *(double t, Point3d point) => new(point.m_x * t, point.m_y * t, point.m_z * t);
        public static Point3d operator /(Point3d point, double t) => new(point.m_x / t, point.m_y / t, point.m_z / t);
        public static bool operator ==(Point3d a, Point3d b) => a.m_x == b.m_x && a.m_y == b.m_y && a.m_z == b.m_z;
        public static bool operator !=(Point3d a, Point3d b) => !(a == b);

        /// <summary>从Point3f隐式转换为Point3d</summary>
        public static implicit operator Point3d(Point3f point) => new(point);

        /// <summary>从Point3d显式转换为Vector3d</summary>
        public static explicit operator Vector3d(Point3d point) => new(point);

        /// <summary>从Vector3d显式转换为Point3d</summary>
        public static explicit operator Point3d(Vector3d vector) => new(vector);

        /// <summary>从Point3d隐式转换为ControlPoint</summary>
        public static implicit operator ControlPoint(Point3d pt) => new(pt);

        /// <summary>
        /// 计算到目标点的欧几里得距离
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离值，无效点返回0</returns>
        public double DistanceTo(Point3d other) =>
            GeometryMath.Hypot(other.m_x - m_x, other.m_y - m_y, other.m_z - m_z);

        /// <summary>
        /// 计算到目标点的距离平方
        /// </summary>
        /// <param name="other">目标点</param>
        /// <returns>距离平方值，无效点返回0</returns>
        public double DistanceToSquared(Point3d other)
        {
            if (!IsValid || !other.IsValid) return 0.0;
            double dx = other.m_x - m_x, dy = other.m_y - m_y, dz = other.m_z - m_z;
            return dx * dx + dy * dy + dz * dz;
        }

        /// <summary>
        /// 使用4×4变换矩阵变换此点
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        public void Transform(Transform xform)
        {
            double w = xform[3, 0] * m_x + xform[3, 1] * m_y + xform[3, 2] * m_z + xform[3, 3];
            if (w != 0.0) w = 1.0 / w;
            double x = w * (xform[0, 0] * m_x + xform[0, 1] * m_y + xform[0, 2] * m_z + xform[0, 3]);
            double y = w * (xform[1, 0] * m_x + xform[1, 1] * m_y + xform[1, 2] * m_z + xform[1, 3]);
            double z = w * (xform[2, 0] * m_x + xform[2, 1] * m_y + xform[2, 2] * m_z + xform[2, 3]);
            m_x = x; m_y = y; m_z = z;
        }

        /// <summary>
        /// 在两点之间线性插值
        /// </summary>
        /// <param name="pA">起点</param>
        /// <param name="pB">终点</param>
        /// <param name="t">插值参数（0=起点，1=终点）</param>
        public void Interpolate(Point3d pA, Point3d pB, double t)
        {
            m_x = pA.m_x + t * (pB.m_x - pA.m_x);
            m_y = pA.m_y + t * (pB.m_y - pA.m_y);
            m_z = pA.m_z + t * (pB.m_z - pA.m_z);
        }

        /// <summary>
        /// 计算多点重心
        /// </summary>
        /// <param name="points">点集</param>
        /// <returns>重心点</returns>
        public static Point3d BaryCenter(ReadOnlySpan<Point3d> points)
        {
            if (points.Length == 0) return Unset;
            double sx = 0, sy = 0, sz = 0;
            for (int i = 0; i < points.Length; i++)
            {
                sx += points[i].m_x; sy += points[i].m_y; sz += points[i].m_z;
            }
            double inv = 1.0 / points.Length;
            return new Point3d(sx * inv, sy * inv, sz * inv);
        }

        /// <summary>
        /// 计算带权重心
        /// </summary>
        /// <param name="points">点集</param>
        /// <param name="weights">权重（与点集等长）</param>
        /// <returns>带权重心</returns>
        public static Point3d BaryCenter(ReadOnlySpan<Point3d> points, ReadOnlySpan<double> weights)
        {
            if (points.Length == 0 || points.Length != weights.Length) return Unset;
            double sx = 0, sy = 0, sz = 0, sw = 0;
            for (int i = 0; i < points.Length; i++)
            {
                double w = weights[i];
                sx += points[i].m_x * w; sy += points[i].m_y * w; sz += points[i].m_z * w;
                sw += w;
            }
            if (Math.Abs(sw) < GeometryMath.Epsilon) return Unset;
            double inv = 1.0 / sw;
            return new Point3d(sx * inv, sy * inv, sz * inv);
        }

        /// <summary>
        /// 去除点数组中的重复点（空间哈希O(n)算法）
        /// 将不重复的点移到数组前面，返回不重复点数
        /// </summary>
        /// <param name="points">点数组（会被原地修改）</param>
        /// <param name="tolerance">容差距离</param>
        /// <returns>不重复的点数</returns>
        public static int CullDuplicates(Point3d[] points, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Length <= 1) return points.Length;

            // 小数据量直接使用暴力算法，避免HashGrid3d构造开销
            if (points.Length < 64)
                return CullDuplicatesBruteForce(points, tolerance);

            // 空间哈希去重：网格单元大小=容差，保证同一单元及相邻27个单元覆盖所有可能重复
            var grid = new HashGrid3d<int>(tolerance);
            int count = 0;

            for (int i = 0; i < points.Length; i++)
            {
                // 检查容差半径内是否已有保留点
                if (!grid.HasNearby(points[i], tolerance))
                {
                    points[count] = points[i];
                    grid.Insert(points[i], count);
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// 暴力去重算法（O(n²)），仅用于小数据量场景
        /// </summary>
        private static int CullDuplicatesBruteForce(Point3d[] points, double tolerance)
        {
            double tolSq = tolerance * tolerance;
            int count = 1;

            for (int i = 1; i < points.Length; i++)
            {
                bool isDuplicate = false;
                for (int j = 0; j < count; j++)
                {
                    double dx = points[i].m_x - points[j].m_x;
                    double dy = points[i].m_y - points[j].m_y;
                    double dz = points[i].m_z - points[j].m_z;
                    if (dx * dx + dy * dy + dz * dz <= tolSq)
                    {
                        isDuplicate = true;
                        break;
                    }
                }

                if (!isDuplicate)
                {
                    points[count] = points[i];
                    count++;
                }
            }

            return count;
        }

        /// <summary>
        /// 将此点投影到指定平面上
        /// </summary>
        /// <param name="plane">目标平面</param>
        /// <returns>平面上最近的点</returns>
        public readonly Point3d ProjectTo(Plane plane) => plane.ClosestPointTo(this);

        /// <summary>
        /// 返回各分量取最小的点
        /// </summary>
        /// <param name="points">点集</param>
        /// <returns>各分量最小的点</returns>
        public static Point3d Min(params Point3d[] points)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Length == 0) return Unset;

            double minX = points[0].m_x, minY = points[0].m_y, minZ = points[0].m_z;
            for (int i = 1; i < points.Length; i++)
            {
                if (points[i].m_x < minX) minX = points[i].m_x;
                if (points[i].m_y < minY) minY = points[i].m_y;
                if (points[i].m_z < minZ) minZ = points[i].m_z;
            }
            return new Point3d(minX, minY, minZ);
        }

        /// <summary>
        /// 返回各分量取最大的点
        /// </summary>
        /// <param name="points">点集</param>
        /// <returns>各分量最大的点</returns>
        public static Point3d Max(params Point3d[] points)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Length == 0) return Unset;

            double maxX = points[0].m_x, maxY = points[0].m_y, maxZ = points[0].m_z;
            for (int i = 1; i < points.Length; i++)
            {
                if (points[i].m_x > maxX) maxX = points[i].m_x;
                if (points[i].m_y > maxY) maxY = points[i].m_y;
                if (points[i].m_z > maxZ) maxZ = points[i].m_z;
            }
            return new Point3d(maxX, maxY, maxZ);
        }

        /// <summary>
        /// 判断两个点是否在给定容差范围内相等
        /// </summary>
        /// <param name="other">比较点</param>
        /// <param name="epsilon">容差</param>
        /// <returns>是否在容差范围内相等</returns>
        public bool EpsilonEquals(Point3d other, double epsilon) =>
            Math.Abs(m_x - other.m_x) <= epsilon && Math.Abs(m_y - other.m_y) <= epsilon && Math.Abs(m_z - other.m_z) <= epsilon;

        public bool Equals(Point3d other) => this == other;
        public override bool Equals(object? obj) => obj is Point3d p && this == p;
        public override int GetHashCode() => HashCode.Combine(m_x, m_y, m_z);
        public int CompareTo(Point3d other) { int c = m_x.CompareTo(other.m_x); if (c != 0) return c; c = m_y.CompareTo(other.m_y); return c != 0 ? c : m_z.CompareTo(other.m_z); }

        public static bool operator <(Point3d left, Point3d right) => left.CompareTo(right) < 0;
        public static bool operator <=(Point3d left, Point3d right) => left.CompareTo(right) <= 0;
        public static bool operator >(Point3d left, Point3d right) => left.CompareTo(right) > 0;
        public static bool operator >=(Point3d left, Point3d right) => left.CompareTo(right) >= 0;
        public override string ToString() => $"{m_x},{m_y},{m_z}";
        public string ToString(string? format, IFormatProvider? formatProvider) =>
            $"{m_x.ToString(format, formatProvider)},{m_y.ToString(format, formatProvider)},{m_z.ToString(format, formatProvider)}";

        /// <summary>
        /// 镜像变换（关于平面的镜像）
        /// </summary>
        public Point3d Mirror(Plane plane)
        {
            double dist = plane.DistanceTo(this);
            return this - 2.0 * dist * plane.ZAxis;
        }

        /// <summary>
        /// 缩放变换（关于原点的缩放）
        /// </summary>
        public Point3d Scale(double factor) => new(m_x * factor, m_y * factor, m_z * factor);
    }
}
