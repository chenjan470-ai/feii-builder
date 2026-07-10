using System.Numerics;

namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 精度级别枚举
    /// 参考 Blender 的三级精度策略：float→double→有理数
    /// 浮点运算失败时自动提升精度级别，保证计算可靠性
    /// </summary>
    public enum PrecisionLevel
    {
        /// <summary>单精度 float</summary>
        Single = 0,

        /// <summary>双精度 double</summary>
        Double = 1,

        /// <summary>有理数精确运算</summary>
        Rational = 2
    }

    /// <summary>
    /// 精度上下文，跟踪当前精度级别和升级历史
    /// 用于自适应精度运算中记录和传递精度状态
    /// </summary>
    public sealed class AdaptivePrecisionContext
    {
        private PrecisionLevel _currentLevel;

        /// <summary>当前精度级别</summary>
        public PrecisionLevel CurrentLevel => _currentLevel;

        /// <summary>精度升级次数</summary>
        public int UpgradeCount { get; private set; }

        /// <summary>当前精度容差，随精度级别提升而收紧</summary>
        public double CurrentTolerance => _currentLevel switch
        {
            PrecisionLevel.Single => GeometryMath.SingleEpsilon,
            PrecisionLevel.Double => GeometryMath.Epsilon,
            PrecisionLevel.Rational => 0.0,
            _ => GeometryMath.Epsilon
        };

        /// <summary>是否还能升级精度</summary>
        public bool CanUpgrade => _currentLevel < PrecisionLevel.Rational;

        /// <summary>默认上下文（Double级别）</summary>
        public static AdaptivePrecisionContext Default => new();

        /// <summary>
        /// 构造精度上下文，默认从 Double 级别开始
        /// </summary>
        /// <param name="initialLevel">初始精度级别（默认Double）</param>
        public AdaptivePrecisionContext(PrecisionLevel initialLevel = PrecisionLevel.Double)
        {
            _currentLevel = initialLevel;
            UpgradeCount = 0;
        }

        /// <summary>
        /// 升级精度级别（Single→Double→Rational）
        /// 已在最高级别时不再升级
        /// </summary>
        public void Upgrade()
        {
            if (!CanUpgrade) return;
            _currentLevel++;
            UpgradeCount++;
        }

        /// <summary>
        /// 重置到 Double 级别
        /// </summary>
        public void Reset()
        {
            _currentLevel = PrecisionLevel.Double;
            UpgradeCount = 0;
        }
    }

    /// <summary>
    /// 自适应精度运算
    /// 参考 Blender 的精度策略：浮点运算失败时自动提升到更高精度
    /// double 失败时使用有理数精确运算，保证几何计算的可靠性
    /// </summary>
    public static class AdaptivePrecision
    {
        /// <summary>
        /// 带回退的计算
        /// 先用 double 计算，如果结果无效（NaN/Inf/超出容差），升级到 Rational 重新计算
        /// </summary>
        /// <typeparam name="TResult">结果类型</typeparam>
        /// <param name="doubleFunc">double 精度计算函数，参数为容差</param>
        /// <param name="rationalFunc">Rational 精度计算函数</param>
        /// <param name="context">精度上下文</param>
        /// <param name="tolerance">容差阈值</param>
        /// <returns>计算结果和使用的精度级别</returns>
        public static (TResult result, PrecisionLevel usedLevel) ComputeWithFallback<TResult>(
            Func<double, TResult> doubleFunc,
            Func<Rational, Rational> rationalFunc,
            AdaptivePrecisionContext context,
            double tolerance)
        {
            ArgumentNullException.ThrowIfNull(doubleFunc);
            ArgumentNullException.ThrowIfNull(rationalFunc);
            ArgumentNullException.ThrowIfNull(context);

            if (tolerance < 0)
                tolerance = context.CurrentTolerance;

            // 先用 double 计算
            TResult doubleResult = doubleFunc(tolerance);

            // 检查结果是否有效
            if (IsResultValid(doubleResult, tolerance))
                return (doubleResult, PrecisionLevel.Double);

            // double 失败，升级到 Rational
            context.Upgrade();
            Rational rationalResult = rationalFunc(Rational.Zero);
            TResult finalResult = ConvertFromRational<TResult>(rationalResult);
            return (finalResult, PrecisionLevel.Rational);
        }

        /// <summary>
        /// 安全除法（自动升级精度）
        /// double 除法，如果 b 接近0（|b| &lt; ZeroTolerance），升级到 Rational 精确除法
        /// </summary>
        /// <param name="a">被除数</param>
        /// <param name="b">除数</param>
        /// <param name="context">精度上下文</param>
        /// <returns>除法结果</returns>
        public static double SafeDivide(double a, double b, AdaptivePrecisionContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // double 除法正常情况
            if (Math.Abs(b) >= GeometryMath.ZeroTolerance)
                return a / b;

            // b 接近零，升级到 Rational 精确除法
            context.Upgrade();

            // 将 double 转换为 Rational 进行精确除法
            // 使用有理分数近似：将 double 表示为分子/分母形式
            Rational ra = DoubleToRational(a);
            Rational rb = DoubleToRational(b);

            if (rb.IsZero)
                return double.NaN;

            Rational result = ra / rb;
            return result.DoubleValue;
        }

        /// <summary>
        /// 安全 2×2 线性方程组求解
        /// 先用 Cramer 法则 double 求解，如果行列式接近0，升级到 Rational 精确求解
        /// 方程组：a00*x0 + a01*x1 = b0, a10*x0 + a11*x1 = b1
        /// </summary>
        /// <param name="a00">系数矩阵[0,0]</param>
        /// <param name="a01">系数矩阵[0,1]</param>
        /// <param name="a10">系数矩阵[1,0]</param>
        /// <param name="a11">系数矩阵[1,1]</param>
        /// <param name="b0">右端项[0]</param>
        /// <param name="b1">右端项[1]</param>
        /// <param name="context">精度上下文</param>
        /// <returns>解向量 (x0, x1) 和使用的精度级别</returns>
        public static (double x0, double x1, PrecisionLevel level) SafeSolve2x2(
            double a00, double a01, double a10, double a11,
            double b0, double b1,
            AdaptivePrecisionContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // Cramer 法则：det = a00*a11 - a01*a10
            double det = a00 * a11 - a01 * a10;

            // 行列式足够大，double 精度足够
            if (Math.Abs(det) >= GeometryMath.ZeroTolerance)
            {
                double invDet = 1.0 / det;
                double x0 = (b0 * a11 - a01 * b1) * invDet;
                double x1 = (a00 * b1 - b0 * a10) * invDet;
                return (x0, x1, PrecisionLevel.Double);
            }

            // 行列式接近0，升级到 Rational 精确求解
            context.Upgrade();

            Rational ra00 = DoubleToRational(a00);
            Rational ra01 = DoubleToRational(a01);
            Rational ra10 = DoubleToRational(a10);
            Rational ra11 = DoubleToRational(a11);
            Rational rb0 = DoubleToRational(b0);
            Rational rb1 = DoubleToRational(b1);

            Rational[] solution = RationalMatrix.Solve2x2(ra00, ra01, ra10, ra11, rb0, rb1);
            return (solution[0].DoubleValue, solution[1].DoubleValue, PrecisionLevel.Rational);
        }

        /// <summary>
        /// 安全 3×3 线性方程组求解
        /// 先用高斯消元 double 求解，如果主元接近0，升级到 Rational 精确求解
        /// </summary>
        /// <param name="A">3×3 系数矩阵</param>
        /// <param name="b">长度为3的右端项</param>
        /// <param name="context">精度上下文</param>
        /// <returns>解向量和使用的精度级别</returns>
        public static (double[] x, PrecisionLevel level) SafeSolve3x3(
            double[,] A, double[] b, AdaptivePrecisionContext context)
        {
            ArgumentNullException.ThrowIfNull(A);
            ArgumentNullException.ThrowIfNull(b);
            ArgumentNullException.ThrowIfNull(context);

            if (A.GetLength(0) != 3 || A.GetLength(1) != 3)
                throw new ArgumentException("系数矩阵必须是 3×3。", nameof(A));
            if (b.Length != 3)
                throw new ArgumentException("右端项长度必须为 3。", nameof(b));

            // 先用高斯消元 double 求解
            double[]? doubleSolution = GaussianElimination3x3(A, b, out bool isDegenerate);

            if (!isDegenerate && doubleSolution is not null)
                return (doubleSolution, PrecisionLevel.Double);

            // 主元接近0，升级到 Rational 精确求解
            context.Upgrade();

            Rational[,] rA = new Rational[3, 3];
            Rational[] rb = new Rational[3];
            for (int i = 0; i < 3; i++)
            {
                rb[i] = DoubleToRational(b[i]);
                for (int j = 0; j < 3; j++)
                    rA[i, j] = DoubleToRational(A[i, j]);
            }

            Rational[] rationalSolution = RationalMatrix.Solve3x3(rA, rb);
            double[] result = new double[3];
            for (int i = 0; i < 3; i++)
                result[i] = rationalSolution[i].DoubleValue;

            return (result, PrecisionLevel.Rational);
        }

        /// <summary>
        /// 安全 2D 线段求交
        /// 先用 double 参数化方法求交，如果分母接近0，升级到 Rational 精确求交
        /// 线段1：p1→p2，线段2：p3→p4
        /// 使用参数化方法：p1 + t*(p2-p1) = p3 + u*(p4-p3)
        /// </summary>
        /// <param name="p1">线段1起点</param>
        /// <param name="p2">线段1终点</param>
        /// <param name="p3">线段2起点</param>
        /// <param name="p4">线段2终点</param>
        /// <param name="context">精度上下文</param>
        /// <returns>交点、是否成功、使用的精度级别</returns>
        public static (Point3d intersection, bool success, PrecisionLevel level) SafeIntersection2D(
            Point3d p1, Point3d p2, Point3d p3, Point3d p4,
            AdaptivePrecisionContext context)
        {
            ArgumentNullException.ThrowIfNull(context);

            // 参数化求交：p1 + t*(p2-p1) = p3 + u*(p4-p3)
            // 展开为2D（使用X,Y分量）：
            // (p2.X-p1.X)*t - (p4.X-p3.X)*u = p3.X-p1.X
            // (p2.Y-p1.Y)*t - (p4.Y-p3.Y)*u = p3.Y-p1.Y
            double dx1 = p2.X - p1.X;
            double dy1 = p2.Y - p1.Y;
            double dx2 = p4.X - p3.X;
            double dy2 = p4.Y - p3.Y;

            // 分母 = dx1*dy2 - dy1*dx2
            double denom = dx1 * dy2 - dy1 * dx2;

            if (Math.Abs(denom) >= GeometryMath.ZeroTolerance)
            {
                // double 精度足够
                double dx3 = p3.X - p1.X;
                double dy3 = p3.Y - p1.Y;
                double t = (dx3 * dy2 - dy3 * dx2) / denom;

                Point3d intersection = new Point3d(
                    p1.X + t * dx1,
                    p1.Y + t * dy1,
                    p1.Z + t * (p2.Z - p1.Z));

                return (intersection, true, PrecisionLevel.Double);
            }

            // 分母接近0，线段近似平行，升级到 Rational 精确求交
            context.Upgrade();

            Rational rdx1 = DoubleToRational(dx1);
            Rational rdy1 = DoubleToRational(dy1);
            Rational rdx2 = DoubleToRational(dx2);
            Rational rdy2 = DoubleToRational(dy2);

            Rational rDenom = rdx1 * rdy2 - rdy1 * rdx2;

            if (rDenom.IsZero)
                return (Point3d.Unset, false, PrecisionLevel.Rational);

            Rational rdx3 = DoubleToRational(p3.X - p1.X);
            Rational rdy3 = DoubleToRational(p3.Y - p1.Y);

            Rational rT = (rdx3 * rdy2 - rdy3 * rdx2) / rDenom;

            Rational rX = DoubleToRational(p1.X) + rT * rdx1;
            Rational rY = DoubleToRational(p1.Y) + rT * rdy1;
            Rational rZ = DoubleToRational(p1.Z) + rT * DoubleToRational(p2.Z - p1.Z);

            Point3d rationalIntersection = new Point3d(rX.DoubleValue, rY.DoubleValue, rZ.DoubleValue);
            return (rationalIntersection, true, PrecisionLevel.Rational);
        }

        /// <summary>
        /// 在指定精度级别求值
        /// 根据精度级别选择对应的求值函数
        /// </summary>
        /// <param name="doubleEvaluator">double 精度求值函数</param>
        /// <param name="rationalEvaluator">Rational 精度求值函数</param>
        /// <param name="level">目标精度级别</param>
        /// <returns>求值结果（转换为 double）</returns>
        public static double EvaluateAtPrecision(
            Func<double> doubleEvaluator,
            Func<Rational> rationalEvaluator,
            PrecisionLevel level)
        {
            ArgumentNullException.ThrowIfNull(doubleEvaluator);
            ArgumentNullException.ThrowIfNull(rationalEvaluator);

            return level switch
            {
                PrecisionLevel.Rational => rationalEvaluator().DoubleValue,
                _ => doubleEvaluator()
            };
        }

        #region 私有辅助方法

        /// <summary>
        /// 检查计算结果是否有效
        /// 对 double 类型检查 NaN/Inf；对其他类型始终视为有效
        /// </summary>
        private static bool IsResultValid<TResult>(TResult result, double tolerance)
        {
            if (result is double d)
                return GeometryMath.IsValidDouble(d);
            return true;
        }

        /// <summary>
        /// 从 Rational 转换为目标类型
        /// 支持 double 和 Rational 类型
        /// </summary>
        private static TResult ConvertFromRational<TResult>(Rational rational)
        {
            if (typeof(TResult) == typeof(double))
                return (TResult)(object)rational.DoubleValue;
            if (typeof(TResult) == typeof(Rational))
                return (TResult)(object)rational;
            if (typeof(TResult) == typeof(float))
                return (TResult)(object)(float)rational.DoubleValue;

            throw new NotSupportedException($"不支持从 Rational 转换到 {typeof(TResult).Name}。");
        }

        /// <summary>
        /// 将 double 转换为 Rational
        /// 使用连分数展开法将有理近似表示为精确分数
        /// 限制最大分母为 10^12 以控制分子分母大小
        /// </summary>
        /// <param name="value">双精度值</param>
        /// <returns>近似有理数</returns>
        internal static Rational DoubleToRational(double value)
        {
            if (double.IsNaN(value))
                return Rational.Zero;
            if (double.IsPositiveInfinity(value))
                return new Rational(long.MaxValue);
            if (double.IsNegativeInfinity(value))
                return new Rational(long.MinValue);

            // 处理零
            if (value == 0.0)
                return Rational.Zero;

            // 使用连分数展开法（Continued Fraction Expansion）
            // 将 double 精确表示为分数，限制分母大小
            const long maxDenominator = 1_000_000_000_000; // 10^12

            long sign = value < 0 ? -1 : 1;
            double absValue = Math.Abs(value);

            // 整数部分和分数部分
            long integerPart = (long)absValue;
            double fractionalPart = absValue - integerPart;

            if (fractionalPart < 1e-15)
                return new Rational(sign * integerPart);

            // 连分数展开
            long p0 = 1, q0 = 0; // 前一个收敛分数的分子分母
            long p1 = integerPart, q1 = 1; // 当前收敛分数的分子分母

            double remaining = fractionalPart;

            for (int i = 0; i < 30; i++) // 最多30次迭代
            {
                if (remaining < 1e-15)
                    break;

                double invRemaining = 1.0 / remaining;
                long a = (long)invRemaining; // 连分数的下一项
                remaining = invRemaining - a;

                if (remaining < 1e-15 && a == 0)
                    break;

                // 计算新的收敛分数
                long p2 = a * p1 + p0;
                long q2 = a * q1 + q0;

                // 检查分母是否超出限制
                if (q2 > maxDenominator || p2 > long.MaxValue / 2)
                    break;

                // 检查收敛精度
                double approxValue = (double)p2 / q2;
                if (Math.Abs(approxValue - absValue) < 1e-15)
                {
                    p1 = p2;
                    q1 = q2;
                    break;
                }

                p0 = p1; q0 = q1;
                p1 = p2; q1 = q2;
            }

            return new Rational(sign * p1, q1);
        }

        /// <summary>
        /// 3×3 高斯消元法（列主元）
        /// 返回解向量，如果主元接近0则标记为退化
        /// </summary>
        /// <param name="A">3×3 系数矩阵</param>
        /// <param name="b">右端项</param>
        /// <param name="isDegenerate">是否退化（主元接近0）</param>
        /// <returns>解向量，退化时返回 null</returns>
        private static double[]? GaussianElimination3x3(double[,] A, double[] b, out bool isDegenerate)
        {
            isDegenerate = false;
            const int n = 3;

            // 构建增广矩阵
            double[,] aug = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    aug[i, j] = A[i, j];
                aug[i, n] = b[i];
            }

            // 列主元高斯消元
            for (int col = 0; col < n; col++)
            {
                // 寻找列主元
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

                // 主元接近0，标记为退化
                if (maxVal < GeometryMath.ZeroTolerance)
                {
                    isDegenerate = true;
                    return null;
                }

                // 交换行
                if (maxRow != col)
                {
                    for (int j = 0; j <= n; j++)
                        (aug[col, j], aug[maxRow, j]) = (aug[maxRow, j], aug[col, j]);
                }

                // 消元
                double pivot = aug[col, col];
                for (int j = col; j <= n; j++)
                    aug[col, j] /= pivot;

                for (int row = 0; row < n; row++)
                {
                    if (row == col) continue;
                    double factor = aug[row, col];
                    for (int j = col; j <= n; j++)
                        aug[row, j] -= factor * aug[col, j];
                }
            }

            // 读取解
            double[] x = new double[n];
            for (int i = 0; i < n; i++)
                x[i] = aug[i, n];

            return x;
        }

        #endregion
    }

    /// <summary>
    /// 有理数矩阵运算
    /// 用于自适应精度运算中的精确求解阶段
    /// 所有运算基于 Rational 结构体，保证精确性
    /// </summary>
    public static class RationalMatrix
    {
        /// <summary>
        /// 计算 2×2 有理数矩阵的行列式
        /// det = a00*a11 - a01*a10
        /// </summary>
        /// <param name="a00">矩阵[0,0]</param>
        /// <param name="a01">矩阵[0,1]</param>
        /// <param name="a10">矩阵[1,0]</param>
        /// <param name="a11">矩阵[1,1]</param>
        /// <returns>行列式值</returns>
        public static Rational Determinant2x2(Rational a00, Rational a01, Rational a10, Rational a11)
        {
            return a00 * a11 - a01 * a10;
        }

        /// <summary>
        /// 计算 3×3 有理数矩阵的行列式
        /// 使用第一行展开（Laplace展开）
        /// det = m[0,0]*(m[1,1]*m[2,2]-m[1,2]*m[2,1])
        ///     - m[0,1]*(m[1,0]*m[2,2]-m[1,2]*m[2,0])
        ///     + m[0,2]*(m[1,0]*m[2,1]-m[1,1]*m[2,0])
        /// </summary>
        /// <param name="m">3×3 有理数矩阵</param>
        /// <returns>行列式值</returns>
        /// <exception cref="ArgumentException">矩阵维度不是 3×3</exception>
        public static Rational Determinant3x3(Rational[,] m)
        {
            ArgumentNullException.ThrowIfNull(m);
            if (m.GetLength(0) != 3 || m.GetLength(1) != 3)
                throw new ArgumentException("矩阵必须是 3×3。", nameof(m));

            // 第一行展开
            Rational c00 = m[1, 1] * m[2, 2] - m[1, 2] * m[2, 1];
            Rational c01 = m[1, 0] * m[2, 2] - m[1, 2] * m[2, 0];
            Rational c02 = m[1, 0] * m[2, 1] - m[1, 1] * m[2, 0];

            return m[0, 0] * c00 - m[0, 1] * c01 + m[0, 2] * c02;
        }

        /// <summary>
        /// 求解 2×2 有理数线性方程组（Cramer 法则）
        /// 方程组：a00*x0 + a01*x1 = b0, a10*x0 + a11*x1 = b1
        /// </summary>
        /// <param name="a00">系数矩阵[0,0]</param>
        /// <param name="a01">系数矩阵[0,1]</param>
        /// <param name="a10">系数矩阵[1,0]</param>
        /// <param name="a11">系数矩阵[1,1]</param>
        /// <param name="b0">右端项[0]</param>
        /// <param name="b1">右端项[1]</param>
        /// <returns>长度为2的解向量</returns>
        /// <exception cref="InvalidOperationException">行列式为零，方程组无唯一解</exception>
        public static Rational[] Solve2x2(Rational a00, Rational a01, Rational a10, Rational a11, Rational b0, Rational b1)
        {
            Rational det = Determinant2x2(a00, a01, a10, a11);

            if (det.IsZero)
                throw new InvalidOperationException("2×2 方程组行列式为零，无唯一解。");

            // Cramer 法则
            Rational x0 = (b0 * a11 - a01 * b1) / det;
            Rational x1 = (a00 * b1 - b0 * a10) / det;

            return [x0, x1];
        }

        /// <summary>
        /// 求解 3×3 有理数线性方程组（高斯消元法）
        /// 使用完全主元选取的高斯消元，保证数值稳定性
        /// </summary>
        /// <param name="A">3×3 系数矩阵</param>
        /// <param name="b">长度为3的右端项</param>
        /// <returns>长度为3的解向量</returns>
        /// <exception cref="ArgumentException">矩阵或向量维度不正确</exception>
        /// <exception cref="InvalidOperationException">矩阵奇异，方程组无唯一解</exception>
        public static Rational[] Solve3x3(Rational[,] A, Rational[] b)
        {
            ArgumentNullException.ThrowIfNull(A);
            ArgumentNullException.ThrowIfNull(b);

            if (A.GetLength(0) != 3 || A.GetLength(1) != 3)
                throw new ArgumentException("系数矩阵必须是 3×3。", nameof(A));
            if (b.Length != 3)
                throw new ArgumentException("右端项长度必须为 3。", nameof(b));

            const int n = 3;

            // 构建增广矩阵 [A|b]
            Rational[,] aug = new Rational[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    aug[i, j] = A[i, j];
                aug[i, n] = b[i];
            }

            // 记录列交换的映射，用于最终还原解的顺序
            int[] colMapping = [0, 1, 2];

            // 高斯消元（列主元选取）
            for (int col = 0; col < n; col++)
            {
                // 寻找列主元（当前列中绝对值最大的元素）
                int maxRow = col;
                Rational maxVal = Rational.Abs(aug[col, col]);
                for (int row = col + 1; row < n; row++)
                {
                    Rational absVal = Rational.Abs(aug[row, col]);
                    if (absVal > maxVal)
                    {
                        maxVal = absVal;
                        maxRow = row;
                    }
                }

                // 如果列主元为零，尝试列交换
                if (maxVal.IsZero)
                {
                    // 在剩余列中寻找非零元素
                    bool foundPivot = false;
                    for (int searchCol = col + 1; searchCol < n; searchCol++)
                    {
                        for (int row = col; row < n; row++)
                        {
                            if (!aug[row, searchCol].IsZero)
                            {
                                // 交换列 col 和 searchCol
                                for (int r = 0; r < n; r++)
                                    (aug[r, col], aug[r, searchCol]) = (aug[r, searchCol], aug[r, col]);

                                // 记录列交换
                                (colMapping[col], colMapping[searchCol]) = (colMapping[searchCol], colMapping[col]);

                                // 重新寻找行主元
                                maxRow = col;
                                maxVal = Rational.Abs(aug[col, col]);
                                for (int mr = col + 1; mr < n; mr++)
                                {
                                    Rational av = Rational.Abs(aug[mr, col]);
                                    if (av > maxVal)
                                    {
                                        maxVal = av;
                                        maxRow = mr;
                                    }
                                }

                                foundPivot = true;
                                break;
                            }
                        }
                        if (foundPivot) break;
                    }

                    if (!foundPivot)
                        throw new InvalidOperationException("3×3 方程组矩阵奇异，无唯一解。");
                }

                // 交换行
                if (maxRow != col)
                {
                    for (int j = 0; j <= n; j++)
                        (aug[col, j], aug[maxRow, j]) = (aug[maxRow, j], aug[col, j]);
                }

                // 消元：将当前列下方的元素清零
                Rational pivot = aug[col, col];
                for (int row = col + 1; row < n; row++)
                {
                    Rational factor = aug[row, col] / pivot;
                    aug[row, col] = Rational.Zero;
                    for (int j = col + 1; j <= n; j++)
                        aug[row, j] -= factor * aug[col, j];
                }
            }

            // 回代求解
            Rational[] x = new Rational[n];
            for (int i = n - 1; i >= 0; i--)
            {
                Rational sum = aug[i, n];
                for (int j = i + 1; j < n; j++)
                    sum -= aug[i, j] * x[j];

                if (aug[i, i].IsZero)
                    throw new InvalidOperationException("3×3 方程组矩阵奇异，无唯一解。");

                x[i] = sum / aug[i, i];
            }

            // 还原列交换的顺序
            Rational[] result = new Rational[n];
            for (int i = 0; i < n; i++)
                result[colMapping[i]] = x[i];

            return result;
        }
    }
}
