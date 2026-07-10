using System;
using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 3x3二维变换矩阵
    /// 使用行主序存储，m_ij 表示第i行第j列
    /// 用于二维空间中的平移、旋转、缩放等仿射变换
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 72)]
    public struct Transform2d : IEquatable<Transform2d>
    {
        private double m_00, m_01, m_02;
        private double m_10, m_11, m_12;
        private double m_20, m_21, m_22;

        /// <summary>单位矩阵</summary>
        public static Transform2d Identity => new() { m_00 = 1, m_11 = 1, m_22 = 1 };

        /// <summary>
        /// 矩阵索引器（第row行第column列）
        /// </summary>
        /// <param name="row">行索引（0-2）</param>
        /// <param name="column">列索引（0-2）</param>
        public double this[int row, int column]
        {
            get => (row, column) switch
            {
                (0, 0) => m_00, (0, 1) => m_01, (0, 2) => m_02,
                (1, 0) => m_10, (1, 1) => m_11, (1, 2) => m_12,
                (2, 0) => m_20, (2, 1) => m_21, (2, 2) => m_22,
                _ => throw new ArgumentOutOfRangeException(nameof(row))
            };
            set
            {
                switch ((row, column))
                {
                    case (0, 0): m_00 = value; break; case (0, 1): m_01 = value; break; case (0, 2): m_02 = value; break;
                    case (1, 0): m_10 = value; break; case (1, 1): m_11 = value; break; case (1, 2): m_12 = value; break;
                    case (2, 0): m_20 = value; break; case (2, 1): m_21 = value; break; case (2, 2): m_22 = value; break;
                    default: throw new ArgumentOutOfRangeException(nameof(row));
                }
            }
        }

        /// <summary>矩阵是否有效（所有元素均为有效双精度值）</summary>
        public bool IsValid =>
            GeometryMath.IsValidDouble(m_00) && GeometryMath.IsValidDouble(m_01) && GeometryMath.IsValidDouble(m_02) &&
            GeometryMath.IsValidDouble(m_10) && GeometryMath.IsValidDouble(m_11) && GeometryMath.IsValidDouble(m_12) &&
            GeometryMath.IsValidDouble(m_20) && GeometryMath.IsValidDouble(m_21) && GeometryMath.IsValidDouble(m_22);

        /// <summary>是否为单位矩阵</summary>
        public bool IsIdentity => this == Identity;

        /// <summary>
        /// 创建平移变换
        /// </summary>
        /// <param name="dx">X方向平移量</param>
        /// <param name="dy">Y方向平移量</param>
        public static Transform2d Translation(double dx, double dy)
        {
            var t = Identity;
            t.m_02 = dx; t.m_12 = dy;
            return t;
        }

        /// <summary>
        /// 创建缩放变换
        /// </summary>
        /// <param name="scaleX">X方向缩放因子</param>
        /// <param name="scaleY">Y方向缩放因子</param>
        public static Transform2d Scale(double scaleX, double scaleY)
        {
            var t = Identity;
            t.m_00 = scaleX; t.m_11 = scaleY;
            return t;
        }

        /// <summary>
        /// 创建均匀缩放变换
        /// </summary>
        /// <param name="factor">缩放因子</param>
        public static Transform2d Scale(double factor) => Scale(factor, factor);

        /// <summary>
        /// 创建旋转变换
        /// </summary>
        /// <param name="angleRadians">旋转角度（弧度）</param>
        public static Transform2d Rotation(double angleRadians)
        {
            double c = Math.Cos(angleRadians), s = Math.Sin(angleRadians);
            var t = Identity;
            t.m_00 = c; t.m_01 = -s;
            t.m_10 = s; t.m_11 = c;
            return t;
        }

        /// <summary>
        /// 矩阵乘法
        /// </summary>
        public static Transform2d operator *(Transform2d a, Transform2d b)
        {
            var r = new Transform2d();
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < 3; k++) sum += a[i, k] * b[k, j];
                    r[i, j] = sum;
                }
            return r;
        }

        /// <summary>
        /// 应用变换到二维坐标（Point2d/Vector2d的Transform方法调用此方法）
        /// </summary>
        /// <param name="x">X坐标</param>
        /// <param name="y">Y坐标</param>
        /// <returns>变换后的坐标元组</returns>
        public (double x, double y) Apply(double x, double y)
        {
            double rx = m_00 * x + m_01 * y + m_02;
            double ry = m_10 * x + m_11 * y + m_12;
            return (rx, ry);
        }

        /// <summary>
        /// 计算行列式
        /// </summary>
        /// <returns>行列式值</returns>
        public double Determinant()
        {
            return m_00 * (m_11 * m_22 - m_12 * m_21)
                 - m_01 * (m_10 * m_22 - m_12 * m_20)
                 + m_02 * (m_10 * m_21 - m_11 * m_20);
        }

        /// <summary>
        /// 转置矩阵
        /// </summary>
        /// <returns>转置后的新矩阵</returns>
        public Transform2d Transpose()
        {
            var t = new Transform2d();
            t.m_00 = m_00; t.m_01 = m_10; t.m_02 = m_20;
            t.m_10 = m_01; t.m_11 = m_11; t.m_12 = m_21;
            t.m_20 = m_02; t.m_21 = m_12; t.m_22 = m_22;
            return t;
        }

        /// <summary>
        /// 逆矩阵属性
        /// </summary>
        public Transform2d Inverse
        {
            get
            {
                return TryGetInverse(out Transform2d inv) ? inv : Identity;
            }
        }

        /// <summary>
        /// 尝试计算逆矩阵
        /// </summary>
        /// <param name="inverse">输出的逆矩阵</param>
        /// <returns>是否可逆</returns>
        public bool TryGetInverse(out Transform2d inverse)
        {
            double det = Determinant();
            if (Math.Abs(det) < GeometryMath.Epsilon)
            {
                inverse = Identity;
                return false;
            }
            double invDet = 1.0 / det;
            inverse = new Transform2d();
            inverse.m_00 = (m_11 * m_22 - m_12 * m_21) * invDet;
            inverse.m_01 = (m_02 * m_21 - m_01 * m_22) * invDet;
            inverse.m_02 = (m_01 * m_12 - m_02 * m_11) * invDet;
            inverse.m_10 = (m_12 * m_20 - m_10 * m_22) * invDet;
            inverse.m_11 = (m_00 * m_22 - m_02 * m_20) * invDet;
            inverse.m_12 = (m_02 * m_10 - m_00 * m_12) * invDet;
            inverse.m_20 = (m_10 * m_21 - m_11 * m_20) * invDet;
            inverse.m_21 = (m_01 * m_20 - m_00 * m_21) * invDet;
            inverse.m_22 = (m_00 * m_11 - m_01 * m_10) * invDet;
            return true;
        }

        /// <summary>
        /// 创建镜像变换（沿指定轴方向）
        /// </summary>
        /// <param name="axis">镜像轴方向（会被单位化）</param>
        /// <returns>镜像变换矩阵</returns>
        public static Transform2d Mirror(Vector2d axis)
        {
            var ua = axis.Normalized;
            if (!ua.IsValid) return Identity;
            double xx = ua.X * ua.X;
            double yy = ua.Y * ua.Y;
            double xy = 2.0 * ua.X * ua.Y;
            var t = new Transform2d();
            t.m_00 = 2.0 * xx - 1.0; t.m_01 = xy;
            t.m_10 = xy;              t.m_11 = 2.0 * yy - 1.0;
            t.m_22 = 1.0;
            return t;
        }

        public static bool operator ==(Transform2d a, Transform2d b) =>
            a.m_00 == b.m_00 && a.m_01 == b.m_01 && a.m_02 == b.m_02 &&
            a.m_10 == b.m_10 && a.m_11 == b.m_11 && a.m_12 == b.m_12 &&
            a.m_20 == b.m_20 && a.m_21 == b.m_21 && a.m_22 == b.m_22;

        public static bool operator !=(Transform2d a, Transform2d b) => !(a == b);

        /// <summary>变换二维点</summary>
        public static Point2d operator *(Transform2d t, Point2d p)
        {
            double x = t.m_00 * p.X + t.m_01 * p.Y + t.m_02;
            double y = t.m_10 * p.X + t.m_11 * p.Y + t.m_12;
            return new Point2d(x, y);
        }

        /// <summary>变换二维向量（不受平移影响）</summary>
        public static Vector2d operator *(Transform2d t, Vector2d v)
        {
            double x = t.m_00 * v.X + t.m_01 * v.Y;
            double y = t.m_10 * v.X + t.m_11 * v.Y;
            return new Vector2d(x, y);
        }

        public bool Equals(Transform2d other) => this == other;
        public override bool Equals(object? obj) => obj is Transform2d t && this == t;
        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(m_00); hash.Add(m_01); hash.Add(m_02);
            hash.Add(m_10); hash.Add(m_11); hash.Add(m_12);
            hash.Add(m_20); hash.Add(m_21); hash.Add(m_22);
            return hash.ToHashCode();
        }
        public override string ToString() => $"Transform2d([{m_00},{m_01},{m_02}],[{m_10},{m_11},{m_12}],[{m_20},{m_21},{m_22}])";
    }
}
