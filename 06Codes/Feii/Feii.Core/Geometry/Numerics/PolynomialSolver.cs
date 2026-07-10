using System;

namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// 多项式根，表示一个实根或复根
    /// </summary>
    public readonly struct PolynomialRoot : IEquatable<PolynomialRoot>
    {
        /// <summary>实部</summary>
        public double RealPart { get; }

        /// <summary>虚部</summary>
        public double ImaginaryPart { get; }

        /// <summary>是否为实根（虚部接近0）</summary>
        public bool IsReal => Math.Abs(ImaginaryPart) < 1e-10;

        /// <summary>实根值（仅IsReal时有意义）</summary>
        public double RealValue => RealPart;

        /// <summary>
        /// 构造多项式根
        /// </summary>
        /// <param name="realPart">实部</param>
        /// <param name="imaginaryPart">虚部</param>
        private PolynomialRoot(double realPart, double imaginaryPart)
        {
            RealPart = realPart;
            ImaginaryPart = imaginaryPart;
        }

        /// <summary>
        /// 创建实根
        /// </summary>
        /// <param name="r">实根值</param>
        /// <returns>实根</returns>
        public static PolynomialRoot Real(double r) => new(r, 0.0);

        /// <summary>
        /// 创建复根
        /// </summary>
        /// <param name="re">实部</param>
        /// <param name="im">虚部</param>
        /// <returns>复根</returns>
        public static PolynomialRoot Complex(double re, double im) => new(re, im);

        /// <summary>取共轭复根</summary>
        public PolynomialRoot Conjugate => new(RealPart, -ImaginaryPart);

        /// <summary>模</summary>
        public double Magnitude => Math.Sqrt(RealPart * RealPart + ImaginaryPart * ImaginaryPart);

        public bool Equals(PolynomialRoot other) =>
            Math.Abs(RealPart - other.RealPart) < 1e-12 &&
            Math.Abs(ImaginaryPart - other.ImaginaryPart) < 1e-12;

        public override bool Equals(object? obj) => obj is PolynomialRoot other && Equals(other);

        public override int GetHashCode() => HashCode.Combine(RealPart, ImaginaryPart);

        public override string ToString() => IsReal
            ? $"Root({RealValue:G12})"
            : $"Root({RealPart:G12} {((ImaginaryPart >= 0) ? "+" : "")}{ImaginaryPart:G12}i)";

        public static bool operator ==(PolynomialRoot left, PolynomialRoot right) => left.Equals(right);
        public static bool operator !=(PolynomialRoot left, PolynomialRoot right) => !left.Equals(right);
    }

    /// <summary>
    /// 多项式方程求解器
    /// 支持二次、三次、四次方程的解析求解，以及高阶多项式的 Jenkins-Traub 数值算法
    /// 参考：OCCT 多项式求根算法、Jenkins-Traub 三阶段复根算法
    /// </summary>
    public static class PolynomialSolver
    {
        /// <summary>默认收敛容差</summary>
        private const double Epsilon = 1e-12;

        /// <summary>Jenkins-Traub 阶段1迭代步数</summary>
        private const int JtNoShiftSteps = 10;

        /// <summary>Jenkins-Traub 阶段2最大迭代步数</summary>
        private const int JtFixedShiftMaxSteps = 80;

        /// <summary>Jenkins-Traub 阶段3最大迭代步数</summary>
        private const int JtVariableShiftMaxSteps = 20;

        #region 二次方程

        /// <summary>
        /// 求解二次方程 ax² + bx + c = 0
        /// </summary>
        /// <param name="a">二次项系数（不能为0）</param>
        /// <param name="b">一次项系数</param>
        /// <param name="c">常数项</param>
        /// <returns>根的列表</returns>
        public static List<PolynomialRoot> SolveQuadratic(double a, double b, double c)
        {
            if (Math.Abs(a) < Epsilon)
                throw new ArgumentException("二次项系数a不能为零", nameof(a));

            // 判别式 D = b² - 4ac
            double D = b * b - 4.0 * a * c;
            double twoA = 2.0 * a;

            if (D > Epsilon)
            {
                // D > 0：两个不等实根
                // 使用数值稳定的公式避免减法相消
                double sqrtD = Math.Sqrt(D);
                double root1 = (-b - Math.CopySign(sqrtD, b)) / twoA;
                double root2 = c / (a * root1);
                return [PolynomialRoot.Real(root1), PolynomialRoot.Real(root2)];
            }

            if (D > -Epsilon)
            {
                // D ≈ 0：一个重根
                double root = -b / twoA;
                return [PolynomialRoot.Real(root)];
            }

            // D < 0：两个共轭复根
            double realPart = -b / twoA;
            double imagPart = Math.Sqrt(-D) / twoA;
            return [PolynomialRoot.Complex(realPart, imagPart), PolynomialRoot.Complex(realPart, -imagPart)];
        }

        #endregion

        #region 三次方程

        /// <summary>
        /// 求解首一三次方程 x³ + bx² + cx + d = 0
        /// 使用三角函数法（Viète方法）处理三实根，Cardano公式处理一实两复根
        /// </summary>
        /// <param name="b">二次项系数</param>
        /// <param name="c">一次项系数</param>
        /// <param name="d">常数项</param>
        /// <returns>根的列表</returns>
        public static List<PolynomialRoot> SolveCubic(double b, double c, double d)
        {
            // 代换 x = t - b/3 消去二次项，得到 t³ + pt + q = 0
            double bSq = b * b;
            double p = c - bSq / 3.0;
            double q = d - b * c / 3.0 + 2.0 * bSq * b / 27.0;
            double shift = -b / 3.0;

            // 判别式 Δ = -4p³ - 27q²
            double pCubed = p * p * p;
            double delta = -4.0 * pCubed - 27.0 * q * q;

            if (Math.Abs(p) < Epsilon && Math.Abs(q) < Epsilon)
            {
                // 三重根 t = 0
                double root = shift;
                return [PolynomialRoot.Real(root)];
            }

            if (delta > Epsilon)
            {
                // Δ > 0：三个不等实根，使用三角函数法
                double sqrtNegP = Math.Sqrt(-p);
                double ratio = -q / (2.0 * sqrtNegP * sqrtNegP * sqrtNegP);
                // 防止 ratio 因浮点误差超出 [-1, 1]
                ratio = Math.Clamp(ratio, -1.0, 1.0);
                double theta = Math.Acos(ratio) / 3.0;

                double t1 = 2.0 * sqrtNegP * Math.Cos(theta);
                double t2 = 2.0 * sqrtNegP * Math.Cos(theta + 2.0 * Math.PI / 3.0);
                double t3 = 2.0 * sqrtNegP * Math.Cos(theta + 4.0 * Math.PI / 3.0);

                return [PolynomialRoot.Real(t1 + shift), PolynomialRoot.Real(t2 + shift), PolynomialRoot.Real(t3 + shift)];
            }

            if (delta > -Epsilon)
            {
                // Δ ≈ 0：有重根
                if (Math.Abs(q) < Epsilon)
                {
                    // p ≈ 0, q ≈ 0，已处理
                    return [PolynomialRoot.Real(shift)];
                }

                // 一个单根和一个二重根
                double u = Math.Cbrt(-q / 2.0);
                double t1 = 2.0 * u;
                double t2 = -u;
                return [PolynomialRoot.Real(t1 + shift), PolynomialRoot.Real(t2 + shift)];
            }

            // Δ < 0：一个实根和两个共轭复根，使用 Cardano 公式
            double sqrtNegP3 = Math.Sqrt(-pCubed / 27.0);
            double ratio2 = -q / (2.0 * sqrtNegP3);
            ratio2 = Math.Clamp(ratio2, -1.0, 1.0);
            double phi = Math.Acos(ratio2);

            double tReal = 2.0 * Math.Cbrt(sqrtNegP3) * Math.Cos(phi / 3.0);
            double reComplex = -tReal / 2.0;
            double imComplex = Math.Sqrt(3.0) / 2.0 * Math.Abs(tReal);

            // 用 Cardano 公式直接计算实根更精确
            double disc = q * q / 4.0 + pCubed / 27.0;
            double sqrtDisc = Math.Sqrt(Math.Abs(disc));
            double uCardano = Math.Cbrt(-q / 2.0 + Math.CopySign(sqrtDisc, -q / 2.0));
            double vCardano = Math.Cbrt(-q / 2.0 - Math.CopySign(sqrtDisc, -q / 2.0));
            double tRealCardano = uCardano + vCardano;

            return [
                PolynomialRoot.Real(tRealCardano + shift),
                PolynomialRoot.Complex(reComplex + shift, imComplex),
                PolynomialRoot.Complex(reComplex + shift, -imComplex)
            ];
        }

        #endregion

        #region 四次方程

        /// <summary>
        /// 求解首一四次方程 x⁴ + bx³ + cx² + dx + e = 0
        /// 使用 Ferrari 方法：将四次方程化为一个三次预解方程和两个二次方程
        /// </summary>
        /// <param name="b">三次项系数</param>
        /// <param name="c">二次项系数</param>
        /// <param name="d">一次项系数</param>
        /// <param name="e">常数项</param>
        /// <returns>根的列表</returns>
        public static List<PolynomialRoot> SolveQuartic(double b, double c, double d, double e)
        {
            // 代换 x = t - b/4 消去三次项
            double bSq = b * b;
            double shift = -b / 4.0;

            // 消去三次项后的系数：t⁴ + αt² + βt + γ = 0
            double alpha = c - 3.0 * bSq / 8.0;
            double beta = d + bSq * b / 8.0 - b * c / 2.0;
            double gamma = e - 3.0 * bSq * bSq / 256.0 + bSq * c / 16.0 - b * d / 4.0;

            // 特殊情况：β = 0 时为双二次方程
            if (Math.Abs(beta) < Epsilon)
            {
                return SolveBiquadratic(alpha, gamma, shift);
            }

            // Ferrari 方法：求解三次预解方程 y³ - αy²/2 - γy/2 + (αγ/2 - β²/8) = 0
            // 即 y³ + By² + Cy + D = 0
            double B = -alpha / 2.0;
            double C = -gamma;
            double D = alpha * gamma / 2.0 - beta * beta / 8.0;

            var cubicRoots = SolveCubic(B, C, D);

            // 选择一个合适的实根 y₀
            double y0 = SelectFerrariResolventRoot(cubicRoots, alpha);

            // 用 y₀ 构造两个二次方程
            double halfAlphaMinusY0 = (alpha - 2.0 * y0) / 2.0;
            double sqrtTerm = Math.Sqrt(Math.Max(0.0, halfAlphaMinusY0 * halfAlphaMinusY0 - gamma));

            // 二次方程1：t² + √(2y₀ - α)·t + (y₀ + sqrtTerm) = 0
            // 二次方程2：t² - √(2y₀ - α)·t + (y₀ - sqrtTerm) = 0
            // 注意：2y₀ - α = -2·halfAlphaMinusY0 + (alpha - 2y0) ... 直接用公式
            double r = 2.0 * y0 - alpha;
            if (r < -Epsilon)
            {
                // r < 0 时无法开方，说明数值精度不足，回退到 Jenkins-Traub
                return SolvePolynomial([1.0, b, c, d, e]);
            }

            double sqrtR = Math.Sqrt(Math.Max(0.0, r));

            var results = new List<PolynomialRoot>(4);

            // 第一个二次方程：t² + sqrtR·t + (y0 + sqrtTerm) = 0
            var q1Roots = SolveQuadratic(1.0, sqrtR, y0 + sqrtTerm);
            foreach (var root in q1Roots)
            {
                results.Add(PolynomialRoot.Complex(root.RealPart + shift, root.ImaginaryPart));
            }

            // 第二个二次方程：t² - sqrtR·t + (y0 - sqrtTerm) = 0
            var q2Roots = SolveQuadratic(1.0, -sqrtR, y0 - sqrtTerm);
            foreach (var root in q2Roots)
            {
                results.Add(PolynomialRoot.Complex(root.RealPart + shift, root.ImaginaryPart));
            }

            return results;
        }

        /// <summary>
        /// 求解双二次方程 t⁴ + αt² + γ = 0
        /// </summary>
        private static List<PolynomialRoot> SolveBiquadratic(double alpha, double gamma, double shift)
        {
            // 令 u = t²，则 u² + αu + γ = 0
            var uRoots = SolveQuadratic(1.0, alpha, gamma);
            var results = new List<PolynomialRoot>(4);

            foreach (var uRoot in uRoots)
            {
                if (uRoot.IsReal)
                {
                    double u = uRoot.RealValue;
                    if (u > Epsilon)
                    {
                        double sqrtU = Math.Sqrt(u);
                        results.Add(PolynomialRoot.Real(sqrtU + shift));
                        results.Add(PolynomialRoot.Real(-sqrtU + shift));
                    }
                    else if (u > -Epsilon)
                    {
                        results.Add(PolynomialRoot.Real(shift));
                    }
                    else
                    {
                        // u < 0：两个纯虚根
                        double sqrtNegU = Math.Sqrt(-u);
                        results.Add(PolynomialRoot.Complex(shift, sqrtNegU));
                        results.Add(PolynomialRoot.Complex(shift, -sqrtNegU));
                    }
                }
                else
                {
                    // u 为复数：t = ±√u
                    double re = uRoot.RealPart;
                    double im = uRoot.ImaginaryPart;
                    double modU = Math.Sqrt(re * re + im * im);
                    double argU = Math.Atan2(im, re);
                    double sqrtMod = Math.Sqrt(modU);
                    double halfArg = argU / 2.0;

                    double t1Re = sqrtMod * Math.Cos(halfArg);
                    double t1Im = sqrtMod * Math.Sin(halfArg);

                    results.Add(PolynomialRoot.Complex(t1Re + shift, t1Im));
                    results.Add(PolynomialRoot.Complex(-t1Re + shift, -t1Im));
                }
            }

            return results;
        }

        /// <summary>
        /// 从三次预解方程的根中选择满足 Ferrari 方法要求的实根
        /// 选择使 2y₀ - α ≥ 0 的实根
        /// </summary>
        private static double SelectFerrariResolventRoot(List<PolynomialRoot> cubicRoots, double alpha)
        {
            // 优先选择使 2y - alpha >= 0 的实根
            foreach (var root in cubicRoots)
            {
                if (root.IsReal && 2.0 * root.RealValue - alpha >= -Epsilon)
                    return root.RealValue;
            }

            // 如果没有满足条件的实根，取最大的实根
            double bestRoot = 0.0;
            bool found = false;
            foreach (var root in cubicRoots)
            {
                if (root.IsReal)
                {
                    if (!found || root.RealValue > bestRoot)
                    {
                        bestRoot = root.RealValue;
                        found = true;
                    }
                }
            }

            if (found)
                return bestRoot;

            // 无实根时取第一个根的实部
            return cubicRoots[0].RealPart;
        }

        #endregion

        #region N次多项式（Jenkins-Traub算法）

        /// <summary>
        /// 求解N次多项式方程
        /// 系数从高次到低次排列，如 [a_n, a_{n-1}, ..., a_1, a_0]
        /// 低次（≤4）直接调用专门的解析求解器
        /// </summary>
        /// <param name="coefficients">多项式系数（从高次到低次）</param>
        /// <returns>根的列表</returns>
        public static List<PolynomialRoot> SolvePolynomial(double[] coefficients)
        {
            ArgumentNullException.ThrowIfNull(coefficients);

            // 去除前导零系数
            int degree = GetEffectiveDegree(coefficients);
            if (degree < 0)
                throw new ArgumentException("多项式所有系数为零", nameof(coefficients));

            // 提取有效系数
            int startIdx = coefficients.Length - 1 - degree;
            double[] coeffs = new double[degree + 1];
            Array.Copy(coefficients, startIdx, coeffs, 0, degree + 1);

            // 首一化：除以最高次系数
            double leading = coeffs[0];
            for (int i = 0; i < coeffs.Length; i++)
                coeffs[i] /= leading;

            return SolveMonicPolynomial(coeffs);
        }

        /// <summary>
        /// 求解首一多项式
        /// </summary>
        private static List<PolynomialRoot> SolveMonicPolynomial(double[] coeffs)
        {
            int degree = coeffs.Length - 1;

            switch (degree)
            {
                case 0:
                    // 常数 = 0，无根（不应到达此处）
                    return [];

                case 1:
                    // x + a₀ = 0
                    return [PolynomialRoot.Real(-coeffs[1])];

                case 2:
                    return SolveQuadratic(1.0, coeffs[1], coeffs[2]);

                case 3:
                    return SolveCubic(coeffs[1], coeffs[2], coeffs[3]);

                case 4:
                    return SolveQuartic(coeffs[1], coeffs[2], coeffs[3], coeffs[4]);

                default:
                    return SolvePolynomialJenkinsTraub(coeffs);
            }
        }

        /// <summary>
        /// Jenkins-Traub 三阶段算法求解高阶多项式
        /// 阶段1：NoShift迭代（10步），去除小根
        /// 阶段2：FixedShift迭代，找模最大的根
        /// 阶段3：VariableShift迭代，牛顿法精化根
        /// 每找到一个根后进行多项式降阶，继续求下一个根
        /// </summary>
        private static List<PolynomialRoot> SolvePolynomialJenkinsTraub(double[] coeffs)
        {
            int n = coeffs.Length - 1;
            var roots = new List<PolynomialRoot>(n);

            // 当前降阶后的多项式系数（复数运算）
            var op = new double[coeffs.Length];
            Array.Copy(coeffs, op, coeffs.Length);

            // 当前降阶后的多项式次数
            int currentDegree = n;

            while (currentDegree > 4)
            {
                var root = FindOneRootJenkinsTraub(op, currentDegree);
                roots.Add(root);

                // 如果是复根，同时加入共轭根并降两次阶
                if (!root.IsReal)
                {
                    roots.Add(root.Conjugate);
                    op = ComplexDeflation(op, currentDegree, root.RealPart, root.ImaginaryPart);
                    currentDegree -= 2;
                }
                else
                {
                    op = RealDeflation(op, currentDegree, root.RealValue);
                    currentDegree--;
                }
            }

            // 剩余低次多项式用解析方法求解
            var remainingCoeffs = new double[currentDegree + 1];
            Array.Copy(op, remainingCoeffs, currentDegree + 1);

            // 重新首一化
            double lead = remainingCoeffs[0];
            if (Math.Abs(lead) > Epsilon)
            {
                for (int i = 0; i < remainingCoeffs.Length; i++)
                    remainingCoeffs[i] /= lead;
            }

            var lowDegreeRoots = SolveMonicPolynomial(remainingCoeffs);
            roots.AddRange(lowDegreeRoots);

            // 牛顿法精化所有根
            RefineRoots(roots, coeffs);

            return roots;
        }

        /// <summary>
        /// Jenkins-Traub 算法找一个根
        /// </summary>
        private static PolynomialRoot FindOneRootJenkinsTraub(double[] op, int degree)
        {
            // 初始化 K 多项式为 p'(x) / n
            var kp = new double[degree + 1];
            for (int i = 0; i < degree; i++)
                kp[i] = op[i + 1] * (i + 1) / (double)degree;
            kp[degree] = 0.0;

            // ===== 阶段1：NoShift 迭代 =====
            // 迭代 K(z) = K(z) - p(z)/n 的综合除法
            for (int i = 0; i < JtNoShiftSteps; i++)
            {
                double[] newKp = NoShiftStep(op, kp, degree);
                Array.Copy(newKp, kp, degree);
                kp[degree] = 0.0;
            }

            // ===== 阶段2：FixedShift 迭代 =====
            // 随机选择初始移位点 s，确保 |p(s)| 足够大
            double sRe, sIm;
            (sRe, sIm) = SelectFixedShiftPoint(op, degree);

            var hp = new double[degree + 1];
            Array.Copy(kp, hp, degree + 1);

            double bestRe = sRe, bestIm = sIm;
            double bestModP = double.MaxValue;
            double bestModK = double.MaxValue;

            for (int iter = 0; iter < JtFixedShiftMaxSteps; iter++)
            {
                // 计算 p(s) 和 K(s)
                double pRe, pIm, kRe, kIm;
                (pRe, pIm) = EvaluateComplex(op, degree, sRe, sIm);
                (kRe, kIm) = EvaluateComplex(hp, degree - 1, sRe, sIm);

                double modP = ComplexMod(pRe, pIm);
                double modK = ComplexMod(kRe, kIm);

                // 记录最佳移位点
                if (modP < bestModP)
                {
                    bestModP = modP;
                    bestModK = modK;
                    bestRe = sRe;
                    bestIm = sIm;
                }

                // 收敛判据：|K(s)| / |p(s)| 增长
                if (modK > 1e6 * modP && modP > Epsilon)
                    break;

                // FixedShift 步骤：K_new = (K - p/K_coeff) 的综合除法
                double[] newHp = FixedShiftStep(op, hp, degree, sRe, sIm);
                Array.Copy(newHp, hp, degree);
                hp[degree] = 0.0;
            }

            // ===== 阶段3：VariableShift 迭代 =====
            // 使用牛顿法精化根
            double zRe = bestRe, zIm = bestIm;

            for (int iter = 0; iter < JtVariableShiftMaxSteps; iter++)
            {
                double pRe, pIm, dpRe, dpIm;
                (pRe, pIm) = EvaluateComplex(op, degree, zRe, zIm);
                (dpRe, dpIm) = EvaluateComplexDerivative(op, degree, zRe, zIm);

                double modP = ComplexMod(pRe, pIm);
                double modDp = ComplexMod(dpRe, dpIm);

                if (modP < Epsilon)
                    break;

                if (modDp < Epsilon * Epsilon)
                    break;

                // 牛顿步：z = z - p(z)/p'(z)
                double denomRe = dpRe * dpRe + dpIm * dpIm;
                if (denomRe < Epsilon * Epsilon)
                    break;

                double deltaRe = (pRe * dpRe + pIm * dpIm) / denomRe;
                double deltaIm = (pIm * dpRe - pRe * dpIm) / denomRe;

                zRe -= deltaRe;
                zIm -= deltaIm;

                // 收敛判据
                if (ComplexMod(deltaRe, deltaIm) < Epsilon * (1.0 + ComplexMod(zRe, zIm)))
                    break;
            }

            // 清理虚部：如果虚部非常小，认为是实根
            if (Math.Abs(zIm) < 1e-8 * (1.0 + Math.Abs(zRe)))
                zIm = 0.0;

            return zIm == 0.0
                ? PolynomialRoot.Real(zRe)
                : PolynomialRoot.Complex(zRe, zIm);
        }

        /// <summary>
        /// Jenkins-Traub 阶段1：NoShift 步骤
        /// 执行 K(z) = K(z) - (K_n / p_n) * p(z) 的综合除法
        /// </summary>
        private static double[] NoShiftStep(double[] op, double[] kp, int degree)
        {
            var newKp = new double[degree];

            // 综合除法：K(z) 除以 p(z)，取商多项式
            // 等价于：newKp[i] = kp[i] - (kp[0] / op[0]) * op[i+1] + newKp[i-1] * ...
            double ratio = kp[0] / op[0];
            newKp[0] = kp[1] - ratio * op[1];
            for (int i = 1; i < degree; i++)
            {
                newKp[i] = kp[i + 1] - ratio * op[i + 1] + newKp[i - 1];
            }

            return newKp;
        }

        /// <summary>
        /// Jenkins-Traub 阶段2：FixedShift 步骤
        /// 在固定移位点 s 处执行综合除法
        /// </summary>
        private static double[] FixedShiftStep(double[] op, double[] kp, int degree, double sRe, double sIm)
        {
            // 计算 p(s)
            double pRe, pIm;
            (pRe, pIm) = EvaluateComplex(op, degree, sRe, sIm);

            // 计算 K(s)
            double kRe, kIm;
            (kRe, kIm) = EvaluateComplex(kp, degree - 1, sRe, sIm);

            // 新的 K 多项式 = (K - p * K[0]/p[0]) 的综合除法
            // 实际上执行复数综合除法
            var newKp = new double[degree];

            // 复数综合除法：K(z) / (z - s)
            // 使用 Horner 法则的复数版本
            double accRe = kp[0], accIm = 0.0;
            newKp[0] = kp[0];

            for (int i = 1; i < degree; i++)
            {
                double newAccRe = accRe * sRe - accIm * sIm + kp[i];
                double newAccIm = accRe * sIm + accIm * sRe;
                accRe = newAccRe;
                accIm = newAccIm;
                newKp[i] = accRe;
            }

            // 修正：减去 p(s)/K(s) 的首项比
            if (ComplexMod(kRe, kIm) > Epsilon)
            {
                double ratioRe, ratioIm;
                (ratioRe, ratioIm) = ComplexDivide(pRe, pIm, kRe, kIm);
                for (int i = 0; i < degree; i++)
                {
                    newKp[i] -= ratioRe * op[i + 1];
                }
            }

            return newKp;
        }

        /// <summary>
        /// 选择 FixedShift 的初始移位点
        /// 使用多项式系数的模来估计根的模，选择一个合适的移位点
        /// </summary>
        private static (double re, double im) SelectFixedShiftPoint(double[] op, int degree)
        {
            // 估计根模的上界
            double radius = EstimateRootBound(op, degree);

            // 使用角度 94° 的移位点（Jenkins-Traub 推荐值，避免退化情况）
            double angle = 94.0 * Math.PI / 180.0;
            double sRe = radius * Math.Cos(angle);
            double sIm = radius * Math.Sin(angle);

            // 验证 |p(s)| 不太小，如果太小则调整角度
            for (int attempt = 0; attempt < 10; attempt++)
            {
                double pRe, pIm;
                (pRe, pIm) = EvaluateComplex(op, degree, sRe, sIm);
                double modP = ComplexMod(pRe, pIm);

                if (modP > Epsilon * radius * radius)
                    break;

                angle += 31.0 * Math.PI / 180.0;
                sRe = radius * Math.Cos(angle);
                sIm = radius * Math.Sin(angle);
            }

            return (sRe, sIm);
        }

        /// <summary>
        /// 估计多项式根模的上界（Cauchy界）
        /// </summary>
        private static double EstimateRootBound(double[] op, int degree)
        {
            double maxRatio = 0.0;
            for (int i = 1; i <= degree; i++)
            {
                double ratio = Math.Abs(op[i]) / Math.Abs(op[0]);
                if (ratio > maxRatio)
                    maxRatio = ratio;
            }
            return 1.0 + maxRatio;
        }

        #endregion

        #region 复数运算

        /// <summary>复数模</summary>
        private static double ComplexMod(double re, double im)
        {
            // 使用缩放避免溢出
            if (re == 0.0 && im == 0.0) return 0.0;
            double absRe = Math.Abs(re);
            double absIm = Math.Abs(im);
            if (absRe > absIm)
            {
                double ratio = im / re;
                return absRe * Math.Sqrt(1.0 + ratio * ratio);
            }
            else
            {
                double ratio = re / im;
                return absIm * Math.Sqrt(1.0 + ratio * ratio);
            }
        }

        /// <summary>复数除法 (a+bi)/(c+di)</summary>
        private static (double re, double im) ComplexDivide(double aRe, double aIm, double bRe, double bIm)
        {
            if (Math.Abs(bIm) <= Math.Abs(bRe))
            {
                double r = bIm / bRe;
                double d = bRe + bIm * r;
                double re = (aRe + aIm * r) / d;
                double im = (aIm - aRe * r) / d;
                return (re, im);
            }
            else
            {
                double r = bRe / bIm;
                double d = bRe * r + bIm;
                double re = (aRe * r + aIm) / d;
                double im = (aIm * r - aRe) / d;
                return (re, im);
            }
        }

        /// <summary>
        /// 计算多项式在复数点的值（Horner法则）
        /// </summary>
        private static (double re, double im) EvaluateComplex(double[] coeffs, int degree, double zRe, double zIm)
        {
            double accRe = coeffs[0], accIm = 0.0;
            for (int i = 1; i <= degree; i++)
            {
                double newAccRe = accRe * zRe - accIm * zIm + coeffs[i];
                double newAccIm = accRe * zIm + accIm * zRe;
                accRe = newAccRe;
                accIm = newAccIm;
            }
            return (accRe, accIm);
        }

        /// <summary>
        /// 计算多项式导数在复数点的值
        /// </summary>
        private static (double re, double im) EvaluateComplexDerivative(double[] coeffs, int degree, double zRe, double zIm)
        {
            double accRe = coeffs[0] * degree, accIm = 0.0;
            for (int i = 1; i < degree; i++)
            {
                double newAccRe = accRe * zRe - accIm * zIm + coeffs[i] * (degree - i);
                double newAccIm = accRe * zIm + accIm * zRe;
                accRe = newAccRe;
                accIm = newAccIm;
            }
            return (accRe, accIm);
        }

        #endregion

        #region 多项式降阶

        /// <summary>
        /// 实根降阶：从多项式中去除一个实根
        /// 使用综合除法，将 n 次多项式降为 n-1 次
        /// </summary>
        private static double[] RealDeflation(double[] op, int degree, double root)
        {
            var result = new double[degree];
            result[0] = op[0];
            for (int i = 1; i < degree; i++)
                result[i] = result[i - 1] * root + op[i];
            return result;
        }

        /// <summary>
        /// 复根降阶：从多项式中去除一对共轭复根
        /// 将 n 次多项式降为 n-2 次
        /// 共轭复根 a±bi 对应二次因子 x² - 2ax + (a²+b²)
        /// </summary>
        private static double[] ComplexDeflation(double[] op, int degree, double re, double im)
        {
            // 二次因子 x² - 2·re·x + (re² + im²)
            double b = -2.0 * re;
            double c = re * re + im * im;

            var result = new double[degree - 1];
            result[0] = op[0];
            result[1] = op[1] - result[0] * b;

            for (int i = 2; i < degree - 1; i++)
                result[i] = op[i] - result[i - 1] * b - result[i - 2] * c;

            return result;
        }

        #endregion

        #region 根精化

        /// <summary>
        /// 使用牛顿法精化所有根
        /// 用原始多项式系数重新精化，避免降阶累积误差
        /// </summary>
        private static void RefineRoots(List<PolynomialRoot> roots, double[] originalCoeffs)
        {
            int degree = originalCoeffs.Length - 1;
            for (int i = 0; i < roots.Count; i++)
            {
                var root = roots[i];
                double zRe = root.RealPart;
                double zIm = root.ImaginaryPart;

                for (int iter = 0; iter < 5; iter++)
                {
                    double pRe, pIm, dpRe, dpIm;
                    (pRe, pIm) = EvaluateComplex(originalCoeffs, degree, zRe, zIm);
                    (dpRe, dpIm) = EvaluateComplexDerivative(originalCoeffs, degree, zRe, zIm);

                    double modP = ComplexMod(pRe, pIm);
                    double modDp = ComplexMod(dpRe, dpIm);

                    if (modP < Epsilon || modDp < Epsilon * Epsilon)
                        break;

                    double denomRe = dpRe * dpRe + dpIm * dpIm;
                    if (denomRe < Epsilon * Epsilon)
                        break;

                    double deltaRe = (pRe * dpRe + pIm * dpIm) / denomRe;
                    double deltaIm = (pIm * dpRe - pRe * dpIm) / denomRe;

                    zRe -= deltaRe;
                    zIm -= deltaIm;

                    if (ComplexMod(deltaRe, deltaIm) < Epsilon * (1.0 + ComplexMod(zRe, zIm)))
                        break;
                }

                // 清理虚部
                if (Math.Abs(zIm) < 1e-10 * (1.0 + Math.Abs(zRe)))
                    zIm = 0.0;

                roots[i] = zIm == 0.0
                    ? PolynomialRoot.Real(zRe)
                    : PolynomialRoot.Complex(zRe, zIm);
            }
        }

        #endregion

        #region 公共工具方法

        /// <summary>
        /// 只返回实根
        /// </summary>
        /// <param name="coefficients">多项式系数（从高次到低次）</param>
        /// <returns>排序后的实根数组</returns>
        public static double[] FindRealRoots(double[] coefficients)
        {
            ArgumentNullException.ThrowIfNull(coefficients);

            var allRoots = SolvePolynomial(coefficients);
            var realRoots = new List<double>(allRoots.Count);

            foreach (var root in allRoots)
            {
                if (root.IsReal)
                    realRoots.Add(root.RealValue);
            }

            realRoots.Sort();
            return realRoots.ToArray();
        }

        /// <summary>
        /// 使用 Horner 法则计算多项式值
        /// </summary>
        /// <param name="coefficients">多项式系数（从高次到低次）</param>
        /// <param name="x">求值点</param>
        /// <returns>多项式在 x 处的值</returns>
        public static double EvaluatePolynomial(double[] coefficients, double x)
        {
            ArgumentNullException.ThrowIfNull(coefficients);
            if (coefficients.Length == 0)
                return 0.0;

            double result = coefficients[0];
            for (int i = 1; i < coefficients.Length; i++)
                result = result * x + coefficients[i];
            return result;
        }

        /// <summary>
        /// 计算多项式导数值
        /// </summary>
        /// <param name="coefficients">多项式系数（从高次到低次）</param>
        /// <param name="x">求值点</param>
        /// <returns>多项式导数在 x 处的值</returns>
        public static double EvaluatePolynomialDerivative(double[] coefficients, double x)
        {
            ArgumentNullException.ThrowIfNull(coefficients);
            int n = coefficients.Length - 1;
            if (n <= 0)
                return 0.0;

            double result = coefficients[0] * n;
            for (int i = 1; i < n; i++)
                result = result * x + coefficients[i] * (n - i);
            return result;
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 获取多项式的有效次数（去除前导零系数后的次数）
        /// </summary>
        private static int GetEffectiveDegree(double[] coefficients)
        {
            for (int i = 0; i < coefficients.Length; i++)
            {
                if (Math.Abs(coefficients[i]) > Epsilon)
                    return coefficients.Length - 1 - i;
            }
            return -1;
        }

        #endregion
    }
}
