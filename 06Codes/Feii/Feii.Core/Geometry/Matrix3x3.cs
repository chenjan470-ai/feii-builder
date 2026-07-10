using System.Runtime.InteropServices;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 3×3矩阵（双精度）
    /// 对标 OCCT gp_Mat / geometry4Sharp Matrix3f
    /// 用于法线变换、惯性张量、2D线性变换等场景
    /// 行主序存储，M[i][j] 表示第i行第j列
    /// </summary>
    [StructLayout(LayoutKind.Sequential, Pack = 8, Size = 72)]
    public struct Matrix3x3 : IEquatable<Matrix3x3>, Numerics.IMatrix
    {
        private double m_00, m_01, m_02;
        private double m_10, m_11, m_12;
        private double m_20, m_21, m_22;

        /// <summary>单位矩阵</summary>
        public static Matrix3x3 Identity => new() { m_00 = 1, m_11 = 1, m_22 = 1 };

        /// <summary>零矩阵</summary>
        public static Matrix3x3 Zero => default;

        /// <summary>未设置值</summary>
        public static Matrix3x3 Unset => new() { m_00 = GeometryMath.UnsetValue };

        /// <summary>
        /// 按行列索引访问矩阵元素
        /// </summary>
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

        /// <summary>矩阵是否有效</summary>
        public bool IsValid =>
            GeometryMath.IsValidDouble(m_00) && GeometryMath.IsValidDouble(m_01) && GeometryMath.IsValidDouble(m_02) &&
            GeometryMath.IsValidDouble(m_10) && GeometryMath.IsValidDouble(m_11) && GeometryMath.IsValidDouble(m_12) &&
            GeometryMath.IsValidDouble(m_20) && GeometryMath.IsValidDouble(m_21) && GeometryMath.IsValidDouble(m_22);

        /// <summary>是否为单位矩阵（容差比较）</summary>
        public bool IsIdentity =>
            Math.Abs(m_00 - 1.0) < Precision.Confusion && Math.Abs(m_01) < Precision.Confusion && Math.Abs(m_02) < Precision.Confusion &&
            Math.Abs(m_10) < Precision.Confusion && Math.Abs(m_11 - 1.0) < Precision.Confusion && Math.Abs(m_12) < Precision.Confusion &&
            Math.Abs(m_20) < Precision.Confusion && Math.Abs(m_21) < Precision.Confusion && Math.Abs(m_22 - 1.0) < Precision.Confusion;

        /// <summary>是否为对称矩阵</summary>
        public bool IsSymmetric =>
            Math.Abs(m_01 - m_10) < Precision.Confusion &&
            Math.Abs(m_02 - m_20) < Precision.Confusion &&
            Math.Abs(m_12 - m_21) < Precision.Confusion;

        /// <summary>行列式</summary>
        public double Determinant =>
            m_00 * (m_11 * m_22 - m_12 * m_21) -
            m_01 * (m_10 * m_22 - m_12 * m_20) +
            m_02 * (m_10 * m_21 - m_11 * m_20);

        /// <summary>迹（对角线元素之和）</summary>
        public double Trace => m_00 + m_11 + m_22;

        /// <summary>从9个元素构造矩阵（行主序）</summary>
        public Matrix3x3(double m00, double m01, double m02,
                         double m10, double m11, double m12,
                         double m20, double m21, double m22)
        {
            m_00 = m00; m_01 = m01; m_02 = m02;
            m_10 = m10; m_11 = m11; m_12 = m12;
            m_20 = m20; m_21 = m21; m_22 = m22;
        }

        /// <summary>从行向量构造矩阵</summary>
        public Matrix3x3(Vector3d row0, Vector3d row1, Vector3d row2)
        {
            m_00 = row0.X; m_01 = row0.Y; m_02 = row0.Z;
            m_10 = row1.X; m_11 = row1.Y; m_12 = row1.Z;
            m_20 = row2.X; m_21 = row2.Y; m_22 = row2.Z;
        }

        /// <summary>从Transform提取3×3子矩阵</summary>
        public static Matrix3x3 FromTransform(Transform t) => new(
            t[0, 0], t[0, 1], t[0, 2],
            t[1, 0], t[1, 1], t[1, 2],
            t[2, 0], t[2, 1], t[2, 2]);

        /// <summary>创建对角矩阵</summary>
        public static Matrix3x3 Diagonal(double d0, double d1, double d2) => new(
            d0, 0, 0,
            0, d1, 0,
            0, 0, d2);

        /// <summary>创建缩放矩阵</summary>
        public static Matrix3x3 Scale(double s) => Diagonal(s, s, s);

        /// <summary>
        /// 创建绕指定轴旋转的矩阵（Rodrigues公式）
        /// </summary>
        public static Matrix3x3 Rotation(double angleRadians, Vector3d axis)
        {
            var ua = axis.Normalized;
            if (!ua.IsValid) return Identity;
            double c = Math.Cos(angleRadians), s = Math.Sin(angleRadians), t = 1.0 - c;
            double x = ua.X, y = ua.Y, z = ua.Z;
            return new Matrix3x3(
                t * x * x + c,     t * x * y - s * z, t * x * z + s * y,
                t * x * y + s * z, t * y * y + c,     t * y * z - s * x,
                t * x * z - s * y, t * y * z + s * x, t * z * z + c);
        }

        /// <summary>矩阵乘法</summary>
        public static Matrix3x3 operator *(Matrix3x3 a, Matrix3x3 b) => new(
            a.m_00 * b.m_00 + a.m_01 * b.m_10 + a.m_02 * b.m_20,
            a.m_00 * b.m_01 + a.m_01 * b.m_11 + a.m_02 * b.m_21,
            a.m_00 * b.m_02 + a.m_01 * b.m_12 + a.m_02 * b.m_22,
            a.m_10 * b.m_00 + a.m_11 * b.m_10 + a.m_12 * b.m_20,
            a.m_10 * b.m_01 + a.m_11 * b.m_11 + a.m_12 * b.m_21,
            a.m_10 * b.m_02 + a.m_11 * b.m_12 + a.m_12 * b.m_22,
            a.m_20 * b.m_00 + a.m_21 * b.m_10 + a.m_22 * b.m_20,
            a.m_20 * b.m_01 + a.m_21 * b.m_11 + a.m_22 * b.m_21,
            a.m_20 * b.m_02 + a.m_21 * b.m_12 + a.m_22 * b.m_22);

        /// <summary>矩阵×向量</summary>
        public static Vector3d operator *(Matrix3x3 m, Vector3d v) => new(
            m.m_00 * v.X + m.m_01 * v.Y + m.m_02 * v.Z,
            m.m_10 * v.X + m.m_11 * v.Y + m.m_12 * v.Z,
            m.m_20 * v.X + m.m_21 * v.Y + m.m_22 * v.Z);

        /// <summary>标量乘法</summary>
        public static Matrix3x3 operator *(Matrix3x3 m, double s) => new(
            m.m_00 * s, m.m_01 * s, m.m_02 * s,
            m.m_10 * s, m.m_11 * s, m.m_12 * s,
            m.m_20 * s, m.m_21 * s, m.m_22 * s);

        public static Matrix3x3 operator *(double s, Matrix3x3 m) => m * s;

        /// <summary>矩阵加法</summary>
        public static Matrix3x3 operator +(Matrix3x3 a, Matrix3x3 b) => new(
            a.m_00 + b.m_00, a.m_01 + b.m_01, a.m_02 + b.m_02,
            a.m_10 + b.m_10, a.m_11 + b.m_11, a.m_12 + b.m_12,
            a.m_20 + b.m_20, a.m_21 + b.m_21, a.m_22 + b.m_22);

        /// <summary>矩阵减法</summary>
        public static Matrix3x3 operator -(Matrix3x3 a, Matrix3x3 b) => new(
            a.m_00 - b.m_00, a.m_01 - b.m_01, a.m_02 - b.m_02,
            a.m_10 - b.m_10, a.m_11 - b.m_11, a.m_12 - b.m_12,
            a.m_20 - b.m_20, a.m_21 - b.m_21, a.m_22 - b.m_22);

        /// <summary>取负</summary>
        public static Matrix3x3 operator -(Matrix3x3 m) => m * (-1.0);

        public static bool operator ==(Matrix3x3 a, Matrix3x3 b) =>
            a.m_00 == b.m_00 && a.m_01 == b.m_01 && a.m_02 == b.m_02 &&
            a.m_10 == b.m_10 && a.m_11 == b.m_11 && a.m_12 == b.m_12 &&
            a.m_20 == b.m_20 && a.m_21 == b.m_21 && a.m_22 == b.m_22;

        public static bool operator !=(Matrix3x3 a, Matrix3x3 b) => !(a == b);

        /// <summary>转置矩阵</summary>
        public Matrix3x3 Transpose() => new(
            m_00, m_10, m_20,
            m_01, m_11, m_21,
            m_02, m_12, m_22);

        /// <summary>
        /// 计算逆矩阵
        /// 使用伴随矩阵法（Cramer规则）
        /// </summary>
        /// <param name="inverse">输出的逆矩阵</param>
        /// <returns>是否可逆</returns>
        public bool TryInverse(out Matrix3x3 inverse)
        {
            double det = Determinant;
            if (Math.Abs(det) < GeometryMath.Epsilon)
            {
                inverse = default;
                return false;
            }

            double invDet = 1.0 / det;
            inverse = new Matrix3x3(
                (m_11 * m_22 - m_12 * m_21) * invDet,
                (m_02 * m_21 - m_01 * m_22) * invDet,
                (m_01 * m_12 - m_02 * m_11) * invDet,
                (m_12 * m_20 - m_10 * m_22) * invDet,
                (m_00 * m_22 - m_02 * m_20) * invDet,
                (m_02 * m_10 - m_00 * m_12) * invDet,
                (m_10 * m_21 - m_11 * m_20) * invDet,
                (m_01 * m_20 - m_00 * m_21) * invDet,
                (m_00 * m_11 - m_01 * m_10) * invDet);
            return true;
        }

        /// <summary>逆矩阵属性</summary>
        public Matrix3x3 Inverse
        {
            get
            {
                var inv = this;
                return TryInverse(out inv) ? inv : Unset;
            }
        }

        /// <summary>
        /// 法线变换矩阵
        /// 返回 (M^-1)^T，用于变换法线向量
        /// </summary>
        public Matrix3x3 NormalTransform
        {
            get
            {
                if (!TryInverse(out Matrix3x3 inv)) return Identity;
                return inv.Transpose();
            }
        }

        /// <summary>获取行向量</summary>
        public Vector3d Row(int index) => index switch
        {
            0 => new Vector3d(m_00, m_01, m_02),
            1 => new Vector3d(m_10, m_11, m_12),
            2 => new Vector3d(m_20, m_21, m_22),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        /// <summary>获取列向量</summary>
        public Vector3d Column(int index) => index switch
        {
            0 => new Vector3d(m_00, m_10, m_20),
            1 => new Vector3d(m_01, m_11, m_21),
            2 => new Vector3d(m_02, m_12, m_22),
            _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public bool Equals(Matrix3x3 other) => this == other;
        public override bool Equals(object? obj) => obj is Matrix3x3 m && this == m;
        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(m_00); hash.Add(m_01); hash.Add(m_02);
            hash.Add(m_10); hash.Add(m_11); hash.Add(m_12);
            hash.Add(m_20); hash.Add(m_21); hash.Add(m_22);
            return hash.ToHashCode();
        }
        public override string ToString() => $"Matrix3x3(Det={Determinant:F6})";

        // IMatrix 接口实现
        int Numerics.IMatrix.Rows => 3;
        int Numerics.IMatrix.Columns => 3;
        bool Numerics.IMatrix.IsSquare => true;
        Numerics.IMatrix Numerics.IMatrix.Transpose() => this.Transpose();
        Numerics.IMatrix Numerics.IMatrix.Clone() => this;

        /// <summary>
        /// 反对称矩阵（叉积矩阵/帽子算子）
        /// 使得 Hat(v) * w = v × w
        /// 用于刚体动力学中的角速度-速度关系
        /// </summary>
        public static Matrix3x3 Hat(Vector3d v) => new(
            0, -v.Z, v.Y,
            v.Z, 0, -v.X,
            -v.Y, v.X, 0);

        /// <summary>
        /// 外积矩阵（并矢/张量积）a ⊗ b
        /// 结果矩阵 M[i,j] = a[i] * b[j]
        /// 用于惯性张量计算
        /// </summary>
        public static Matrix3x3 Outer(Vector3d a, Vector3d b) => new(
            a.X * b.X, a.X * b.Y, a.X * b.Z,
            a.Y * b.X, a.Y * b.Y, a.Y * b.Z,
            a.Z * b.X, a.Z * b.Y, a.Z * b.Z);

        /// <summary>
        /// 高斯消元法（列主元）将矩阵化为行阶梯形
        /// 参考 RhinoCommon Matrix.RowReduce 实现
        /// 算法：逐列处理，选取列中绝对值最大的元素作为主元，消元下方所有行
        /// </summary>
        /// <param name="matrix">输入的 n×m 矩阵（行主序二维数组）</param>
        /// <returns>行阶梯形矩阵（一维数组，行主序），失败返回 null</returns>
        public static double[]? RowReduce(double[,] matrix)
        {
            int n = matrix.GetLength(0); // 行数
            int m = matrix.GetLength(1); // 列数

            if (n == 0 || m == 0)
                return null;

            // 复制到工作数组（行主序一维）
            double[] a = new double[n * m];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                    a[i * m + j] = matrix[i, j];

            int pivotRow = 0;
            for (int col = 0; col < m && pivotRow < n; col++)
            {
                // 列主元选取：找当前列中绝对值最大的行
                int maxRow = pivotRow;
                double maxVal = Math.Abs(a[pivotRow * m + col]);
                for (int row = pivotRow + 1; row < n; row++)
                {
                    double val = Math.Abs(a[row * m + col]);
                    if (val > maxVal)
                    {
                        maxVal = val;
                        maxRow = row;
                    }
                }

                // 当前列主元太小，跳过
                if (maxVal < GeometryMath.Epsilon)
                    continue;

                // 交换行
                if (maxRow != pivotRow)
                {
                    for (int j = 0; j < m; j++)
                        (a[pivotRow * m + j], a[maxRow * m + j]) = (a[maxRow * m + j], a[pivotRow * m + j]);
                }

                // 主元归一化（将主元所在行除以主元值）
                double pivot = a[pivotRow * m + col];
                for (int j = col; j < m; j++)
                    a[pivotRow * m + j] /= pivot;

                // 消元：将主元列下方所有行消为零
                for (int row = pivotRow + 1; row < n; row++)
                {
                    double factor = a[row * m + col];
                    if (Math.Abs(factor) < GeometryMath.Epsilon)
                        continue;

                    for (int j = col; j < m; j++)
                        a[row * m + j] -= factor * a[pivotRow * m + j];
                }

                pivotRow++;
            }

            return a;
        }

        /// <summary>
        /// 回代法求解上三角线性方程组 Ux = b
        /// 参考 RhinoCommon Matrix.BackSolve 实现
        /// 从最后一行开始逐行回代求解
        /// </summary>
        /// <param name="upperTriangular">上三角矩阵（n×n，行主序二维数组）</param>
        /// <param name="rhs">右端项向量（长度 n）</param>
        /// <returns>解向量，失败返回 null</returns>
        public static double[]? BackSolve(double[,] upperTriangular, double[] rhs)
        {
            int n = upperTriangular.GetLength(0);
            if (n == 0 || upperTriangular.GetLength(1) != n || rhs.Length != n)
                return null;

            double[] x = new double[n];

            // 从最后一行开始回代
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = rhs[i];
                for (int j = i + 1; j < n; j++)
                    sum -= upperTriangular[i, j] * x[j];

                // 对角元素为零，方程组奇异
                if (Math.Abs(upperTriangular[i, i]) < GeometryMath.Epsilon)
                    return null;

                x[i] = sum / upperTriangular[i, i];
            }

            return x;
        }

        /// <summary>
        /// 计算3×3矩阵的特征值
        /// 使用特征多项式（三次方程）求解
        /// 特征多项式：λ³ - trace(A)λ² + (M11+M22+M33)λ - det(A) = 0
        /// 其中 Mii 是余子式（删除第i行第i列后的2×2子矩阵的行列式）
        /// </summary>
        /// <param name="lambda0">特征值0</param>
        /// <param name="lambda1">特征值1</param>
        /// <param name="lambda2">特征值2</param>
        public void EigenValues(out double lambda0, out double lambda1, out double lambda2)
        {
            // 特征多项式系数：λ³ + a2·λ² + a1·λ + a0 = 0
            // 对于 det(A - λI) = 0：
            //   a2 = -trace(A)
            //   a1 = 余子式之和 = (m_11*m_22 - m_12*m_21) + (m_00*m_22 - m_02*m_20) + (m_00*m_11 - m_01*m_10)
            //   a0 = -det(A)
            double a2 = -Trace;
            double a1 = (m_11 * m_22 - m_12 * m_21) +
                        (m_00 * m_22 - m_02 * m_20) +
                        (m_00 * m_11 - m_01 * m_10);
            double a0 = -Determinant;

            // 使用 GeometryMath.SolveCubic 求解 λ³ + a2·λ² + a1·λ + a0 = 0
            int rootCount = GeometryMath.SolveCubic(1.0, a2, a1, a0, out double[] roots);

            lambda0 = roots[0];
            lambda1 = rootCount >= 2 ? roots[1] : lambda0;
            lambda2 = rootCount >= 3 ? roots[2] : lambda1;
        }

        /// <summary>
        /// 计算3×3矩阵的特征向量
        /// 对每个特征值λ，求解 (A-λI)v = 0 的非零解
        /// 使用 RowReduce + BackSolve 方法
        /// 注意：对称矩阵建议使用 Jacobi 方法（SVD中已实现），此方法适用于一般矩阵
        /// </summary>
        /// <param name="eigenVector0">特征向量0（对应 lambda0）</param>
        /// <param name="eigenVector1">特征向量1（对应 lambda1）</param>
        /// <param name="eigenVector2">特征向量2（对应 lambda2）</param>
        public void EigenVectors(Vector3d eigenVector0, Vector3d eigenVector1, Vector3d eigenVector2)
        {
            // 先计算特征值
            EigenValues(out double lambda0, out double lambda1, out double lambda2);

            // 对每个特征值求解 (A - λI)v = 0
            eigenVector0 = SolveNullSpace(lambda0);
            eigenVector1 = SolveNullSpace(lambda1);
            eigenVector2 = SolveNullSpace(lambda2);
        }

        /// <summary>
        /// 求解 (A - λI)v = 0 的非零解（零空间）
        /// 构造 A-λI，使用高斯消元化为行阶梯形，然后回代求零空间基向量
        /// </summary>
        private Vector3d SolveNullSpace(double lambda)
        {
            // 构造 A - λI
            double[,] a = new double[3, 3];
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                    a[i, j] = this[i, j] - (i == j ? lambda : 0.0);

            // 高斯消元化为行阶梯形
            double[]? reduced = RowReduce(a);
            if (reduced is null)
                return Vector3d.XAxis;

            // 分析行阶梯形矩阵，确定自由变量和主元变量
            // m = 3（列数）
            const int m = 3;
            int[] pivotCol = [-1, -1, -1]; // 每行的主元列索引
            int rank = 0;

            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    if (Math.Abs(reduced[row * m + col]) > GeometryMath.Epsilon)
                    {
                        pivotCol[row] = col;
                        rank++;
                        break;
                    }
                }
            }

            // 满秩矩阵，零空间只有零向量（特征值计算有误差时可能出现）
            if (rank == 3)
            {
                // 找到对角线上最小绝对值对应的列，返回该方向的单位向量作为近似解
                int minCol = 0;
                double minVal = Math.Abs(a[0, 0]);
                for (int i = 1; i < 3; i++)
                {
                    if (Math.Abs(a[i, i]) < minVal)
                    {
                        minVal = Math.Abs(a[i, i]);
                        minCol = i;
                    }
                }
                return minCol switch
                {
                    0 => Vector3d.XAxis,
                    1 => Vector3d.YAxis,
                    _ => Vector3d.ZAxis
                };
            }

            // 找到自由变量列（非主元列）
            bool[] isPivotCol = new bool[3];
            for (int row = 0; row < rank; row++)
            {
                if (pivotCol[row] >= 0)
                    isPivotCol[pivotCol[row]] = true;
            }

            int freeCol = -1;
            for (int col = 0; col < 3; col++)
            {
                if (!isPivotCol[col])
                {
                    freeCol = col;
                    break;
                }
            }

            // 设置自由变量为1，回代求解主元变量
            double[] v = new double[3];
            v[freeCol] = 1.0;

            // 从最后一行有主元的行开始回代
            for (int row = rank - 1; row >= 0; row--)
            {
                if (pivotCol[row] < 0) continue;
                int pc = pivotCol[row];
                double sum = 0.0;
                for (int col = pc + 1; col < 3; col++)
                    sum -= reduced[row * m + col] * v[col];
                v[pc] = sum; // 主元已归一化为1，无需除以对角元
            }

            var result = new Vector3d(v[0], v[1], v[2]);
            result.Unitize();
            return result;
        }

        /// <summary>
        /// 奇异值分解（SVD）：将3×3矩阵分解为 U * diag(S) * V^T
        /// 参考 Open3D cuSOLVER SVD 实现，使用纯 CPU 的 Jacobi 旋转法
        /// 算法步骤：
        /// 1. 计算 A^T*A 的特征值和特征向量得到 V
        /// 2. S = sqrt(特征值)
        /// 3. U = A * V * diag(1/S)
        /// 4. 处理奇异值接近零的情况
        /// 5. 确保 U 和 V 的行列式为正（右手法则）
        /// </summary>
        /// <returns>元组 (U, S, V)，满足 U * diag(S) * V^T = 原矩阵</returns>
        public (Matrix3x3 U, Vector3d S, Matrix3x3 V) SVD()
        {
            // 计算 A^T * A（对称正半定矩阵）
            Matrix3x3 at = Transpose();
            Matrix3x3 ata = at * this;

            // 使用 Jacobi 旋转法求 A^T*A 的特征值和特征向量
            JacobiEigen3x3(ata, out Vector3d eigenvalues, out Matrix3x3 V);

            // 奇异值 = sqrt(特征值)，特征值为负时钳制为零
            double s0 = eigenvalues[0] > 0 ? Math.Sqrt(eigenvalues[0]) : 0;
            double s1 = eigenvalues[1] > 0 ? Math.Sqrt(eigenvalues[1]) : 0;
            double s2 = eigenvalues[2] > 0 ? Math.Sqrt(eigenvalues[2]) : 0;

            // 按降序排列奇异值和对应的特征向量
            // 使用直接排序（3个元素，无需通用排序）
            Span<double> sv = [s0, s1, s2];
            Span<Vector3d> vCols = [V.Column(0), V.Column(1), V.Column(2)];

            // 冒泡排序：降序
            for (int i = 0; i < 2; i++)
            {
                for (int j = 0; j < 2 - i; j++)
                {
                    if (sv[j] < sv[j + 1])
                    {
                        (sv[j], sv[j + 1]) = (sv[j + 1], sv[j]);
                        (vCols[j], vCols[j + 1]) = (vCols[j + 1], vCols[j]);
                    }
                }
            }

            // 重建排序后的 V
            V = new Matrix3x3(
                vCols[0].X, vCols[1].X, vCols[2].X,
                vCols[0].Y, vCols[1].Y, vCols[2].Y,
                vCols[0].Z, vCols[1].Z, vCols[2].Z);

            Vector3d S = new(sv[0], sv[1], sv[2]);

            // 计算 U = A * V * diag(1/S)
            // 对于非零奇异值：U的第i列 = A * V的第i列 / S[i]
            // 对于零奇异值：需要构造正交补空间的基
            Matrix3x3 U = Identity;
            Vector3d[] uCols = new Vector3d[3];

            int rank = 0;
            for (int i = 0; i < 3; i++)
            {
                if (sv[i] > Precision.Confusion)
                {
                    // 非零奇异值：U列 = A * V列 / S
                    Vector3d Avi = this * vCols[i];
                    uCols[i] = Avi * (1.0 / sv[i]);
                    rank++;
                }
            }

            if (rank == 3)
            {
                // 满秩情况：直接构造 U
                U = new Matrix3x3(
                    uCols[0].X, uCols[1].X, uCols[2].X,
                    uCols[0].Y, uCols[1].Y, uCols[2].Y,
                    uCols[0].Z, uCols[1].Z, uCols[2].Z);
            }
            else if (rank == 2)
            {
                // 秩为2：第三列由叉积确定（确保右手法则）
                uCols[0].Unitize();
                uCols[1].Unitize();
                uCols[2] = Vector3d.CrossProduct(uCols[0], uCols[1]);
                uCols[2].Unitize();
                U = new Matrix3x3(
                    uCols[0].X, uCols[1].X, uCols[2].X,
                    uCols[0].Y, uCols[1].Y, uCols[2].Y,
                    uCols[0].Z, uCols[1].Z, uCols[2].Z);
            }
            else if (rank == 1)
            {
                // 秩为1：构造正交补空间
                uCols[0].Unitize();
                // 找到与 uCols[0] 最不平行的轴
                Vector3d refAxis = Math.Abs(uCols[0].X) < 0.9 ? Vector3d.XAxis : Vector3d.YAxis;
                uCols[1] = Vector3d.CrossProduct(uCols[0], refAxis);
                uCols[1].Unitize();
                uCols[2] = Vector3d.CrossProduct(uCols[0], uCols[1]);
                uCols[2].Unitize();
                U = new Matrix3x3(
                    uCols[0].X, uCols[1].X, uCols[2].X,
                    uCols[0].Y, uCols[1].Y, uCols[2].Y,
                    uCols[0].Z, uCols[1].Z, uCols[2].Z);
            }
            // rank == 0 时 U 保持单位矩阵

            // 确保 U 和 V 的行列式为正（右手法则）
            // 如果 det(U) < 0，翻转 U 的最后一列
            if (U.Determinant < 0)
            {
                // 翻转 U 的第三列
                U = new Matrix3x3(
                    U[0, 0], U[0, 1], -U[0, 2],
                    U[1, 0], U[1, 1], -U[1, 2],
                    U[2, 0], U[2, 1], -U[2, 2]);
            }
            if (V.Determinant < 0)
            {
                // 翻转 V 的第三列
                V = new Matrix3x3(
                    V[0, 0], V[0, 1], -V[0, 2],
                    V[1, 0], V[1, 1], -V[1, 2],
                    V[2, 0], V[2, 1], -V[2, 2]);
            }

            return (U, S, V);
        }

        /// <summary>
        /// 使用 Jacobi 旋转法计算3×3对称矩阵的特征值和特征向量
        /// 通过迭代消除最大非对角元素，使用 Givens 旋转
        /// 收敛条件：最大非对角元素 < 1e-15
        /// 最大迭代次数：30
        /// </summary>
        /// <param name="A">输入的3×3对称矩阵（会被修改）</param>
        /// <param name="eigenvalues">输出的特征值（按降序排列）</param>
        /// <param name="eigenvectors">输出的特征向量矩阵（列向量为特征向量）</param>
        private static void JacobiEigen3x3(Matrix3x3 A, out Vector3d eigenvalues, out Matrix3x3 eigenvectors)
        {
            const double convergenceThreshold = 1e-15;
            const int maxIterations = 30;

            // 工作副本
            double a00 = A[0, 0], a01 = A[0, 1], a02 = A[0, 2];
            double a11 = A[1, 1], a12 = A[1, 2];
            double a22 = A[2, 2];

            // 特征向量矩阵初始化为单位矩阵
            double v00 = 1, v01 = 0, v02 = 0;
            double v10 = 0, v11 = 1, v12 = 0;
            double v20 = 0, v21 = 0, v22 = 1;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                // 找到绝对值最大的非对角元素
                double abs01 = Math.Abs(a01);
                double abs02 = Math.Abs(a02);
                double abs12 = Math.Abs(a12);

                double maxOffDiag;
                int p, q;

                if (abs01 >= abs02 && abs01 >= abs12)
                {
                    maxOffDiag = abs01; p = 0; q = 1;
                }
                else if (abs02 >= abs12)
                {
                    maxOffDiag = abs02; p = 0; q = 2;
                }
                else
                {
                    maxOffDiag = abs12; p = 1; q = 2;
                }

                // 收敛判断
                if (maxOffDiag < convergenceThreshold)
                    break;

                // 计算 Givens 旋转角度
                double app = p switch { 0 => a00, 1 => a11, _ => a22 };
                double aqq = q switch { 0 => a00, 1 => a11, _ => a22 };
                double apq = (p, q) switch { (0, 1) => a01, (0, 2) => a02, _ => a12 };

                double c, s; // cos 和 sin
                if (Math.Abs(app - aqq) < convergenceThreshold)
                {
                    // 对角元素相等：旋转45度
                    c = Math.Sqrt(0.5);
                    s = Math.Sqrt(0.5);
                    if (apq < 0) s = -s;
                }
                else
                {
                    double tau = (aqq - app) / (2.0 * apq);
                    double t;
                    if (tau >= 0)
                        t = 1.0 / (tau + Math.Sqrt(1.0 + tau * tau));
                    else
                        t = -1.0 / (-tau + Math.Sqrt(1.0 + tau * tau));

                    c = 1.0 / Math.Sqrt(1.0 + t * t);
                    s = t * c;
                }

                // 应用 Givens 旋转：A' = G^T * A * G
                // 只更新受影响的元素
                double newApp = c * c * app - 2.0 * s * c * apq + s * s * aqq;
                double newAqq = s * s * app + 2.0 * s * c * apq + c * c * aqq;
                double newApq = 0.0; // 旋转后 (p,q) 元素归零

                // 更新 A 矩阵
                // 先更新对角元素
                switch (p)
                {
                    case 0: a00 = newApp; break;
                    case 1: a11 = newApp; break;
                    case 2: a22 = newApp; break;
                }
                switch (q)
                {
                    case 0: a00 = newAqq; break;
                    case 1: a11 = newAqq; break;
                    case 2: a22 = newAqq; break;
                }

                // 更新非对角元素 (p,q) = 0
                switch ((p, q))
                {
                    case (0, 1): a01 = newApq; break;
                    case (0, 2): a02 = newApq; break;
                    case (1, 2): a12 = newApq; break;
                }

                // 更新与 p 和 q 相关的其他非对角元素
                // 对于 r != p 且 r != q：
                //   a'(r,p) = c * a(r,p) - s * a(r,q)
                //   a'(r,q) = s * a(r,p) + c * a(r,q)
                for (int r = 0; r < 3; r++)
                {
                    if (r == p || r == q) continue;

                    double arp = (Math.Min(r, p), Math.Max(r, p)) switch
                    {
                        (0, 1) => a01, (0, 2) => a02, _ => a12
                    };
                    double arq = (Math.Min(r, q), Math.Max(r, q)) switch
                    {
                        (0, 1) => a01, (0, 2) => a02, _ => a12
                    };

                    double newArp = c * arp - s * arq;
                    double newArq = s * arp + c * arq;

                    // 写回 a(r,p)
                    switch (Math.Min(r, p), Math.Max(r, p))
                    {
                        case (0, 1): a01 = newArp; break;
                        case (0, 2): a02 = newArp; break;
                        case (1, 2): a12 = newArp; break;
                    }
                    // 写回 a(r,q)
                    switch (Math.Min(r, q), Math.Max(r, q))
                    {
                        case (0, 1): a01 = newArq; break;
                        case (0, 2): a02 = newArq; break;
                        case (1, 2): a12 = newArq; break;
                    }
                }

                // 更新特征向量矩阵 V = V * G
                // 只更新第 p 和 q 列
                // v'(r,p) = c * v(r,p) - s * v(r,q)
                // v'(r,q) = s * v(r,p) + c * v(r,q)
                for (int r = 0; r < 3; r++)
                {
                    double vrp = r switch { 0 => v00, 1 => v10, _ => v20 };
                    double vrq = r switch { 0 => v01, 1 => v11, _ => v21 };

                    // 读取第 p 列
                    double vrpVal = p switch
                    {
                        0 => r switch { 0 => v00, 1 => v10, _ => v20 },
                        1 => r switch { 0 => v01, 1 => v11, _ => v21 },
                        _ => r switch { 0 => v02, 1 => v12, _ => v22 }
                    };
                    // 读取第 q 列
                    double vrqVal = q switch
                    {
                        0 => r switch { 0 => v00, 1 => v10, _ => v20 },
                        1 => r switch { 0 => v01, 1 => v11, _ => v21 },
                        _ => r switch { 0 => v02, 1 => v12, _ => v22 }
                    };

                    double newVrp = c * vrpVal - s * vrqVal;
                    double newVrq = s * vrpVal + c * vrqVal;

                    // 写回第 p 列
                    switch (p, r)
                    {
                        case (0, 0): v00 = newVrp; break;
                        case (0, 1): v10 = newVrp; break;
                        case (0, 2): v20 = newVrp; break;
                        case (1, 0): v01 = newVrp; break;
                        case (1, 1): v11 = newVrp; break;
                        case (1, 2): v21 = newVrp; break;
                        case (2, 0): v02 = newVrp; break;
                        case (2, 1): v12 = newVrp; break;
                        case (2, 2): v22 = newVrp; break;
                    }
                    // 写回第 q 列
                    switch (q, r)
                    {
                        case (0, 0): v00 = newVrq; break;
                        case (0, 1): v10 = newVrq; break;
                        case (0, 2): v20 = newVrq; break;
                        case (1, 0): v01 = newVrq; break;
                        case (1, 1): v11 = newVrq; break;
                        case (1, 2): v21 = newVrq; break;
                        case (2, 0): v02 = newVrq; break;
                        case (2, 1): v12 = newVrq; break;
                        case (2, 2): v22 = newVrq; break;
                    }
                }
            }

            // 特征值按降序排列
            double e0 = a00, e1 = a11, e2 = a22;
            if (e0 < e1) { (e0, e1) = (e1, e0); SwapColumns(ref v00, ref v01, ref v02, ref v10, ref v11, ref v12, ref v20, ref v21, ref v22, 0, 1); }
            if (e0 < e2) { (e0, e2) = (e2, e0); SwapColumns(ref v00, ref v01, ref v02, ref v10, ref v11, ref v12, ref v20, ref v21, ref v22, 0, 2); }
            if (e1 < e2) { (e1, e2) = (e2, e1); SwapColumns(ref v00, ref v01, ref v02, ref v10, ref v11, ref v12, ref v20, ref v21, ref v22, 1, 2); }

            eigenvalues = new Vector3d(e0, e1, e2);
            eigenvectors = new Matrix3x3(v00, v01, v02, v10, v11, v12, v20, v21, v22);
        }

        /// <summary>
        /// 交换特征向量矩阵的两列
        /// </summary>
        private static void SwapColumns(
            ref double v00, ref double v01, ref double v02,
            ref double v10, ref double v11, ref double v12,
            ref double v20, ref double v21, ref double v22,
            int col1, int col2)
        {
            // 交换第 col1 行和第 col2 行的所有行元素
            for (int row = 0; row < 3; row++)
            {
                // 读取两列的值
                double val1 = (row, col1) switch
                {
                    (0, 0) => v00, (0, 1) => v01, (0, 2) => v02,
                    (1, 0) => v10, (1, 1) => v11, (1, 2) => v12,
                    _ => v22
                };
                double val2 = (row, col2) switch
                {
                    (0, 0) => v00, (0, 1) => v01, (0, 2) => v02,
                    (1, 0) => v10, (1, 1) => v11, (1, 2) => v12,
                    _ => v22
                };

                // 写回交换后的值
                switch (row, col1)
                {
                    case (0, 0): v00 = val2; break; case (0, 1): v01 = val2; break; case (0, 2): v02 = val2; break;
                    case (1, 0): v10 = val2; break; case (1, 1): v11 = val2; break; case (1, 2): v12 = val2; break;
                    case (2, 0): v20 = val2; break; case (2, 1): v21 = val2; break; case (2, 2): v22 = val2; break;
                }
                switch (row, col2)
                {
                    case (0, 0): v00 = val1; break; case (0, 1): v01 = val1; break; case (0, 2): v02 = val1; break;
                    case (1, 0): v10 = val1; break; case (1, 1): v11 = val1; break; case (1, 2): v12 = val1; break;
                    case (2, 0): v20 = val1; break; case (2, 1): v21 = val1; break; case (2, 2): v22 = val1; break;
                }
            }
        }
    }
}
