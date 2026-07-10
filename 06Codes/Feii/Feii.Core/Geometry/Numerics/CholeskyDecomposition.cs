namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// Cholesky分解
    /// 将对称正定矩阵A分解为 A = L * L^T，其中L为下三角矩阵
    /// 时间复杂度O(n³/3)，比LU分解快约2倍
    /// </summary>
    public class CholeskyDecomposition
    {
        private readonly DenseMatrix _L;
        private readonly int _n;
        private readonly bool _isPositiveDefinite;

        /// <summary>下三角矩阵L</summary>
        public DenseMatrix L => _L;

        /// <summary>矩阵维度</summary>
        public int Dimension => _n;

        /// <summary>是否为正定矩阵</summary>
        public bool IsPositiveDefinite => _isPositiveDefinite;

        /// <summary>
        /// 对对称正定矩阵执行Cholesky分解
        /// </summary>
        /// <param name="matrix">对称正定矩阵</param>
        public CholeskyDecomposition(DenseMatrix matrix)
        {
            ArgumentNullException.ThrowIfNull(matrix);
            if (!matrix.IsSquare)
                throw new ArgumentException("矩阵必须为方阵");

            _n = matrix.Rows;
            _L = new DenseMatrix(_n, _n);
            _isPositiveDefinite = true;

            for (int j = 0; j < _n; j++)
            {
                double sum = 0;
                for (int k = 0; k < j; k++)
                    sum += _L[j, k] * _L[j, k];

                double diag = matrix[j, j] - sum;
                if (diag <= 0)
                {
                    _isPositiveDefinite = false;
                    _L[j, j] = 0;
                    continue;
                }
                _L[j, j] = Math.Sqrt(diag);

                for (int i = j + 1; i < _n; i++)
                {
                    sum = 0;
                    for (int k = 0; k < j; k++)
                        sum += _L[i, k] * _L[j, k];
                    _L[i, j] = (matrix[i, j] - sum) / _L[j, j];
                }
            }
        }

        /// <summary>
        /// 求解线性方程组 Ax = b，其中 A = L * L^T
        /// 先解 Ly = b（前代），再解 L^T x = y（回代）
        /// </summary>
        /// <param name="b">右端向量</param>
        /// <returns>解向量x</returns>
        public DenseVector Solve(DenseVector b)
        {
            ArgumentNullException.ThrowIfNull(b);
            if (b.Length != _n)
                throw new ArgumentException("向量长度与矩阵维度不匹配");
            if (!_isPositiveDefinite)
                throw new InvalidOperationException("矩阵不是正定的，无法使用Cholesky分解求解");

            var y = ForwardSubstitution(b);
            return BackSubstitution(y);
        }

        /// <summary>
        /// 前代：解 Ly = b
        /// </summary>
        /// <param name="b">右端向量</param>
        /// <returns>中间向量y</returns>
        private DenseVector ForwardSubstitution(DenseVector b)
        {
            var y = new DenseVector(_n);
            for (int i = 0; i < _n; i++)
            {
                double sum = 0;
                for (int k = 0; k < i; k++)
                    sum += _L[i, k] * y[k];
                y[i] = (b[i] - sum) / _L[i, i];
            }
            return y;
        }

        /// <summary>
        /// 回代：解 L^T x = y
        /// </summary>
        /// <param name="y">中间向量</param>
        /// <returns>解向量x</returns>
        private DenseVector BackSubstitution(DenseVector y)
        {
            var x = new DenseVector(_n);
            for (int i = _n - 1; i >= 0; i--)
            {
                double sum = 0;
                for (int k = i + 1; k < _n; k++)
                    sum += _L[k, i] * x[k];
                x[i] = (y[i] - sum) / _L[i, i];
            }
            return x;
        }

        /// <summary>
        /// 计算矩阵的逆 A^{-1} = (L^T)^{-1} * L^{-1}
        /// </summary>
        /// <returns>逆矩阵</returns>
        public DenseMatrix Inverse()
        {
            if (!_isPositiveDefinite)
                throw new InvalidOperationException("矩阵不是正定的，无法求逆");

            var inv = new DenseMatrix(_n, _n);
            for (int col = 0; col < _n; col++)
            {
                var e = new DenseVector(_n);
                e[col] = 1.0;
                var x = Solve(e);
                for (int row = 0; row < _n; row++)
                    inv[row, col] = x[row];
            }
            return inv;
        }

        /// <summary>
        /// 计算矩阵行列式 det(A) = det(L) * det(L^T) = (Π L_ii)²
        /// </summary>
        /// <returns>行列式值</returns>
        public double Determinant()
        {
            double logDet = 0;
            for (int i = 0; i < _n; i++)
            {
                if (_L[i, i] <= 0) return 0;
                logDet += Math.Log(_L[i, i]);
            }
            return Math.Exp(2 * logDet);
        }

        /// <summary>
        /// 计算对数行列式（避免数值溢出）
        /// </summary>
        /// <returns>对数行列式值</returns>
        public double LogDeterminant()
        {
            double logDet = 0;
            for (int i = 0; i < _n; i++)
            {
                if (_L[i, i] <= 0) return double.NegativeInfinity;
                logDet += Math.Log(_L[i, i]);
            }
            return 2 * logDet;
        }

        /// <summary>
        /// 重建原始矩阵 A = L * L^T
        /// </summary>
        /// <returns>重建的矩阵</returns>
        public DenseMatrix Reconstruct()
        {
            var LT = (DenseMatrix)_L.Transpose();
            return _L * LT;
        }

        /// <summary>
        /// 验证分解的正确性
        /// </summary>
        /// <param name="original">原始矩阵</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否正确</returns>
        public bool Validate(DenseMatrix original, double tolerance = 1e-8)
        {
            var reconstructed = Reconstruct();
            for (int i = 0; i < _n; i++)
                for (int j = 0; j < _n; j++)
                    if (Math.Abs(reconstructed[i, j] - original[i, j]) > tolerance)
                        return false;
            return true;
        }
    }
}
