namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 对称特征值求解器
    /// 使用Jacobi旋转法求解实对称矩阵的全部特征值和特征向量
    /// 适用于中小规模矩阵（n < 1000），精度高且数值稳定
    /// </summary>
    public class SymmetricEigenSolver
    {
        private readonly double[] _eigenvalues;
        private readonly DenseMatrix _eigenvectors;
        private readonly int _n;
        private readonly int _iterations;
        private readonly bool _converged;

        /// <summary>特征值数组（降序排列）</summary>
        public double[] Eigenvalues => _eigenvalues;

        /// <summary>特征向量矩阵（每列对应一个特征向量）</summary>
        public DenseMatrix Eigenvectors => _eigenvectors;

        /// <summary>矩阵维度</summary>
        public int Dimension => _n;

        /// <summary>实际迭代次数</summary>
        public int Iterations => _iterations;

        /// <summary>是否收敛</summary>
        public bool HasConverged => _converged;

        /// <summary>
        /// 对实对称矩阵执行特征值分解
        /// </summary>
        /// <param name="matrix">实对称矩阵</param>
        /// <param name="maxIterations">最大迭代次数</param>
        /// <param name="tolerance">收敛容差</param>
        public SymmetricEigenSolver(DenseMatrix matrix, int maxIterations = 100, double tolerance = 1e-12)
        {
            ArgumentNullException.ThrowIfNull(matrix);
            if (!matrix.IsSquare)
                throw new ArgumentException("矩阵必须为方阵");

            _n = matrix.Rows;
            _eigenvalues = new double[_n];
            _eigenvectors = new DenseMatrix(_n, _n);

            var A = new DenseMatrix(_n, _n);
            for (int i = 0; i < _n; i++)
                for (int j = 0; j < _n; j++)
                    A[i, j] = matrix[i, j];

            for (int i = 0; i < _n; i++)
                _eigenvectors[i, i] = 1.0;

            int iter = 0;
            bool converged = false;

            for (iter = 0; iter < maxIterations * _n * _n; iter++)
            {
                double maxOffDiag = 0;
                int p = 0, q = 1;

                for (int i = 0; i < _n; i++)
                {
                    for (int j = i + 1; j < _n; j++)
                    {
                        double val = Math.Abs(A[i, j]);
                        if (val > maxOffDiag)
                        {
                            maxOffDiag = val;
                            p = i;
                            q = j;
                        }
                    }
                }

                if (maxOffDiag < tolerance)
                {
                    converged = true;
                    break;
                }

                double app = A[p, p];
                double aqq = A[q, q];
                double apq = A[p, q];

                double theta;
                if (Math.Abs(app - aqq) < 1e-30)
                {
                    theta = Math.PI / 4.0;
                }
                else
                {
                    theta = 0.5 * Math.Atan2(2.0 * apq, app - aqq);
                }

                double cosT = Math.Cos(theta);
                double sinT = Math.Sin(theta);

                for (int i = 0; i < _n; i++)
                {
                    if (i != p && i != q)
                    {
                        double aip = A[i, p];
                        double aiq = A[i, q];
                        A[i, p] = cosT * aip + sinT * aiq;
                        A[p, i] = A[i, p];
                        A[i, q] = -sinT * aip + cosT * aiq;
                        A[q, i] = A[i, q];
                    }

                    double eip = _eigenvectors[i, p];
                    double eiq = _eigenvectors[i, q];
                    _eigenvectors[i, p] = cosT * eip + sinT * eiq;
                    _eigenvectors[i, q] = -sinT * eip + cosT * eiq;
                }

                A[p, p] = cosT * cosT * app + 2 * sinT * cosT * apq + sinT * sinT * aqq;
                A[q, q] = sinT * sinT * app - 2 * sinT * cosT * apq + cosT * cosT * aqq;
                A[p, q] = 0;
                A[q, p] = 0;
            }

            for (int i = 0; i < _n; i++)
                _eigenvalues[i] = A[i, i];

            _iterations = iter;
            _converged = converged;

            SortByDescending();
        }

        /// <summary>
        /// 将特征值按降序排列，并相应调整特征向量
        /// </summary>
        private void SortByDescending()
        {
            var indices = new int[_n];
            for (int i = 0; i < _n; i++) indices[i] = i;
            Array.Sort(indices, (a, b) => _eigenvalues[b].CompareTo(_eigenvalues[a]));

            var sortedEV = new double[_n];
            for (int i = 0; i < _n; i++)
                sortedEV[i] = _eigenvalues[indices[i]];
            Array.Copy(sortedEV, _eigenvalues, _n);

            var Vcopy = new DenseMatrix(_n, _n);
            for (int i = 0; i < _n; i++)
                for (int j = 0; j < _n; j++)
                    Vcopy[i, j] = _eigenvectors[i, j];

            for (int j = 0; j < _n; j++)
            {
                int srcCol = indices[j];
                for (int i = 0; i < _n; i++)
                    _eigenvectors[i, j] = Vcopy[i, srcCol];
            }
        }

        /// <summary>
        /// 获取指定特征值对应的特征向量
        /// </summary>
        /// <param name="index">特征值索引（0=最大特征值）</param>
        /// <returns>特征向量</returns>
        public DenseVector GetEigenvector(int index)
        {
            if (index < 0 || index >= _n)
                throw new ArgumentOutOfRangeException(nameof(index));
            var v = new DenseVector(_n);
            for (int i = 0; i < _n; i++)
                v[i] = _eigenvectors[i, index];
            return v;
        }

        /// <summary>
        /// 重建原始矩阵 A = V * Λ * V^T
        /// </summary>
        /// <returns>重建的矩阵</returns>
        public DenseMatrix Reconstruct()
        {
            var lambda = new DenseMatrix(_n, _n);
            for (int i = 0; i < _n; i++)
                lambda[i, i] = _eigenvalues[i];

            var VT = (DenseMatrix)_eigenvectors.Transpose();
            return _eigenvectors * lambda * VT;
        }

        /// <summary>
        /// 验证分解的正确性：检查 A * v = λ * v
        /// </summary>
        /// <param name="original">原始矩阵</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否正确</returns>
        public bool Validate(DenseMatrix original, double tolerance = 1e-6)
        {
            for (int k = 0; k < _n; k++)
            {
                var v = GetEigenvector(k);
                var Av = original * v;
                var lambdaV = new DenseVector(_n);
                for (int i = 0; i < _n; i++)
                    lambdaV[i] = _eigenvalues[k] * v[i];

                for (int i = 0; i < _n; i++)
                    if (Math.Abs(Av[i] - lambdaV[i]) > tolerance)
                        return false;
            }
            return true;
        }

        /// <summary>
        /// 计算矩阵的谱条件数（最大特征值绝对值/最小特征值绝对值）
        /// </summary>
        public double ConditionNumber
        {
            get
            {
                double maxEV = Math.Abs(_eigenvalues[0]);
                double minEV = Math.Abs(_eigenvalues[^1]);
                if (minEV < 1e-15) return double.PositiveInfinity;
                return maxEV / minEV;
            }
        }

        /// <summary>
        /// 计算矩阵的迹（特征值之和）
        /// </summary>
        public double Trace
        {
            get
            {
                double sum = 0;
                for (int i = 0; i < _n; i++)
                    sum += _eigenvalues[i];
                return sum;
            }
        }

        /// <summary>
        /// 计算矩阵的行列式（特征值之积）
        /// </summary>
        public double Determinant
        {
            get
            {
                double prod = 1;
                for (int i = 0; i < _n; i++)
                    prod *= _eigenvalues[i];
                return prod;
            }
        }

        /// <summary>
        /// 计算矩阵的Frobenius范数（特征值平方和的平方根）
        /// </summary>
        public double FrobeniusNorm
        {
            get
            {
                double sum = 0;
                for (int i = 0; i < _n; i++)
                    sum += _eigenvalues[i] * _eigenvalues[i];
                return Math.Sqrt(sum);
            }
        }

        /// <summary>
        /// 获取正特征值的数量（矩阵的正惯性指数）
        /// </summary>
        public int PositiveEigenvalueCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _n; i++)
                    if (_eigenvalues[i] > 1e-12) count++;
                return count;
            }
        }

        /// <summary>
        /// 判断矩阵是否正定（所有特征值大于0）
        /// </summary>
        public bool IsPositiveDefinite => PositiveEigenvalueCount == _n;

        /// <summary>
        /// 判断矩阵是否半正定（所有特征值大于等于0）
        /// </summary>
        public bool IsPositiveSemiDefinite
        {
            get
            {
                for (int i = 0; i < _n; i++)
                    if (_eigenvalues[i] < -1e-12) return false;
                return true;
            }
        }
    }
}
