namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 共轭梯度法求解器
    /// 用于求解对称正定稀疏线性方程组 Ax = b
    /// 支持预条件（对角预条件/Jacobi预条件）和收敛监控
    /// 优先使用 CSR 格式，字典格式自动转换为 CSR 后求解
    /// </summary>
    public class SparseSymmetricCG
    {
        private readonly int _maxIterations;
        private readonly double _tolerance;
        private readonly bool _usePreconditioner;
        private double[]? _preconditioner;

        /// <summary>最大迭代次数</summary>
        public int MaxIterations => _maxIterations;

        /// <summary>收敛容差</summary>
        public double Tolerance => _tolerance;

        /// <summary>是否使用预条件</summary>
        public bool UsePreconditioner => _usePreconditioner;

        /// <summary>最近一次求解的迭代次数</summary>
        public int IterationCount { get; private set; }

        /// <summary>最近一次求解的残差</summary>
        public double Residual { get; private set; }

        /// <summary>是否收敛</summary>
        public bool HasConverged { get; private set; }

        /// <summary>
        /// 构造共轭梯度求解器
        /// </summary>
        /// <param name="maxIterations">最大迭代次数</param>
        /// <param name="tolerance">收敛容差（相对残差）</param>
        /// <param name="usePreconditioner">是否使用Jacobi预条件</param>
        public SparseSymmetricCG(int maxIterations = 1000, double tolerance = 1e-10, bool usePreconditioner = true)
        {
            _maxIterations = Math.Max(1, maxIterations);
            _tolerance = Math.Max(1e-15, tolerance);
            _usePreconditioner = usePreconditioner;
        }

        /// <summary>
        /// 求解稀疏对称正定方程组 Ax = b
        /// 将字典格式转换为 CSR 格式后求解，统一走 CSR 快速路径
        /// </summary>
        /// <param name="A">对称正定稀疏矩阵（字典格式）</param>
        /// <param name="b">右端向量</param>
        /// <returns>解向量x</returns>
        public DenseVector Solve(SparseMatrix A, DenseVector b)
        {
            ArgumentNullException.ThrowIfNull(A);
            ArgumentNullException.ThrowIfNull(b);
            if (!A.IsSquare)
                throw new ArgumentException("矩阵必须为方阵");
            if (A.Rows != b.Length)
                throw new ArgumentException("矩阵行数与向量长度不匹配");

            // 将字典格式转换为 CSR 格式，走快速路径
            var csr = ConvertToCSR(A);
            return SolveCSR(csr, b);
        }

        /// <summary>
        /// 求解CSR格式稀疏方程组
        /// </summary>
        /// <param name="A">CSR格式稀疏矩阵</param>
        /// <param name="b">右端向量</param>
        /// <returns>解向量x</returns>
        public DenseVector Solve(PackedSparseMatrix A, DenseVector b)
        {
            ArgumentNullException.ThrowIfNull(A);
            ArgumentNullException.ThrowIfNull(b);
            if (!A.IsSquare)
                throw new ArgumentException("矩阵必须为方阵");
            if (A.Rows != b.Length)
                throw new ArgumentException("矩阵行数与向量长度不匹配");

            return SolveCSR(A, b);
        }

        /// <summary>
        /// 核心CG求解方法，统一走 CSR 快速路径
        /// </summary>
        /// <param name="A">CSR格式稀疏矩阵</param>
        /// <param name="b">右端向量</param>
        /// <returns>解向量x</returns>
        private DenseVector SolveCSR(PackedSparseMatrix A, DenseVector b)
        {
            int n = A.Rows;
            var x = new DenseVector(n);

            if (_usePreconditioner)
                BuildPreconditionerCSRDirect(A);

            // r = b - A*x（初始 x=0，所以 r=b）
            var r = new DenseVector(b.Length);
            for (int i = 0; i < b.Length; i++)
                r[i] = b[i];

            var z = ApplyPreconditioner(r);
            var p = new DenseVector(z.Length);
            for (int i = 0; i < z.Length; i++)
                p[i] = z[i];

            double rz = DotProduct(r, z);
            double bNormSq = DotProduct(b, b);
            if (bNormSq < 1e-30)
            {
                IterationCount = 0;
                Residual = 0;
                HasConverged = true;
                return x;
            }

            for (int iter = 0; iter < _maxIterations; iter++)
            {
                // Ap = A * p（CSR 快速 SpMV）
                var Ap = SpMV_CSR(A, p);
                double pAp = DotProduct(p, Ap);

                if (Math.Abs(pAp) < 1e-30)
                {
                    IterationCount = iter;
                    HasConverged = true;
                    Residual = 0;
                    return x;
                }

                double alpha = rz / pAp;

                // x += alpha * p; r -= alpha * Ap
                for (int i = 0; i < n; i++)
                {
                    x[i] += alpha * p[i];
                    r[i] -= alpha * Ap[i];
                }

                double rNormSq = DotProduct(r, r);
                double relRes = Math.Sqrt(rNormSq / bNormSq);

                if (relRes < _tolerance)
                {
                    IterationCount = iter + 1;
                    Residual = relRes;
                    HasConverged = true;
                    return x;
                }

                var zNew = ApplyPreconditioner(r);
                double rzNew = DotProduct(r, zNew);
                double beta = rzNew / rz;

                for (int i = 0; i < n; i++)
                    p[i] = zNew[i] + beta * p[i];

                rz = rzNew;
            }

            IterationCount = _maxIterations;
            Residual = Math.Sqrt(DotProduct(r, r) / bNormSq);
            HasConverged = false;
            return x;
        }

        /// <summary>
        /// 求解多右端项稀疏对称正定方程组 AX = B
        /// </summary>
        /// <param name="A">CSR格式稀疏矩阵</param>
        /// <param name="B">右端向量数组</param>
        /// <returns>解向量数组</returns>
        public DenseVector[] SolveMultipleRHS(PackedSparseMatrix A, DenseVector[] B)
        {
            ArgumentNullException.ThrowIfNull(A);
            ArgumentNullException.ThrowIfNull(B);

            var results = new DenseVector[B.Length];
            for (int i = 0; i < B.Length; i++)
            {
                results[i] = Solve(A, B[i]);
            }
            return results;
        }

        /// <summary>
        /// CSR 格式稀疏矩阵-向量乘法 y = A*x
        /// 直接访问内部数组，避免属性访问开销
        /// </summary>
        private static DenseVector SpMV_CSR(PackedSparseMatrix A, DenseVector x)
        {
            int rows = A.Rows;
            var y = new DenseVector(rows);

            for (int i = 0; i < rows; i++)
            {
                double sum = 0;
                var nonZeros = A.GetRowNonZeros(i);
                foreach (var (Col, Value) in nonZeros)
                    sum += Value * x[Col];
                y[i] = sum;
            }

            return y;
        }

        /// <summary>
        /// 将字典格式 SparseMatrix 转换为 CSR 格式 PackedSparseMatrix
        /// </summary>
        private static PackedSparseMatrix ConvertToCSR(SparseMatrix A)
        {
            int n = A.Rows;
            // 先收集所有非零元素
            var rowIndices = new List<int>();
            var colIndices = new List<int>();
            var values = new List<double>();

            // SparseMatrix 只存储上三角，需要展开为完整矩阵
            for (int i = 0; i < n; i++)
            {
                for (int j = i; j < n; j++)
                {
                    double val = A[i, j];
                    if (Math.Abs(val) > 1e-15)
                    {
                        rowIndices.Add(i);
                        colIndices.Add(j);
                        values.Add(val);
                        if (i != j)
                        {
                            rowIndices.Add(j);
                            colIndices.Add(i);
                            values.Add(val);
                        }
                    }
                }
            }

            return new PackedSparseMatrix(n, n,
                rowIndices.ToArray(), colIndices.ToArray(), values.ToArray());
        }

        /// <summary>
        /// 向量点积
        /// </summary>
        private static double DotProduct(DenseVector a, DenseVector b)
        {
            double sum = 0;
            int n = a.Length;
            for (int i = 0; i < n; i++)
                sum += a[i] * b[i];
            return sum;
        }

        /// <summary>
        /// 构建 CSR 矩阵的 Jacobi 预条件器（对角线的逆）
        /// </summary>
        private void BuildPreconditionerCSRDirect(PackedSparseMatrix A)
        {
            _preconditioner = new double[A.Rows];
            for (int i = 0; i < A.Rows; i++)
            {
                double diag = A[i, i];
                _preconditioner[i] = Math.Abs(diag) > 1e-15 ? 1.0 / diag : 1.0;
            }
        }

        /// <summary>
        /// 应用预条件器 z = M^{-1} * r
        /// </summary>
        private DenseVector ApplyPreconditioner(DenseVector r)
        {
            if (!_usePreconditioner || _preconditioner is null)
                return r;

            var z = new DenseVector(r.Length);
            for (int i = 0; i < r.Length; i++)
                z[i] = _preconditioner[i] * r[i];
            return z;
        }
    }
}
