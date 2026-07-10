namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// B样条基函数计算类
    /// 实现 The NURBS Book (Piegl & Tiller) 中的核心算法
    /// 提供基函数及其导数的计算功能
    ///
    /// 核心算法：
    /// - 算法 A2.1: FindSpan - 查找参数所在的节点区间
    /// - 算法 A2.2: BasisFunctions - 计算 B 样条基函数值
    /// - 算法 A2.3: DerivativeBasisFunctions - 计算基函数的导数
    ///
    /// B样条基函数性质：
    /// 1. 局部支撑性：每个基函数仅在有限区间内非零
    /// 2. 非负性：所有基函数值均大于等于零
    /// 3. 单位分解性：同一参数处所有基函数值之和为1
    /// 4. 连续性：基函数的连续性取决于节点重数
    /// </summary>
    public static class BSplineBasis
    {
        /// <summary>数值计算容差，用于判断分母是否接近零</summary>
        private const double Epsilon = 2.22e-16;

        #region 算法 A2.1 - 查找节点区间

        /// <summary>
        /// 查找参数u所在的节点区间索引（算法 A2.1）
        /// 使用二分查找算法，时间复杂度 O(log n)
        /// </summary>
        /// <param name="degree">B样条阶数</param>
        /// <param name="u">参数值</param>
        /// <param name="knots">节点向量，必须是非递减序列</param>
        /// <returns>节点区间索引span，使得 knots[span] ≤ u ＜ knots[span+1]</returns>
        public static int FindSpan(int degree, double u, IReadOnlyList<double> knots)
        {
            if (knots is null || knots.Count < 2)
                return 0;

            int n = knots.Count - degree - 2;

            // 参数超出右端点时返回最后一个有效区间
            if (u >= knots[n + 1])
                return n;

            // 参数低于左端点时返回第一个有效区间
            if (u <= knots[degree])
                return degree;

            // 二分查找
            int low = degree;
            int high = n + 1;
            int mid = (low + high) / 2;

            while (u < knots[mid] || u >= knots[mid + 1])
            {
                if (u < knots[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }

            return mid;
        }

        /// <summary>
        /// 查找参数u所在的节点区间索引（带外推选项）
        /// </summary>
        /// <param name="degree">B样条阶数</param>
        /// <param name="u">参数值</param>
        /// <param name="knots">节点向量</param>
        /// <param name="allowExtrapolation">是否允许外推</param>
        /// <returns>节点区间索引</returns>
        public static int FindSpan(int degree, double u, IReadOnlyList<double> knots, bool allowExtrapolation)
        {
            if (!allowExtrapolation)
            {
                double min = knots[degree];
                double max = knots[knots.Count - degree - 1];

                if (u <= min)
                    return degree;
                if (u >= max)
                    return knots.Count - degree - 2;
            }

            return FindSpan(degree, u, knots);
        }

        #endregion

        #region 算法 A2.2 - 计算基函数值

        /// <summary>
        /// 计算B样条基函数值（算法 A2.2）
        /// 实现 Cox-de Boor 递推公式：
        /// N_{i,0}(u) = { 1, if u_i ≤ u ＜ u_{i+1}; 0, otherwise }
        /// N_{i,p}(u) = (u - u_i)/(u_{i+p} - u_i) * N_{i,p-1}(u) + (u_{i+p+1} - u)/(u_{i+p+1} - u_{i+1}) * N_{i+1,p-1}(u)
        ///
        /// 使用left[]和right[]数组存储递推中间值，避免重复计算
        /// 处理分母为零的情况，确保数值稳定性
        /// </summary>
        /// <param name="span">节点区间索引，由FindSpan返回</param>
        /// <param name="u">参数值</param>
        /// <param name="degree">B样条阶数</param>
        /// <param name="knots">节点向量</param>
        /// <returns>基函数值数组N[0..degree]，N[i] = N_{span-degree+i,degree}(u)</returns>
        public static double[] BasisFunctions(int span, double u, int degree, IReadOnlyList<double> knots)
        {
            double[] N = new double[degree + 1];
            double[] left = new double[degree + 1];
            double[] right = new double[degree + 1];

            N[0] = 1.0;

            for (int j = 1; j <= degree; j++)
            {
                left[j] = u - knots[span + 1 - j];
                right[j] = knots[span + j] - u;

                double saved = 0.0;

                for (int r = 0; r < j; r++)
                {
                    double denominator = right[r + 1] + left[j - r];

                    if (Math.Abs(denominator) > Epsilon)
                    {
                        double temp = N[r] / denominator;
                        N[r] = saved + right[r + 1] * temp;
                        saved = left[j - r] * temp;
                    }
                    else
                    {
                        N[r] = saved;
                        saved = 0.0;
                    }
                }

                N[j] = saved;
            }

            return N;
        }

        /// <summary>
        /// 计算所有非零基函数值（简化接口）
        /// 自动查找span并计算基函数
        /// </summary>
        /// <param name="u">参数值</param>
        /// <param name="degree">B样条阶数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="span">输出的节点区间索引</param>
        /// <returns>基函数值数组</returns>
        public static double[] BasisFunctions(double u, int degree, IReadOnlyList<double> knots, out int span)
        {
            span = FindSpan(degree, u, knots);
            return BasisFunctions(span, u, degree, knots);
        }

        #endregion

        #region 算法 A2.3 - 计算基函数导数

        /// <summary>
        /// 计算B样条基函数的所有导数（算法 A2.3）
        ///
        /// 返回值说明：
        /// - ders[0][i] = N_{span-p+i,p}^{(0)}(u)（函数值）
        /// - ders[1][i] = N_{span-p+i,p}^{(1)}(u)（一阶导数）
        /// - ders[k][i] = N_{span-p+i,p}^{(k)}(u)（k阶导数）
        ///
        /// 算法原理：
        /// 1. 首先计算所有低阶基函数值（0阶到p阶）
        /// 2. 利用差分公式计算各阶导数
        /// 当k > p时，所有k阶导数为零
        /// </summary>
        /// <param name="span">节点区间索引</param>
        /// <param name="u">参数值</param>
        /// <param name="degree">B样条阶数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="derivativeOrder">导数阶数（0表示函数值本身）</param>
        /// <returns>二维数组ders[k][i]，ders[k][i]表示第k阶导数在第i个基函数处的值</returns>
        public static double[][] DerivativeBasisFunctions(int span, double u, int degree, IReadOnlyList<double> knots, int derivativeOrder)
        {
            int maxOrder = Math.Min(derivativeOrder, degree);
            double[][] ders = new double[maxOrder + 1][];
            for (int k = 0; k <= maxOrder; k++)
                ders[k] = new double[degree + 1];

            // 计算所有低阶基函数值，存储在ndu中
            double[][] ndu = new double[degree + 1][];
            for (int i = 0; i <= degree; i++)
                ndu[i] = new double[degree + 1];

            double[] left = new double[degree + 1];
            double[] right = new double[degree + 1];

            ndu[0][0] = 1.0;

            for (int j = 1; j <= degree; j++)
            {
                left[j] = u - knots[span + 1 - j];
                right[j] = knots[span + j] - u;

                double saved = 0.0;

                for (int r = 0; r < j; r++)
                {
                    ndu[j][r] = right[r + 1] + left[j - r];

                    double denominator = ndu[j][r];
                    double temp;

                    if (Math.Abs(denominator) > Epsilon)
                        temp = ndu[r][j - 1] / denominator;
                    else
                        temp = 0.0;

                    ndu[r][j] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }

                ndu[j][j] = saved;
            }

            // 0阶导数 = 函数值本身
            for (int j = 0; j <= degree; j++)
                ders[0][j] = ndu[j][degree];

            // 使用差分公式计算各阶导数
            double[][] a = new double[2][];
            a[0] = new double[degree + 1];
            a[1] = new double[degree + 1];

            for (int r = 0; r <= degree; r++)
            {
                int s1 = 0;
                int s2 = 1;
                a[0][0] = 1.0;

                for (int k = 1; k <= maxOrder; k++)
                {
                    double d = 0.0;
                    int rk = r - k;
                    int pk = degree - k;

                    if (r >= k)
                    {
                        a[s2][0] = a[s1][0] / ndu[pk + 1][rk];
                        d = a[s2][0] * ndu[rk][pk];
                    }

                    int j1, j2;

                    if (rk >= -1)
                        j1 = 1;
                    else
                        j1 = -rk;

                    if (r - 1 <= pk)
                        j2 = k - 1;
                    else
                        j2 = degree - r;

                    for (int j = j1; j <= j2; j++)
                    {
                        double denominator = ndu[pk + 1][rk + j];

                        if (Math.Abs(denominator) > Epsilon)
                            a[s2][j] = (a[s1][j] - a[s1][j - 1]) / denominator;
                        else
                            a[s2][j] = 0.0;

                        d += a[s2][j] * ndu[rk + j][pk];
                    }

                    if (r <= pk)
                    {
                        double denominator = ndu[pk + 1][r];

                        if (Math.Abs(denominator) > Epsilon)
                            a[s2][k] = -a[s1][k - 1] / denominator;
                        else
                            a[s2][k] = 0.0;

                        d += a[s2][k] * ndu[r][pk];
                    }

                    ders[k][r] = d;

                    // 交换s1和s2
                    (s1, s2) = (s2, s1);
                }
            }

            // 乘以阶乘因子
            int rFactorial = degree;
            for (int k = 1; k <= maxOrder; k++)
            {
                for (int j = 0; j <= degree; j++)
                    ders[k][j] *= rFactorial;
                rFactorial *= (degree - k);
            }

            return ders;
        }

        /// <summary>
        /// 计算基函数导数（二维数组返回版本）
        /// </summary>
        /// <param name="span">节点区间索引</param>
        /// <param name="u">参数值</param>
        /// <param name="degree">B样条阶数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="derivativeOrder">导数阶数</param>
        /// <returns>二维数组ders[k,i]，ders[k,i]表示第k阶导数在第i个基函数处的值</returns>
        public static double[,] DerivativeBasisFunctionsArray(int span, double u, int degree, IReadOnlyList<double> knots, int derivativeOrder)
        {
            int maxOrder = Math.Min(derivativeOrder, degree);
            double[][] jaggedDers = DerivativeBasisFunctions(span, u, degree, knots, maxOrder);

            double[,] ders = new double[maxOrder + 1, degree + 1];
            for (int k = 0; k <= maxOrder; k++)
            {
                for (int i = 0; i <= degree; i++)
                    ders[k, i] = jaggedDers[k][i];
            }

            return ders;
        }

        #endregion
    }
}
