namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 压缩稀疏矩阵（CSR格式）
    /// 使用三个一维数组存储非零元素，适合大规模稀疏矩阵的算术运算
    /// CSR = Compressed Sparse Row
    /// </summary>
    public class PackedSparseMatrix : IMatrix, IEquatable<PackedSparseMatrix>
    {
        private readonly double[] _values;
        private readonly int[] _colIndices;
        private readonly int[] _rowPtr;
        private readonly int _rows;
        private readonly int _cols;
        private readonly int _nnz;

        public int Rows => _rows;
        public int Columns => _cols;
        public bool IsSquare => _rows == _cols;

        /// <summary>非零元素数量</summary>
        public int NonZeroCount => _nnz;

        /// <summary>
        /// 访问矩阵元素（O(nnz_per_row)查找）
        /// </summary>
        public double this[int row, int col]
        {
            get
            {
                if (row < 0 || row >= _rows || col < 0 || col >= _cols)
                    throw new ArgumentOutOfRangeException(nameof(row));
                int start = _rowPtr[row];
                int end = row + 1 < _rowPtr.Length ? _rowPtr[row + 1] : _nnz;
                for (int k = start; k < end; k++)
                {
                    if (_colIndices[k] == col) return _values[k];
                }
                return 0.0;
            }
            set
            {
                if (row < 0 || row >= _rows || col < 0 || col >= _cols)
                    throw new ArgumentOutOfRangeException(nameof(row));
                int start = _rowPtr[row];
                int end = row + 1 < _rowPtr.Length ? _rowPtr[row + 1] : _nnz;
                for (int k = start; k < end; k++)
                {
                    if (_colIndices[k] == col)
                    {
                        _values[k] = value;
                        return;
                    }
                }
                throw new InvalidOperationException("CSR格式不支持插入新非零元素，请在构造时提供完整数据");
            }
        }

        /// <summary>
        /// 从COO（坐标）格式构造CSR矩阵
        /// </summary>
        /// <param name="rows">行数</param>
        /// <param name="cols">列数</param>
        /// <param name="rowIndices">行索引数组</param>
        /// <param name="colIndices">列索引数组</param>
        /// <param name="values">值数组</param>
        public PackedSparseMatrix(int rows, int cols, int[] rowIndices, int[] colIndices, double[] values)
        {
            ArgumentNullException.ThrowIfNull(rowIndices);
            ArgumentNullException.ThrowIfNull(colIndices);
            ArgumentNullException.ThrowIfNull(values);
            if (rowIndices.Length != colIndices.Length || rowIndices.Length != values.Length)
                throw new ArgumentException("行索引、列索引和值数组长度必须相同");

            _rows = rows;
            _cols = cols;
            _nnz = values.Length;

            var sorted = new (int row, int col, double val)[_nnz];
            for (int i = 0; i < _nnz; i++)
                sorted[i] = (rowIndices[i], colIndices[i], values[i]);
            Array.Sort(sorted, (a, b) => a.row != b.row ? a.row.CompareTo(b.row) : a.col.CompareTo(b.col));

            _values = new double[_nnz];
            _colIndices = new int[_nnz];
            _rowPtr = new int[rows + 1];

            for (int i = 0; i < _nnz; i++)
            {
                _values[i] = sorted[i].val;
                _colIndices[i] = sorted[i].col;
                _rowPtr[sorted[i].row + 1]++;
            }

            for (int i = 0; i < rows; i++)
                _rowPtr[i + 1] += _rowPtr[i];
        }

        /// <summary>
        /// 从对角线数组构造三对角CSR矩阵
        /// </summary>
        /// <param name="diagonal">主对角线</param>
        /// <param name="upperDiagonal">上对角线</param>
        /// <param name="lowerDiagonal">下对角线</param>
        public PackedSparseMatrix(double[] diagonal, double[] upperDiagonal, double[] lowerDiagonal)
        {
            ArgumentNullException.ThrowIfNull(diagonal);
            int n = diagonal.Length;
            _rows = n;
            _cols = n;
            _nnz = n + (upperDiagonal?.Length ?? 0) + (lowerDiagonal?.Length ?? 0);

            var rowIdxList = new List<int>(_nnz);
            var colIdxList = new List<int>(_nnz);
            var valList = new List<double>(_nnz);

            for (int i = 0; i < n; i++)
            {
                if (lowerDiagonal is not null && i > 0)
                {
                    rowIdxList.Add(i);
                    colIdxList.Add(i - 1);
                    valList.Add(lowerDiagonal[i - 1]);
                }
                rowIdxList.Add(i);
                colIdxList.Add(i);
                valList.Add(diagonal[i]);
                if (upperDiagonal is not null && i < n - 1)
                {
                    rowIdxList.Add(i);
                    colIdxList.Add(i + 1);
                    valList.Add(upperDiagonal[i]);
                }
            }

            _nnz = valList.Count;
            _values = valList.ToArray();
            _colIndices = colIdxList.ToArray();
            _rowPtr = new int[n + 1];

            for (int i = 0; i < _nnz; i++)
                _rowPtr[rowIdxList[i] + 1]++;
            for (int i = 0; i < n; i++)
                _rowPtr[i + 1] += _rowPtr[i];
        }

        /// <summary>
        /// CSR矩阵-向量乘法 y = A*x
        /// </summary>
        /// <param name="x">输入向量</param>
        /// <returns>乘积向量</returns>
        public DenseVector Multiply(DenseVector x)
        {
            ArgumentNullException.ThrowIfNull(x);
            if (x.Length != _cols)
                throw new ArgumentException("向量长度与矩阵列数不匹配");

            var y = new DenseVector(_rows);
            for (int i = 0; i < _rows; i++)
            {
                double sum = 0;
                int start = _rowPtr[i];
                int end = _rowPtr[i + 1];
                for (int k = start; k < end; k++)
                    sum += _values[k] * x[_colIndices[k]];
                y[i] = sum;
            }
            return y;
        }

        /// <summary>
        /// 转置矩阵
        /// </summary>
        /// <returns>转置后的CSR矩阵</returns>
        public IMatrix Transpose()
        {
            var rowIdx = new int[_nnz];
            var colIdx = new int[_nnz];
            var vals = new double[_nnz];

            for (int i = 0; i < _rows; i++)
            {
                int start = _rowPtr[i];
                int end = _rowPtr[i + 1];
                for (int k = start; k < end; k++)
                {
                    rowIdx[k] = _colIndices[k];
                    colIdx[k] = i;
                    vals[k] = _values[k];
                }
            }

            return new PackedSparseMatrix(_cols, _rows, rowIdx, colIdx, vals);
        }

        /// <summary>
        /// 转换为稠密矩阵
        /// </summary>
        /// <returns>稠密矩阵</returns>
        public DenseMatrix ToDense()
        {
            var dense = new DenseMatrix(_rows, _cols);
            for (int i = 0; i < _rows; i++)
            {
                int start = _rowPtr[i];
                int end = _rowPtr[i + 1];
                for (int k = start; k < end; k++)
                    dense[i, _colIndices[k]] = _values[k];
            }
            return dense;
        }

        /// <summary>
        /// 获取指定行的非零元素
        /// </summary>
        /// <param name="row">行索引</param>
        /// <returns>（列索引，值）对列表</returns>
        public List<(int Col, double Value)> GetRowNonZeros(int row)
        {
            if (row < 0 || row >= _rows)
                throw new ArgumentOutOfRangeException(nameof(row));
            var result = new List<(int, double)>();
            int start = _rowPtr[row];
            int end = _rowPtr[row + 1];
            for (int k = start; k < end; k++)
                result.Add((_colIndices[k], _values[k]));
            return result;
        }

        /// <summary>
        /// 计算矩阵的1-范数（列绝对值和的最大值）
        /// </summary>
        public double Norm1
        {
            get
            {
                var colSums = new double[_cols];
                for (int i = 0; i < _nnz; i++)
                    colSums[_colIndices[i]] += Math.Abs(_values[i]);
                double max = 0;
                for (int j = 0; j < _cols; j++)
                    max = Math.Max(max, colSums[j]);
                return max;
            }
        }

        /// <summary>
        /// 计算矩阵的无穷范数（行绝对值和的最大值）
        /// </summary>
        public double NormInf
        {
            get
            {
                double max = 0;
                for (int i = 0; i < _rows; i++)
                {
                    double rowSum = 0;
                    int start = _rowPtr[i];
                    int end = _rowPtr[i + 1];
                    for (int k = start; k < end; k++)
                        rowSum += Math.Abs(_values[k]);
                    max = Math.Max(max, rowSum);
                }
                return max;
            }
        }

        public IMatrix Clone()
        {
            var rowIdx = new int[_nnz];
            var colIdx = new int[_nnz];
            for (int i = 0; i < _rows; i++)
            {
                int start = _rowPtr[i];
                int end = _rowPtr[i + 1];
                for (int k = start; k < end; k++)
                    rowIdx[k] = i;
            }
            Array.Copy(_colIndices, colIdx, _nnz);
            Array.Copy(_values, 0, colIdx, 0, 0);
            return new PackedSparseMatrix(_rows, _cols, rowIdx, _colIndices.ToArray(), _values.ToArray());
        }

        public bool Equals(PackedSparseMatrix? other)
        {
            if (other is null) return false;
            if (_rows != other._rows || _cols != other._cols || _nnz != other._nnz) return false;
            for (int i = 0; i < _nnz; i++)
            {
                if (_colIndices[i] != other._colIndices[i] || _values[i] != other._values[i])
                    return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as PackedSparseMatrix);
        public override int GetHashCode() => HashCode.Combine(_rows, _cols, _nnz);
    }
}
