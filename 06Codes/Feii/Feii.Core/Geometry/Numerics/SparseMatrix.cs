namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 对称稀疏矩阵，字典存储上三角
    /// 对标 geometry4Sharp SparseMatrix
    /// </summary>
    public class SparseMatrix : IMatrix, IEquatable<SparseMatrix>
    {
        private readonly Dictionary<(int, int), double> _entries = [];
        public int Rows { get; }
        public int Columns => Rows;
        public bool IsSquare => true;

        public double this[int row, int col]
        {
            get
            {
                int r = Math.Min(row, col), c = Math.Max(row, col);
                return _entries.TryGetValue((r, c), out var v) ? v : 0;
            }
            set
            {
                int r = Math.Min(row, col), c = Math.Max(row, col);
                _entries[(r, c)] = value;
            }
        }

        public SparseMatrix(int size) { Rows = size; }

        /// <summary>
        /// 稀疏矩阵-向量乘法
        /// </summary>
        /// <param name="v">稠密向量</param>
        /// <returns>乘积向量</returns>
        public DenseVector Multiply(DenseVector v)
        {
            if (v.Length != Rows)
                throw new ArgumentException("向量长度与矩阵维度不匹配");

            var result = new DenseVector(Rows);
            foreach (var entry in _entries)
            {
                var (r, c) = entry.Key;
                double val = entry.Value;
                result[r] += val * v[c];
                if (r != c)
                    result[c] += val * v[r];
            }
            return result;
        }

        /// <summary>
        /// 转换为稠密矩阵
        /// </summary>
        /// <returns>稠密矩阵</returns>
        public DenseMatrix ToDense()
        {
            var dense = new DenseMatrix(Rows, Rows);
            foreach (var entry in _entries)
            {
                var (r, c) = entry.Key;
                dense[r, c] = entry.Value;
                if (r != c)
                    dense[c, r] = entry.Value;
            }
            return dense;
        }

        /// <summary>
        /// 稀疏矩阵加法
        /// </summary>
        /// <param name="other">另一个稀疏矩阵</param>
        /// <returns>和矩阵</returns>
        public SparseMatrix Add(SparseMatrix other)
        {
            if (other.Rows != Rows)
                throw new ArgumentException("矩阵维度不匹配");

            var result = new SparseMatrix(Rows);
            foreach (var entry in _entries)
                result._entries[entry.Key] = entry.Value;

            foreach (var entry in other._entries)
            {
                if (result._entries.TryGetValue(entry.Key, out double existing))
                    result._entries[entry.Key] = existing + entry.Value;
                else
                    result._entries[entry.Key] = entry.Value;
            }
            return result;
        }

        /// <summary>
        /// 非零元素数量
        /// </summary>
        public int NonZeroCount => _entries.Count;

        /// <summary>
        /// 转置（对称矩阵的转置等于自身）
        /// </summary>
        /// <returns>转置矩阵</returns>
        public SparseMatrix Transpose()
        {
            var result = new SparseMatrix(Rows);
            foreach (var entry in _entries)
                result._entries[entry.Key] = entry.Value;
            return result;
        }

        IMatrix IMatrix.Transpose() => Transpose();

        /// <summary>
        /// 深拷贝
        /// </summary>
        /// <returns>矩阵副本</returns>
        public SparseMatrix Clone()
        {
            var result = new SparseMatrix(Rows);
            foreach (var entry in _entries)
                result._entries[entry.Key] = entry.Value;
            return result;
        }

        IMatrix IMatrix.Clone() => Clone();

        public bool Equals(SparseMatrix? other)
        {
            if (other is null || Rows != other.Rows) return false;
            if (_entries.Count != other._entries.Count) return false;
            foreach (var entry in _entries)
            {
                if (!other._entries.TryGetValue(entry.Key, out double val))
                    return false;
                if (Math.Abs(entry.Value - val) > 1e-10)
                    return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as SparseMatrix);
        public override int GetHashCode() => HashCode.Combine(Rows, _entries.Count);
        public override string ToString() => $"SparseMatrix({Rows}x{Rows}, nnz={_entries.Count})";
    }
}
