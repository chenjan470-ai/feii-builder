namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 奇异值分解（SVD）
    /// 对任意m×n矩阵A进行分解：A = U * Σ * V^T
    /// 使用Golub-Kahan双对角化 + 隐式QR迭代算法
    /// </summary>
    public class SingularValueDecomposition
    {
        private readonly DenseMatrix _U;
        private readonly double[] _singularValues;
        private readonly DenseMatrix _V;
        private readonly int _m;
        private readonly int _n;
        private readonly int _k;

        /// <summary>左奇异向量矩阵U（m×k）</summary>
        public DenseMatrix U => _U;

        /// <summary>奇异值数组σ₁ ≥ σ₂ ≥ ... ≥ σ_k（降序排列）</summary>
        public double[] SingularValues => _singularValues;

        /// <summary>右奇异向量矩阵V（n×k）</summary>
        public DenseMatrix V => _V;

        /// <summary>矩阵条件数（最大奇异值/最小非零奇异值）</summary>
        public double ConditionNumber
        {
            get
            {
                double maxSV = _singularValues[0];
                double minSV = _singularValues[^1];
                if (minSV < 1e-15) return double.PositiveInfinity;
                return maxSV / minSV;
            }
        }

        /// <summary>矩阵的2-范数（最大奇异值）</summary>
        public double Norm2 => _singularValues[0];

        /// <summary>矩阵的有效秩（大于容差的奇异值数量）</summary>
        /// <param name="tolerance">容差阈值</param>
        /// <returns>有效秩</returns>
        public int Rank(double tolerance = 1e-10)
        {
            double threshold = tolerance * _singularValues[0] * Math.Max(_m, _n);
            int rank = 0;
            for (int i = 0; i < _k; i++)
            {
                if (_singularValues[i] > threshold) rank++;
            }
            return rank;
        }

        /// <summary>
        /// 对稠密矩阵执行SVD分解
        /// </summary>
        /// <param name="matrix">待分解的m×n矩阵</param>
        public SingularValueDecomposition(DenseMatrix matrix)
        {
            ArgumentNullException.ThrowIfNull(matrix);
            _m = matrix.Rows;
            _n = matrix.Columns;
            _k = Math.Min(_m, _n);

            _U = new DenseMatrix(_m, _m);
            _V = new DenseMatrix(_n, _n);
            _singularValues = new double[_k];

            var work = new DenseMatrix(_m, _n);
            for (int i = 0; i < _m; i++)
                for (int j = 0; j < _n; j++)
                    work[i, j] = matrix[i, j];

            for (int i = 0; i < _m; i++)
                _U[i, i] = 1.0;
            for (int i = 0; i < _n; i++)
                _V[i, i] = 1.0;

            Bidiagonalize(work);

            QRIteration(work);

            SortSingularValues();
        }

        /// <summary>
        /// 双对角化：通过Householder变换将矩阵转化为上双对角形式
        /// </summary>
        private void Bidiagonalize(DenseMatrix A)
        {
            int minDim = Math.Min(_m, _n);

            for (int k = 0; k < minDim; k++)
            {
                double norm = 0;
                for (int i = k; i < _m; i++)
                    norm += A[i, k] * A[i, k];
                norm = Math.Sqrt(norm);

                if (norm > 1e-15)
                {
                    if (A[k, k] < 0) norm = -norm;
                    for (int i = k; i < _m; i++)
                        A[i, k] /= norm;
                    A[k, k] += 1.0;

                    for (int j = k + 1; j < _n; j++)
                    {
                        double dot = 0;
                        for (int i = k; i < _m; i++)
                            dot += A[i, k] * A[i, j];
                        dot /= A[k, k];
                        for (int i = k; i < _m; i++)
                            A[i, j] -= dot * A[i, k];
                    }

                    for (int i = 0; i < _m; i++)
                    {
                        double dot = 0;
                        for (int j = k; j < _m; j++)
                            dot += A[j, k] * _U[i, j];
                        dot /= A[k, k];
                        for (int j = k; j < _m; j++)
                            _U[i, j] -= dot * A[j, k];
                    }
                }

                if (k < minDim - 1)
                {
                    double norm2 = 0;
                    for (int j = k + 1; j < _n; j++)
                        norm2 += A[k, j] * A[k, j];
                    norm2 = Math.Sqrt(norm2);

                    if (norm2 > 1e-15)
                    {
                        if (A[k, k + 1] < 0) norm2 = -norm2;
                        for (int j = k + 1; j < _n; j++)
                            A[k, j] /= norm2;
                        A[k, k + 1] += 1.0;

                        for (int i = k + 1; i < _m; i++)
                        {
                            double dot = 0;
                            for (int j = k + 1; j < _n; j++)
                                dot += A[k, j] * A[i, j];
                            dot /= A[k, k + 1];
                            for (int j = k + 1; j < _n; j++)
                                A[i, j] -= dot * A[k, j];
                        }

                        for (int i = 0; i < _n; i++)
                        {
                            double dot = 0;
                            for (int j = k + 1; j < _n; j++)
                                dot += A[k, j] * _V[i, j];
                            dot /= A[k, k + 1];
                            for (int j = k + 1; j < _n; j++)
                                _V[i, j] -= dot * A[k, j];
                        }
                    }
                }
            }

            for (int i = 0; i < _k; i++)
                _singularValues[i] = Math.Abs(A[i, i]);
        }

        /// <summary>
        /// 隐式QR迭代：对双对角矩阵进行迭代，使其对角线收敛为奇异值
        /// </summary>
        private void QRIteration(DenseMatrix A)
        {
            int maxIter = 100 * _k;
            double eps = 1e-15;

            for (int iter = 0; iter < maxIter; iter++)
            {
                bool converged = true;
                for (int i = 0; i < _k - 1; i++)
                {
                    double offDiag = (i + 1 < _n && i < _m) ? Math.Abs(A[i, i + 1]) : 0;
                    if (offDiag > eps * (Math.Abs(_singularValues[i]) + Math.Abs(_singularValues[i + 1])))
                    {
                        converged = false;
                        break;
                    }
                }
                if (converged) break;

                double shift = ComputeWilkinsonShift(A);

                for (int i = 0; i < _k - 1; i++)
                {
                    double a = _singularValues[i];
                    double b = (i + 1 < _n && i < _m) ? A[i, i + 1] : 0;
                    double c = _singularValues[i + 1];

                    double alpha = a * a - shift;
                    double beta = a * b;

                    double r = Math.Sqrt(alpha * alpha + beta * beta);
                    if (r < 1e-30) continue;
                    double cosT = alpha / r;
                    double sinT = beta / r;

                    ApplyGivensRotation(_V, i, i + 1, cosT, sinT);
                    ApplyGivensRotation(_U, i, i + 1, cosT, sinT);

                    _singularValues[i] = Math.Sqrt(a * a * cosT * cosT + 2 * a * b * cosT * sinT + b * b * sinT * sinT + c * c * sinT * sinT);
                    _singularValues[i + 1] = Math.Sqrt(a * a * sinT * sinT - 2 * a * b * cosT * sinT + b * b * cosT * cosT + c * c * cosT * cosT);

                    if (i + 1 < _n && i < _m)
                        A[i, i + 1] = 0;
                }
            }
        }

        /// <summary>
        /// 计算Wilkinson位移（加速QR迭代收敛）
        /// </summary>
        private double ComputeWilkinsonShift(DenseMatrix A)
        {
            if (_k < 2) return _singularValues[0] * _singularValues[0];

            double a = _singularValues[^2] * _singularValues[^2];
            double b = (_k - 1 < _n && _k - 2 < _m) ? A[_k - 2, _k - 1] : 0;
            double c = _singularValues[^1] * _singularValues[^1];

            double delta = (a - c) / 2.0;
            double sign = delta >= 0 ? 1 : -1;
            double denom = Math.Abs(delta) + Math.Sqrt(delta * delta + b * b);
            if (Math.Abs(denom) < 1e-30) return 0;
            return c - sign * b * b / denom;
        }

        /// <summary>
        /// 应用Givens旋转到矩阵的两列
        /// </summary>
        private static void ApplyGivensRotation(DenseMatrix M, int col1, int col2, double cosT, double sinT)
        {
            for (int i = 0; i < M.Rows; i++)
            {
                double m1 = M[i, col1];
                double m2 = M[i, col2];
                M[i, col1] = cosT * m1 + sinT * m2;
                M[i, col2] = -sinT * m1 + cosT * m2;
            }
        }

        /// <summary>
        /// 将奇异值按降序排列，并相应调整U和V的列
        /// </summary>
        private void SortSingularValues()
        {
            var indices = new int[_k];
            for (int i = 0; i < _k; i++) indices[i] = i;
            Array.Sort(indices, (a, b) => _singularValues[b].CompareTo(_singularValues[a]));

            var sortedSV = new double[_k];
            for (int i = 0; i < _k; i++)
                sortedSV[i] = _singularValues[indices[i]];
            Array.Copy(sortedSV, _singularValues, _k);

            var Ucopy = new DenseMatrix(_U.Rows, _U.Columns);
            var Vcopy = new DenseMatrix(_V.Rows, _V.Columns);
            for (int i = 0; i < _m; i++)
                for (int j = 0; j < _m; j++)
                    Ucopy[i, j] = _U[i, j];
            for (int i = 0; i < _n; i++)
                for (int j = 0; j < _n; j++)
                    Vcopy[i, j] = _V[i, j];

            for (int i = 0; i < _k; i++)
            {
                int srcCol = indices[i];
                for (int row = 0; row < _m; row++)
                    _U[row, i] = Ucopy[row, srcCol];
                for (int row = 0; row < _n; row++)
                    _V[row, i] = Vcopy[row, srcCol];
            }
        }

        /// <summary>
        /// 重建原始矩阵 A = U * Σ * V^T
        /// </summary>
        /// <returns>重建的矩阵</returns>
        public DenseMatrix Reconstruct()
        {
            var sigma = new DenseMatrix(_m, _n);
            for (int i = 0; i < _k; i++)
                sigma[i, i] = _singularValues[i];

            var US = _U * sigma;
            var VT = (DenseMatrix)_V.Transpose();
            return US * VT;
        }

        /// <summary>
        /// 伪逆矩阵 A^+ = V * Σ^+ * U^T
        /// </summary>
        /// <param name="tolerance">截断容差</param>
        /// <returns>伪逆矩阵</returns>
        public DenseMatrix PseudoInverse(double tolerance = 1e-10)
        {
            double threshold = tolerance * _singularValues[0];
            var sigmaPlus = new DenseMatrix(_n, _m);
            for (int i = 0; i < _k; i++)
            {
                if (_singularValues[i] > threshold)
                    sigmaPlus[i, i] = 1.0 / _singularValues[i];
            }

            var VS = _V * sigmaPlus;
            var UT = (DenseMatrix)_U.Transpose();
            return VS * UT;
        }

        /// <summary>
        /// 截断SVD近似（保留前r个奇异值）
        /// </summary>
        /// <param name="rank">保留的秩</param>
        /// <returns>近似矩阵</returns>
        public DenseMatrix TruncatedApproximation(int rank)
        {
            rank = Math.Max(1, Math.Min(rank, _k));
            var sigma = new DenseMatrix(rank, rank);
            for (int i = 0; i < rank; i++)
                sigma[i, i] = _singularValues[i];

            var Ur = new DenseMatrix(_m, rank);
            for (int i = 0; i < _m; i++)
                for (int j = 0; j < rank; j++)
                    Ur[i, j] = _U[i, j];

            var Vr = new DenseMatrix(_n, rank);
            for (int i = 0; i < _n; i++)
                for (int j = 0; j < rank; j++)
                    Vr[i, j] = _V[i, j];

            var VrT = (DenseMatrix)Vr.Transpose();
            return Ur * sigma * VrT;
        }
    }
}
