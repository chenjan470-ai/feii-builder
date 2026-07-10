namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 稠密矩阵，行主序存储
    /// 对标 geometry4Sharp DenseMatrix
    /// </summary>
    public class DenseMatrix : IMatrix, IEquatable<DenseMatrix>
    {
        private readonly double[] _data;

        public int Rows { get; }
        public int Columns { get; }
        public bool IsSquare => Rows == Columns;

        public double this[int row, int col]
        {
            get => _data[row * Columns + col];
            set => _data[row * Columns + col] = value;
        }

        public DenseMatrix(int rows, int columns)
        {
            Rows = rows;
            Columns = columns;
            _data = new double[rows * columns];
        }

        public DenseMatrix(int rows, int columns, double[] data)
        {
            Rows = rows;
            Columns = columns;
            _data = new double[rows * columns];
            int copyLen = Math.Min(data.Length, _data.Length);
            Array.Copy(data, _data, copyLen);
        }

        public static DenseMatrix Identity(int size)
        {
            var m = new DenseMatrix(size, size);
            for (int i = 0; i < size; i++)
                m[i, i] = 1.0;
            return m;
        }

        public static DenseMatrix operator *(DenseMatrix a, DenseMatrix b)
        {
            if (a.Columns != b.Rows)
                throw new ArgumentException("矩阵维度不匹配：a的列数必须等于b的行数");
            var result = new DenseMatrix(a.Rows, b.Columns);
            for (int i = 0; i < a.Rows; i++)
                for (int j = 0; j < b.Columns; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < a.Columns; k++)
                        sum += a[i, k] * b[k, j];
                    result[i, j] = sum;
                }
            return result;
        }

        public static DenseMatrix operator *(DenseMatrix a, double scalar)
        {
            var result = new DenseMatrix(a.Rows, a.Columns);
            for (int i = 0; i < a._data.Length; i++)
                result._data[i] = a._data[i] * scalar;
            return result;
        }

        public static DenseMatrix operator +(DenseMatrix a, DenseMatrix b)
        {
            if (a.Rows != b.Rows || a.Columns != b.Columns)
                throw new ArgumentException("矩阵维度不匹配");
            var result = new DenseMatrix(a.Rows, a.Columns);
            for (int i = 0; i < a._data.Length; i++)
                result._data[i] = a._data[i] + b._data[i];
            return result;
        }

        public static DenseMatrix operator -(DenseMatrix a, DenseMatrix b)
        {
            if (a.Rows != b.Rows || a.Columns != b.Columns)
                throw new ArgumentException("矩阵维度不匹配");
            var result = new DenseMatrix(a.Rows, a.Columns);
            for (int i = 0; i < a._data.Length; i++)
                result._data[i] = a._data[i] - b._data[i];
            return result;
        }

        public static DenseVector operator *(DenseMatrix a, DenseVector b)
        {
            if (a.Columns != b.Length)
                throw new ArgumentException("矩阵和向量维度不匹配");
            var result = new DenseVector(a.Rows);
            for (int i = 0; i < a.Rows; i++)
            {
                double sum = 0;
                for (int j = 0; j < a.Columns; j++)
                    sum += a[i, j] * b[j];
                result[i] = sum;
            }
            return result;
        }

        /// <summary>
        /// 转置矩阵
        /// </summary>
        /// <returns>转置后的新矩阵</returns>
        public DenseMatrix Transpose()
        {
            var result = new DenseMatrix(Columns, Rows);
            for (int i = 0; i < Rows; i++)
                for (int j = 0; j < Columns; j++)
                    result[j, i] = this[i, j];
            return result;
        }

        IMatrix IMatrix.Transpose() => Transpose();

        /// <summary>
        /// 使用高斯消元法求解线性系统 Ax=b
        /// </summary>
        /// <param name="b">右侧向量</param>
        /// <returns>解向量x</returns>
        public DenseVector Solve(DenseVector b)
        {
            if (!IsSquare)
                throw new InvalidOperationException("只有方阵才能求解线性系统");
            if (b.Length != Rows)
                throw new ArgumentException("向量维度与矩阵不匹配");

            int n = Rows;
            var augmented = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    augmented[i, j] = this[i, j];
                augmented[i, n] = b[i];
            }

            // 前向消元（部分主元选取）
            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                double maxVal = Math.Abs(augmented[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(augmented[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(augmented[row, col]);
                        maxRow = row;
                    }
                }

                if (maxVal < 1e-15)
                    throw new InvalidOperationException("矩阵是奇异的，无法求解");

                // 交换行
                if (maxRow != col)
                {
                    for (int j = 0; j <= n; j++)
                        (augmented[col, j], augmented[maxRow, j]) = (augmented[maxRow, j], augmented[col, j]);
                }

                // 消元
                for (int row = col + 1; row < n; row++)
                {
                    double factor = augmented[row, col] / augmented[col, col];
                    for (int j = col; j <= n; j++)
                        augmented[row, j] -= factor * augmented[col, j];
                }
            }

            // 回代
            var x = new DenseVector(n);
            for (int i = n - 1; i >= 0; i--)
            {
                double sum = augmented[i, n];
                for (int j = i + 1; j < n; j++)
                    sum -= augmented[i, j] * x[j];
                x[i] = sum / augmented[i, i];
            }

            return x;
        }

        /// <summary>
        /// 计算行列式
        /// 使用LU分解法
        /// </summary>
        /// <returns>行列式值</returns>
        public double Determinant()
        {
            if (!IsSquare)
                throw new InvalidOperationException("只有方阵才能计算行列式");

            int n = Rows;
            var lu = new double[n, n];
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                    lu[i, j] = this[i, j];

            int sign = 1;

            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                double maxVal = Math.Abs(lu[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(lu[row, col]) > maxVal)
                    {
                        maxVal = Math.Abs(lu[row, col]);
                        maxRow = row;
                    }
                }

                if (maxVal < 1e-15)
                    return 0.0;

                if (maxRow != col)
                {
                    for (int j = 0; j < n; j++)
                        (lu[col, j], lu[maxRow, j]) = (lu[maxRow, j], lu[col, j]);
                    sign = -sign;
                }

                for (int row = col + 1; row < n; row++)
                {
                    double factor = lu[row, col] / lu[col, col];
                    for (int j = col; j < n; j++)
                        lu[row, j] -= factor * lu[col, j];
                }
            }

            double det = sign;
            for (int i = 0; i < n; i++)
                det *= lu[i, i];
            return det;
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        /// <returns>矩阵副本</returns>
        public DenseMatrix Clone()
        {
            var copy = new DenseMatrix(Rows, Columns);
            Array.Copy(_data, copy._data, _data.Length);
            return copy;
        }

        IMatrix IMatrix.Clone() => Clone();

        /// <summary>
        /// 提取指定行
        /// </summary>
        /// <param name="rowIndex">行索引</param>
        /// <returns>行向量</returns>
        public DenseVector Row(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= Rows)
                throw new ArgumentOutOfRangeException(nameof(rowIndex));
            var result = new DenseVector(Columns);
            int offset = rowIndex * Columns;
            for (int j = 0; j < Columns; j++)
                result[j] = _data[offset + j];
            return result;
        }

        /// <summary>
        /// 提取指定列
        /// </summary>
        /// <param name="colIndex">列索引</param>
        /// <returns>列向量</returns>
        public DenseVector Column(int colIndex)
        {
            if (colIndex < 0 || colIndex >= Columns)
                throw new ArgumentOutOfRangeException(nameof(colIndex));
            var result = new DenseVector(Rows);
            for (int i = 0; i < Rows; i++)
                result[i] = this[i, colIndex];
            return result;
        }

        public bool Equals(DenseMatrix? other)
        {
            if (other is null || Rows != other.Rows || Columns != other.Columns)
                return false;
            for (int i = 0; i < _data.Length; i++)
                if (Math.Abs(_data[i] - other._data[i]) > 1e-10)
                    return false;
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as DenseMatrix);
        public override int GetHashCode() => HashCode.Combine(Rows, Columns, _data);
        public override string ToString() => $"DenseMatrix({Rows}x{Columns})";
    }
}
