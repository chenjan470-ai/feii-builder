using System;

namespace Feii.Core.Geometry
{
    /// <summary>
    /// 通用矩阵
    /// 对标 Rhino.Geometry.Matrix
    /// 支持任意行列数的双精度矩阵
    /// </summary>
    public class Matrix : IEquatable<Matrix>
    {
        private readonly double[,] _values;

        /// <summary>行数</summary>
        public int RowCount => _values.GetLength(0);

        /// <summary>列数</summary>
        public int ColumnCount => _values.GetLength(1);

        /// <summary>矩阵是否有效（行列数均大于0）</summary>
        public bool IsValid => RowCount > 0 && ColumnCount > 0;

        /// <summary>是否为方阵</summary>
        public bool IsSquare => RowCount == ColumnCount;

        /// <summary>是否为单位矩阵（仅方阵有效）</summary>
        public bool IsIdentity
        {
            get
            {
                if (!IsSquare) return false;
                for (int i = 0; i < RowCount; i++)
                    for (int j = 0; j < ColumnCount; j++)
                    {
                        double expected = i == j ? 1.0 : 0.0;
                        if (Math.Abs(_values[i, j] - expected) > GeometryMath.Epsilon) return false;
                    }
                return true;
            }
        }

        /// <summary>是否为对称矩阵（仅方阵有效）</summary>
        public bool IsSymmetric
        {
            get
            {
                if (!IsSquare) return false;
                for (int i = 0; i < RowCount; i++)
                    for (int j = i + 1; j < ColumnCount; j++)
                        if (Math.Abs(_values[i, j] - _values[j, i]) > GeometryMath.Epsilon) return false;
                return true;
            }
        }

        /// <summary>
        /// 矩阵索引器（第row行第column列）
        /// </summary>
        /// <param name="row">行索引</param>
        /// <param name="column">列索引</param>
        public double this[int row, int column]
        {
            get => _values[row, column];
            set => _values[row, column] = value;
        }

        /// <summary>
        /// 构造指定行列数的零矩阵
        /// </summary>
        /// <param name="rowCount">行数</param>
        /// <param name="columnCount">列数</param>
        public Matrix(int rowCount, int columnCount)
        {
            if (rowCount <= 0 || columnCount <= 0)
                throw new ArgumentOutOfRangeException("行列数必须大于0");
            _values = new double[rowCount, columnCount];
        }

        /// <summary>
        /// 构造方阵
        /// </summary>
        /// <param name="size">方阵尺寸</param>
        public Matrix(int size) : this(size, size) { }

        /// <summary>
        /// 转置矩阵
        /// </summary>
        /// <returns>转置后的新矩阵</returns>
        public Matrix Transpose()
        {
            var result = new Matrix(ColumnCount, RowCount);
            for (int i = 0; i < RowCount; i++)
                for (int j = 0; j < ColumnCount; j++)
                    result[j, i] = _values[i, j];
            return result;
        }

        /// <summary>
        /// 尝试计算逆矩阵（仅支持方阵）
        /// 与 Matrix3x3.TryInverse / Transform.TryGetInverse 行为一致
        /// </summary>
        /// <param name="inverse">成功时为逆矩阵，失败时为Unset矩阵</param>
        /// <returns>是否可逆</returns>
        public bool TryInverse(out Matrix inverse)
        {
            var result = InverseCore();
            if (result is null)
            {
                // 不可逆时返回Unset矩阵，与Matrix3x3/Transform行为一致
                inverse = new Matrix(RowCount, ColumnCount);
                for (int i = 0; i < RowCount; i++)
                    for (int j = 0; j < ColumnCount; j++)
                        inverse[i, j] = GeometryMath.UnsetValue;
                return false;
            }
            inverse = result;
            return true;
        }

        /// <summary>
        /// 逆矩阵属性（仅支持方阵）
        /// 不可逆时返回Unset矩阵，与Matrix3x3.Inverse / Transform.Inverse行为一致
        /// </summary>
        public Matrix Inverse
        {
            get
            {
                var result = InverseCore();
                if (result is not null) return result;
                // 不可逆时返回Unset矩阵
                var unset = new Matrix(RowCount, ColumnCount);
                for (int i = 0; i < RowCount; i++)
                    for (int j = 0; j < ColumnCount; j++)
                        unset[i, j] = GeometryMath.UnsetValue;
                return unset;
            }
        }

        /// <summary>
        /// 逆矩阵核心计算（内部使用，返回null表示不可逆）
        /// </summary>
        private Matrix? InverseCore()
        {
            if (RowCount != ColumnCount) return null;
            int n = RowCount;
            var aug = new double[n, 2 * n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++) aug[i, j] = _values[i, j];
                aug[i, n + i] = 1.0;
            }
            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                double maxVal = Math.Abs(aug[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(aug[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(aug[row, col]);
                        maxRow = row;
                    }
                }
                if (maxVal < 1e-15) return null;
                if (maxRow != col)
                {
                    for (int j = 0; j < 2 * n; j++)
                        (aug[col, j], aug[maxRow, j]) = (aug[maxRow, j], aug[col, j]);
                }
                double pivot = aug[col, col];
                for (int j = 0; j < 2 * n; j++) aug[col, j] /= pivot;
                for (int row = 0; row < n; row++)
                {
                    if (row == col) continue;
                    double factor = aug[row, col];
                    for (int j = 0; j < 2 * n; j++) aug[row, j] -= factor * aug[col, j];
                }
            }
            var result = new Matrix(n);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    result[i, j] = aug[i, n + j];
            return result;
        }

        /// <summary>
        /// 计算行列式（仅支持方阵）
        /// </summary>
        /// <returns>行列式值</returns>
        public double Determinant()
        {
            if (RowCount != ColumnCount)
                throw new InvalidOperationException("行列式仅支持方阵");
            int n = RowCount;
            var m = (double[,])_values.Clone();
            double det = 1.0;
            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                double maxVal = Math.Abs(m[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(m[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(m[row, col]);
                        maxRow = row;
                    }
                }
                if (maxVal < 1e-15) return 0.0;
                if (maxRow != col)
                {
                    for (int j = col; j < n; j++) (m[col, j], m[maxRow, j]) = (m[maxRow, j], m[col, j]);
                    det = -det;
                }
                det *= m[col, col];
                double pivot = m[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    double factor = m[row, col] / pivot;
                    for (int j = col; j < n; j++) m[row, j] -= factor * m[col, j];
                }
            }
            return det;
        }

        /// <summary>
        /// 矩阵整体缩放
        /// </summary>
        /// <param name="factor">缩放因子</param>
        public void Scale(double factor)
        {
            for (int i = 0; i < RowCount; i++)
                for (int j = 0; j < ColumnCount; j++)
                    _values[i, j] *= factor;
        }

        /// <summary>
        /// 创建单位矩阵
        /// </summary>
        /// <param name="size">方阵尺寸</param>
        /// <returns>单位矩阵</returns>
        public static Matrix Identity(int size)
        {
            var m = new Matrix(size);
            for (int i = 0; i < size; i++) m[i, i] = 1.0;
            return m;
        }

        /// <summary>
        /// 矩阵乘法
        /// </summary>
        /// <param name="a">左矩阵</param>
        /// <param name="b">右矩阵</param>
        /// <returns>乘积矩阵</returns>
        public static Matrix Multiply(Matrix a, Matrix b)
        {
            ArgumentNullException.ThrowIfNull(a);
            ArgumentNullException.ThrowIfNull(b);
            if (a.ColumnCount != b.RowCount)
                throw new ArgumentException("左矩阵的列数必须等于右矩阵的行数");
            var result = new Matrix(a.RowCount, b.ColumnCount);
            for (int i = 0; i < a.RowCount; i++)
                for (int j = 0; j < b.ColumnCount; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < a.ColumnCount; k++) sum += a[i, k] * b[k, j];
                    result[i, j] = sum;
                }
            return result;
        }

        /// <summary>矩阵乘法运算符</summary>
        public static Matrix operator *(Matrix a, Matrix b) => Multiply(a, b);

        /// <summary>
        /// 矩阵-向量乘法
        /// </summary>
        /// <param name="vector">输入向量（长度必须等于矩阵列数）</param>
        /// <returns>结果向量（长度等于矩阵行数）</returns>
        public double[] MultiplyVector(double[] vector)
        {
            ArgumentNullException.ThrowIfNull(vector);
            if (vector.Length != ColumnCount)
                throw new ArgumentException("向量长度必须等于矩阵列数");
            double[] result = new double[RowCount];
            for (int i = 0; i < RowCount; i++)
            {
                double sum = 0;
                for (int j = 0; j < ColumnCount; j++) sum += _values[i, j] * vector[j];
                result[i] = sum;
            }
            return result;
        }

        /// <summary>矩阵-向量乘法运算符</summary>
        public static double[] operator *(Matrix m, double[] v) => m.MultiplyVector(v);

        /// <summary>
        /// 获取指定行的元素数组
        /// </summary>
        /// <param name="index">行索引</param>
        /// <returns>行元素数组</returns>
        public double[] Row(int index)
        {
            if (index < 0 || index >= RowCount) throw new ArgumentOutOfRangeException(nameof(index));
            double[] row = new double[ColumnCount];
            for (int j = 0; j < ColumnCount; j++) row[j] = _values[index, j];
            return row;
        }

        /// <summary>
        /// 获取指定列的元素数组
        /// </summary>
        /// <param name="index">列索引</param>
        /// <returns>列元素数组</returns>
        public double[] Column(int index)
        {
            if (index < 0 || index >= ColumnCount) throw new ArgumentOutOfRangeException(nameof(index));
            double[] col = new double[RowCount];
            for (int i = 0; i < RowCount; i++) col[i] = _values[i, index];
            return col;
        }

        public bool Equals(Matrix? other)
        {
            if (other is null) return false;
            if (RowCount != other.RowCount || ColumnCount != other.ColumnCount) return false;
            for (int i = 0; i < RowCount; i++)
                for (int j = 0; j < ColumnCount; j++)
                    if (_values[i, j] != other._values[i, j]) return false;
            return true;
        }
        public override bool Equals(object? obj) => obj is Matrix m && Equals(m);
        public override int GetHashCode()
        {
            var hash = new HashCode();
            hash.Add(RowCount);
            hash.Add(ColumnCount);
            for (int i = 0; i < RowCount; i++)
                for (int j = 0; j < ColumnCount; j++)
                    hash.Add(_values[i, j]);
            return hash.ToHashCode();
        }
        public override string ToString() => $"Matrix({RowCount}x{ColumnCount})";
    }
}
