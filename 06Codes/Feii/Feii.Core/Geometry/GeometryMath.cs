namespace Feii.Core.Geometry
{
    /// <summary>
    /// 统一几何数学工具类
    /// 合并原 GeometryMath、GeometryPrecision、MathUtil 三个类的全部功能
    /// 提供几何计算中常用的精度常量、数值工具和公共算法
    /// </summary>
    public static class GeometryMath
    {
        /// <summary>无效值标记，对标 RhinoCommon RhinoMath.UnsetValue</summary>
        public const double UnsetValue = -1.23432101234321E+308;

        /// <summary>基础精度容差，统一引用 Precision.Angular (1e-12)</summary>
        public static double Epsilon => Precision.Angular;

        /// <summary>单精度基础精度容差</summary>
        public const float SingleEpsilon = 1e-6f;

        /// <summary>角度比较精度（弧度），统一引用 Precision.Angular (1e-12)</summary>
        public static double AngleEpsilon => Precision.Angular;

        /// <summary>零值判断容差，统一引用 Precision.ZeroTolerance (2^-32 ≈ 2.328e-10)</summary>
        public static double ZeroTolerance => Precision.ZeroTolerance;

        /// <summary>开方运算精度，统一引用 Precision.Approximation (1e-6)</summary>
        public static double SqrtEpsilon => Precision.Approximation;

        /// <summary>距离比较精度，统一使用Precision.Confusion</summary>
        public static double DistanceEpsilon => Precision.Confusion;

        /// <summary>
        /// 方向点积容差，统一引用 Precision.DirectionTolerance (1e-6)
        /// 用于向量方向判断（如 dot > 1.0 - DirectionTolerance 判断平行）
        /// </summary>
        public static double AngleEpsilonRadians => Precision.DirectionTolerance;

        /// <summary>默认距离容差</summary>
        public static double DefaultDistanceTolerance => DistanceEpsilon;

        /// <summary>默认角度容差</summary>
        public static double DefaultAngleTolerance => AngleEpsilonRadians;

        /// <summary>圆周率</summary>
        public const double PI = Math.PI;

        /// <summary>2倍圆周率</summary>
        public const double TwoPI = 2.0 * Math.PI;

        /// <summary>半圆周率</summary>
        public const double HalfPI = Math.PI / 2.0;

        /// <summary>度到弧度转换因子</summary>
        public const double RadFactor = Math.PI / 180.0;

        /// <summary>弧度到度转换因子</summary>
        public const double DegFactor = 180.0 / Math.PI;

        /// <summary>
        /// 判断双精度值是否有效（非NaN、非无穷、非UnsetValue）
        /// </summary>
        public static bool IsValidDouble(double x)
        {
            return !double.IsNaN(x) && !double.IsInfinity(x) && x != UnsetValue;
        }

        /// <summary>
        /// 判断值是否为零（使用默认精度容差）
        /// </summary>
        public static bool IsZero(double value) => Math.Abs(value) < Epsilon;

        /// <summary>
        /// 判断值是否为零（使用指定容差）
        /// </summary>
        public static bool IsZero(double value, double tolerance) => Math.Abs(value) < tolerance;

        /// <summary>
        /// 判断两个值是否相等（使用默认精度容差）
        /// </summary>
        public static bool AreEqual(double a, double b) => Math.Abs(a - b) < Epsilon;

        /// <summary>
        /// 判断两个值是否相等（使用指定容差）
        /// </summary>
        public static bool AreEqual(double a, double b, double tolerance) => Math.Abs(a - b) < tolerance;

        /// <summary>
        /// 判断值是否为正数
        /// </summary>
        public static bool IsPositive(double value) => value > Epsilon;

        /// <summary>
        /// 判断值是否为负数
        /// </summary>
        public static bool IsNegative(double value) => value < -Epsilon;

        /// <summary>
        /// 检测退化面（面积为0或接近0的面）
        /// 参考 OCCT 使用精确面积计算，增加投影平面选择逻辑
        /// 对于3D多边形，自动选择最佳投影平面（法向量分量最大的平面）
        /// 使用有符号面积（Shoelace公式）处理凹多边形
        /// </summary>
        /// <param name="vertices">面的顶点列表</param>
        /// <param name="tolerance">容差（默认使用ZeroTolerance）</param>
        /// <returns>是否为退化面</returns>
        public static bool IsDegenerateFace(IReadOnlyList<Point3d> vertices, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = ZeroTolerance;

            if (vertices == null || vertices.Count < 3)
                return true;

            // 计算面的法向量（使用Newell方法，更鲁棒）
            Vector3d normal = Vector3d.Zero;
            for (int i = 0; i < vertices.Count; i++)
            {
                var current = vertices[i];
                var next = vertices[(i + 1) % vertices.Count];
                normal.X += (current.Y - next.Y) * (current.Z + next.Z);
                normal.Y += (current.Z - next.Z) * (current.X + next.X);
                normal.Z += (current.X - next.X) * (current.Y + next.Y);
            }

            // 选择法向量最大分量对应的投影平面，确保投影面积最大
            double absNx = Math.Abs(normal.X);
            double absNy = Math.Abs(normal.Y);
            double absNz = Math.Abs(normal.Z);

            double projectedArea;
            if (absNz >= absNx && absNz >= absNy)
            {
                // 投影到XY平面
                projectedArea = ComputeProjectedArea2D(vertices, p => p.X, p => p.Y);
            }
            else if (absNy >= absNx)
            {
                // 投影到XZ平面
                projectedArea = ComputeProjectedArea2D(vertices, p => p.X, p => p.Z);
            }
            else
            {
                // 投影到YZ平面
                projectedArea = ComputeProjectedArea2D(vertices, p => p.Y, p => p.Z);
            }

            return Math.Abs(projectedArea) < tolerance;
        }

        /// <summary>
        /// 计算2D投影面积（Shoelace公式）
        /// 用于退化面检测，支持凹多边形
        /// </summary>
        private static double ComputeProjectedArea2D(IReadOnlyList<Point3d> vertices, Func<Point3d, double> getU, Func<Point3d, double> getV)
        {
            double area = 0;
            int n = vertices.Count;
            for (int i = 0; i < n; i++)
            {
                var current = vertices[i];
                var next = vertices[(i + 1) % n];
                area += getU(current) * getV(next) - getU(next) * getV(current);
            }
            return area * 0.5;
        }

        /// <summary>
        /// 将值钳制到有效范围 [-1e300, 1e300]
        /// 参考 OCCT Infinite 阈值检查，防止超大坐标导致数值溢出
        /// </summary>
        public static double ClampToValidRange(double value) => Math.Max(-1e300, Math.Min(1e300, value));

        /// <summary>
        /// 判断坐标值是否在有效范围内（非无穷大、非超大值）
        /// 参考 OCCT 的坐标范围验证
        /// 阈值使用 Precision.Infinite (2e100)
        /// </summary>
        public static bool IsCoordinateValid(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value) && Math.Abs(value) < Precision.Infinite;
        }

        /// <summary>
        /// 钳制坐标值到有效范围，防止无穷大和超大值
        /// 参考 OCCT 的坐标范围验证
        /// </summary>
        public static double ClampCoordinate(double value)
        {
            if (double.IsNaN(value)) return 0.0;
            if (double.IsInfinity(value)) return Math.Sign(value) * (Precision.Infinite * 0.5);
            return Math.Clamp(value, -Precision.Infinite * 0.5, Precision.Infinite * 0.5);
        }

        /// <summary>
        /// 判断三个点是否共线
        /// 参考 Blender 使用分离轴定理的共线检测
        /// 使用更严格的共线检测：三点形成的三角形面积小于容差
        /// </summary>
        /// <param name="p0">第一个点</param>
        /// <param name="p1">第二个点</param>
        /// <param name="p2">第三个点</param>
        /// <param name="tolerance">容差（默认使用Confusion精度）</param>
        /// <returns>是否共线</returns>
        public static bool AreCollinear(Point3d p0, Point3d p1, Point3d p2, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = Precision.Confusion;

            Vector3d v1 = p1 - p0;
            Vector3d v2 = p2 - p0;

            // 使用叉积的长度判断共线性
            // 叉积长度 = 2 * 三角形面积
            Vector3d cross = Vector3d.CrossProduct(v1, v2);
            double area = cross.Length * 0.5;

            // 归一化：面积除以最长边长的平方，消除尺度影响
            double maxEdge = Math.Max(v1.Length, v2.Length);
            if (maxEdge < tolerance)
                return true; // 三个点重合，视为共线

            double normalizedArea = area / (maxEdge * maxEdge);
            return normalizedArea < tolerance;
        }

        /// <summary>
        /// 判断多个点是否共线
        /// 逐对检查相邻三点是否共线
        /// </summary>
        /// <param name="points">点列表</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否全部共线</returns>
        public static bool AreCollinear(IReadOnlyList<Point3d> points, double tolerance = -1)
        {
            if (points == null || points.Count <= 2)
                return true;

            // 找到两个不重合的点确定直线方向
            Point3d refPoint = points[0];
            Vector3d direction = Vector3d.Zero;
            bool foundDirection = false;

            for (int i = 1; i < points.Count; i++)
            {
                Vector3d v = points[i] - refPoint;
                if (v.Length > (tolerance < 0 ? Precision.Confusion : tolerance))
                {
                    direction = v;
                    foundDirection = true;
                    break;
                }
            }

            if (!foundDirection)
                return true; // 所有点重合

            direction.Unitize();

            // 检查所有点是否在这条直线上
            for (int i = 0; i < points.Count; i++)
            {
                Vector3d v = points[i] - refPoint;
                Vector3d projected = direction * Vector3d.DotProduct(v, direction);
                Vector3d perp = v - projected;
                if (perp.Length > (tolerance < 0 ? Precision.Confusion : tolerance))
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 安全除法，分母接近零时返回默认值
        /// </summary>
        public static double SafeDivide(double numerator, double denominator, double defaultValue = 0)
            => Math.Abs(denominator) < Epsilon ? defaultValue : numerator / denominator;

        /// <summary>
        /// 安全反余弦，将输入钳制到 [-1, 1]
        /// </summary>
        public static double SafeAcos(double value) => Math.Acos(Math.Clamp(value, -1.0, 1.0));

        /// <summary>
        /// 三角函数噪声消除（KillNoise）
        /// 参考 GShark 的三角函数噪声消除算法
        /// 当 sin 值接近 1 时将 cos 置零，当 cos 值接近 1 时将 sin 置零
        /// 消除浮点运算在特殊角度附近的数值噪声
        /// </summary>
        /// <param name="sinValue">sin 值</param>
        /// <param name="cosValue">cos 值</param>
        /// <returns>消除噪声后的 (sin, cos) 元组</returns>
        public static (double sin, double cos) KillNoise(double sinValue, double cosValue)
        {
            double sinAbs = Math.Abs(sinValue);
            double cosAbs = Math.Abs(cosValue);
            const double threshold = 1e-10; // 接近1的阈值

            if (sinAbs > 1.0 - threshold)
            {
                // sin接近±1，cos应该为0
                return (sinValue > 0 ? 1.0 : -1.0, 0.0);
            }
            if (cosAbs > 1.0 - threshold)
            {
                // cos接近±1，sin应该为0
                return (0.0, cosValue > 0 ? 1.0 : -1.0);
            }
            return (sinValue, cosValue);
        }

        /// <summary>
        /// 安全反正弦，将输入钳制到 [-1, 1]
        /// </summary>
        public static double SafeAsin(double value) => Math.Asin(Math.Clamp(value, -1.0, 1.0));

        /// <summary>
        /// 安全开方，负值返回0
        /// </summary>
        public static double SafeSqrt(double value) => value < 0 ? 0 : Math.Sqrt(value);

        /// <summary>
        /// 度转弧度
        /// </summary>
        public static double ToRadians(double degrees) => degrees * RadFactor;

        /// <summary>
        /// 弧度转度
        /// </summary>
        public static double ToDegrees(double radians) => radians * DegFactor;


        /// <summary>
        /// 双精度值钳制
        /// </summary>
        public static double Clamp(double value, double min, double max) => Math.Clamp(value, min, max);

        /// <summary>
        /// 整数值钳制
        /// </summary>
        public static int Clamp(int value, int min, int max) => Math.Clamp(value, min, max);

        /// <summary>
        /// 线性插值
        /// </summary>
        public static double Lerp(double a, double b, double t) => a + t * (b - a);

        /// <summary>
        /// 逆线性插值
        /// </summary>
        public static double InverseLerp(double a, double b, double value) => SafeDivide(value - a, b - a, 0);

        /// <summary>
        /// 平滑阶梯函数
        /// </summary>
        public static double SmoothStep(double edge0, double edge1, double x)
        {
            double t = Clamp((x - edge0) / (edge1 - edge0), 0.0, 1.0);
            return t * t * (3.0 - 2.0 * t);
        }

        /// <summary>
        /// 带精度的符号函数
        /// </summary>
        public static int Sign(double value)
        {
            if (value > Epsilon) return 1;
            if (value < -Epsilon) return -1;
            return 0;
        }

        /// <summary>
        /// 二维欧几里得距离（数值稳定，避免大值溢出）
        /// </summary>
        public static double Hypot(double x, double y)
        {
            double ax = Math.Abs(x), ay = Math.Abs(y);
            if (ay > ax) (ax, ay) = (ay, ax);
            if (ax > Epsilon)
            {
                double inv = 1.0 / ax;
                return ax * Math.Sqrt(1.0 + (ay * inv) * (ay * inv));
            }
            return ax;
        }

        /// <summary>
        /// 三维欧几里得距离（数值稳定，避免大值溢出）
        /// </summary>
        public static double Hypot(double x, double y, double z)
        {
            double ax = Math.Abs(x), ay = Math.Abs(y), az = Math.Abs(z);
            if (ay > ax) (ax, ay) = (ay, ax);
            if (az > ax) (ax, az) = (az, ax);
            if (ax > Epsilon)
            {
                double inv = 1.0 / ax;
                return ax * Math.Sqrt(1.0 + (ay * inv) * (ay * inv) + (az * inv) * (az * inv));
            }
            return ax;
        }

        /// <summary>
        /// 计算圆周上两个角度的中间角度，正确处理跨越0°/2π边界的情况。
        /// 例如：a0=5.5rad, a1=0.5rad → 中间角度应为6.0rad(≈2π方向)，而非3.0rad(错误)。
        /// </summary>
        public static double ComputeCircularMidAngle(double a0, double a1)
        {
            double diff = a1 - a0;
            // 将差值归一化到 [-π, π]，取最短弧方向
            diff = WrapAngle(diff);
            return a0 + diff * 0.5;
        }

        /// <summary>
        /// 角度归一化到 [-PI, PI]
        /// </summary>
        public static double WrapAngle(double angle)
        {
            angle %= TwoPI;
            if (angle > PI) angle -= TwoPI;
            if (angle < -PI) angle += TwoPI;
            return angle;
        }

        /// <summary>
        /// 值域循环包裹
        /// </summary>
        public static double Wrap(double value, double min, double max)
        {
            double range = max - min;
            if (range <= 0) return min;
            double result = ((value - min) % range);
            if (result < 0) result += range;
            return result + min;
        }

        /// <summary>
        /// 索引循环包裹
        /// </summary>
        public static int WrapIndex(int index, int count) => ((index % count) + count) % count;

        /// <summary>
        /// 求解二次方程 ax² + bx + c = 0
        /// </summary>
        /// <returns>实根数量（0/1/2）</returns>
        public static int SolveQuadratic(double a, double b, double c, out double root1, out double root2)
        {
            root1 = double.NaN;
            root2 = double.NaN;
            if (IsZero(a))
            {
                if (IsZero(b)) return 0;
                root1 = -c / b;
                return 1;
            }
            double disc = b * b - 4 * a * c;
            if (disc < -Epsilon) return 0;
            if (disc < Epsilon)
            {
                root1 = -b / (2 * a);
                return 1;
            }
            double sqrtDisc = Math.Sqrt(disc);
            root1 = (-b - sqrtDisc) / (2 * a);
            root2 = (-b + sqrtDisc) / (2 * a);
            return 2;
        }

        /// <summary>
        /// 求解三次方程 ax³ + bx² + cx + d = 0
        /// </summary>
        /// <returns>实根数量（1或3）</returns>
        public static int SolveCubic(double a, double b, double c, double d, out double[] roots)
        {
            roots = new double[3];
            if (IsZero(a)) return SolveQuadratic(b, c, d, out roots[0], out roots[1]);
            double a2 = b / a;
            double a1 = c / a;
            double a0 = d / a;
            double Q = (3 * a1 - a2 * a2) / 9;
            double R = (9 * a2 * a1 - 27 * a0 - 2 * a2 * a2 * a2) / 54;
            double D = Q * Q * Q + R * R;
            if (D <= 0)
            {
                double theta = Math.Acos(R / Math.Sqrt(-(Q * Q * Q)));
                double sqrtQ = Math.Sqrt(-Q);
                roots[0] = 2 * sqrtQ * Math.Cos(theta / 3) - a2 / 3;
                roots[1] = 2 * sqrtQ * Math.Cos((theta + 2 * Math.PI) / 3) - a2 / 3;
                roots[2] = 2 * sqrtQ * Math.Cos((theta + 4 * Math.PI) / 3) - a2 / 3;
                return 3;
            }
            double sqrtD = Math.Sqrt(D);
            double S = Math.Cbrt(R + sqrtD);
            double T = Math.Cbrt(R - sqrtD);
            roots[0] = S + T - a2 / 3;
            return 1;
        }

        private static readonly double[][] LegendreGaussAbscissae =
        [
            [0.0],
            [-0.5773502691896257, 0.5773502691896257],
            [-0.7745966692414834, 0.0, 0.7745966692414834],
            [-0.3399810435848563, 0.3399810435848563, -0.8611363115940526, 0.8611363115940526],
            [0.0, -0.5384693101056831, 0.5384693101056831, -0.9061798459386640, 0.9061798459386640],
            [0.6612093864662645, -0.6612093864662645, -0.2386191860831969, 0.2386191860831969, -0.9324695142031521, 0.9324695142031521],
            [0.0, 0.4058451513773972, -0.4058451513773972, -0.7415311855993945, 0.7415311855993945, -0.9491079123427585, 0.9491079123427585],
            [-0.1834346424956498, 0.1834346424956498, -0.5255324099163290, 0.5255324099163290, -0.7966664774136267, 0.7966664774136267, -0.9602898564975363, 0.9602898564975363],
            [0.0, -0.8360311073266358, 0.8360311073266358, -0.9681602395076261, 0.9681602395076261, -0.3242534234038089, 0.3242534234038089, -0.6133714327005904, 0.6133714327005904],
            [-0.1488743389816312, 0.1488743389816312, -0.4333953941292472, 0.4333953941292472, -0.6794095682990244, 0.6794095682990244, -0.8650633666889845, 0.8650633666889845, -0.9739065285171717, 0.9739065285171717],
            [0.0, -0.2695431559523449, 0.2695431559523449, -0.5190961292068118, 0.5190961292068118, -0.7301520055740494, 0.7301520055740494, -0.8870625997680953, 0.8870625997680953, -0.9782286581460570, 0.9782286581460570]
        ];

        private static readonly double[][] LegendreGaussWeights =
        [
            [2.0],
            [1.0, 1.0],
            [0.8888888888888888, 0.5555555555555556, 0.5555555555555556],
            [0.6521451548625461, 0.6521451548625461, 0.3478548451374538, 0.3478548451374538],
            [0.5688888888888889, 0.4786286704993665, 0.4786286704993665, 0.2369268850561891, 0.2369268850561891],
            [0.3607615730481386, 0.3607615730481386, 0.4679139345726910, 0.4679139345726910, 0.1713244923791704, 0.1713244923791704],
            [0.4179591836734694, 0.3818300505051189, 0.3818300505051189, 0.2797053914892767, 0.2797053914892767, 0.1294849661688697, 0.1294849661688697],
            [0.3626837833783620, 0.3626837833783620, 0.3137066458778873, 0.3137066458778873, 0.2223810344533745, 0.2223810344533745, 0.1012285362903763, 0.1012285362903763],
            [0.3302393550012598, 0.1803807865240693, 0.1803807865240693, 0.0812743883615744, 0.0812743883615744, 0.3123470770400029, 0.3123470770400029],
            [0.2955242247147529, 0.2955242247147529, 0.2692667193099963, 0.2692667193099963, 0.2190863625159820, 0.2190863625159820, 0.1494513491505806, 0.1494513491505806, 0.0666713443086881, 0.0666713443086881],
            [0.3275397611838975, 0.2628045445102467, 0.2628045445102467, 0.2331937645919905, 0.2331937645919905, 0.1862902109277343, 0.1862902109277343, 0.1255803694649046, 0.1255803694649046, 0.0556685671161737, 0.0556685671161737]
        ];



        /// <summary>
        /// 使用Legendre-Gauss积分计算函数在[a,b]上的定积分
        /// 参考GShark的LegendreGaussData实现
        /// gaussOrder取值范围1-10，对应积分点数1-20
        /// </summary>
        public static double GaussLegendreIntegrate(Func<double, double> f, double a, double b, int gaussOrder = 5)
        {
            int order = Math.Max(1, Math.Min(gaussOrder, 10));
            var t = LegendreGaussAbscissae[order - 1];
            var w = LegendreGaussWeights[order - 1];

            double halfLength = (b - a) / 2.0;
            double midpoint = (a + b) / 2.0;
            double sum = 0.0;

            for (int i = 0; i < t.Length; i++)
            {
                double x = midpoint + halfLength * t[i];
                sum += w[i] * f(x);
            }

            return halfLength * sum;
        }

        /// <summary>
        /// 使用高斯消元法（列主元）求解线性方程组 Ax=b
        /// 参考NURBS Book和GShark的线性求解实现
        /// </summary>
        public static double[]? SolveLinearSystem(double[,] A, double[] b)
        {
            int n = b.Length;
            if (A.GetLength(0) != n || A.GetLength(1) != n)
                return null;

            double[,] aug = new double[n, n + 1];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    aug[i, j] = A[i, j];
                aug[i, n] = b[i];
            }

            for (int col = 0; col < n; col++)
            {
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

                if (maxVal < 1e-15)
                    return null;

                if (maxRow != col)
                {
                    for (int j = 0; j <= n; j++)
                    {
                        (aug[col, j], aug[maxRow, j]) = (aug[maxRow, j], aug[col, j]);
                    }
                }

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

            double[] x = new double[n];
            for (int i = 0; i < n; i++)
                x[i] = aug[i, n];

            return x;
        }

        /// <summary>
        /// 使用最小二乘法求解超定方程组
        /// 构造法方程 A^T*A*x = A^T*b，然后使用高斯消元法求解
        /// </summary>
        public static double[][] SolveLeastSquares(double[,] A, double[][] b)
        {
            int m = A.GetLength(0);
            int n = A.GetLength(1);
            int numRhs = b.Length;

            double[,] ATA = new double[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    double sum = 0;
                    for (int k = 0; k < m; k++)
                        sum += A[k, i] * A[k, j];
                    ATA[i, j] = sum;
                }
            }

            double[][] result = new double[numRhs][];
            for (int r = 0; r < numRhs; r++)
            {
                double[] ATb = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double sum = 0;
                    for (int k = 0; k < m; k++)
                        sum += A[k, i] * b[r][k];
                    ATb[i] = sum;
                }

                result[r] = SolveLinearSystem(ATA, ATb)!;
            }

            return result;
        }

        /// <summary>
        /// 计算弦长参数化
        /// 将一组空间点映射到参数域[0,1]上
        /// 参考NURBS Book式(9.5)和GShark的ComputeChordLengthParameters
        /// </summary>
        public static double[] ComputeChordLengthParameters(IReadOnlyList<Point3d> points)
        {
            int n = points.Count;
            if (n < 2)
                return [0.0];

            double[] parameters = new double[n];
            parameters[0] = 0.0;

            double totalLength = 0.0;
            for (int i = 1; i < n; i++)
            {
                totalLength += points[i].DistanceTo(points[i - 1]);
                parameters[i] = totalLength;
            }

            if (totalLength < Epsilon)
            {
                for (int i = 0; i < n; i++)
                    parameters[i] = (double)i / (n - 1);
                return parameters;
            }

            for (int i = 0; i < n; i++)
                parameters[i] /= totalLength;

            return parameters;
        }

        /// <summary>
        /// 构造均匀夹紧节点向量
        /// 两端节点重复degree+1次，中间均匀分布
        /// 参考NURBS Book式(9.7)
        /// </summary>
        public static List<double> CreateClampedUniformKnotVector(int controlPointCount, int degree)
        {
            var knots = new List<double>();

            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            int innerKnotCount = controlPointCount - degree - 1;
            for (int i = 1; i <= innerKnotCount; i++)
                knots.Add((double)i / (innerKnotCount + 1));

            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        /// <summary>
        /// 根据参数值构造夹紧节点向量（使用平均参数法）
        /// 参考NURBS Book式(9.8)
        /// </summary>
        public static List<double> CreateAveragedKnotVector(double[] parameters, int degree)
        {
            int n = parameters.Length - 1;
            int m = n + degree + 1;
            var knots = new List<double>(new double[m + 1]);

            for (int i = 0; i <= degree; i++)
                knots[i] = 0.0;

            for (int j = 1; j <= n - degree; j++)
            {
                double sum = 0;
                for (int i = j; i <= j + degree - 1; i++)
                    sum += parameters[i];
                knots[j + degree] = sum / degree;
            }

            for (int i = m - degree; i <= m; i++)
                knots[i] = 1.0;

            return knots;
        }

        /// <summary>
        /// 计算三角形法向量（单位向量）
        /// 统一法线计算，消除各处重复的叉积+归一化代码
        /// </summary>
        /// <param name="a">三角形顶点A</param>
        /// <param name="b">三角形顶点B</param>
        /// <param name="c">三角形顶点C</param>
        /// <returns>单位法向量，退化三角形返回Zero</returns>
        public static Vector3d TriangleNormal(Point3d a, Point3d b, Point3d c)
        {
            Vector3d ab = b - a;
            Vector3d ac = c - a;
            Vector3d n = Vector3d.CrossProduct(ab, ac);
            if (!n.Unitize())
                return Vector3d.Zero;
            return n;
        }

        /// <summary>
        /// Rodrigues旋转公式：将向量v绕轴k旋转角度θ
        /// 委托给 Matrix3x3.Rotation 统一实现
        /// </summary>
        public static Vector3d RotateVectorAroundAxis(Vector3d v, Vector3d axis, double angle)
        {
            var rot = Matrix3x3.Rotation(angle, axis);
            return rot * v;
        }

        #region NaN/Inf 防护

        /// <summary>
        /// 判断双精度值是否为NaN或无穷大
        /// 比 IsValidDouble 更轻量，不检查 UnsetValue
        /// 参考 Open3D 法向量处理中的 NaN/Inf 检查模式
        /// </summary>
        public static bool IsNaNOrInfinity(double value)
            => double.IsNaN(value) || double.IsInfinity(value);

        /// <summary>
        /// 判断向量的任何分量是否为NaN或无穷大
        /// 参考 Open3D 法向量处理中的 NaN/Inf 检查模式
        /// </summary>
        public static bool IsNaNOrInfinity(Vector3d v)
            => IsNaNOrInfinity(v.X) || IsNaNOrInfinity(v.Y) || IsNaNOrInfinity(v.Z);

        /// <summary>
        /// 判断点的任何坐标是否为NaN或无穷大
        /// 参考 Open3D 法向量处理中的 NaN/Inf 检查模式
        /// </summary>
        public static bool IsNaNOrInfinity(Point3d p)
            => IsNaNOrInfinity(p.X) || IsNaNOrInfinity(p.Y) || IsNaNOrInfinity(p.Z);

        /// <summary>
        /// 清理点的NaN/Inf值
        /// 将NaN替换为0，将Inf替换为对应方向的 Precision.Infinite * 0.5
        /// 超大值钳制到有效范围
        /// </summary>
        public static Point3d Sanitize(Point3d p)
            => new(ClampCoordinate(p.X), ClampCoordinate(p.Y), ClampCoordinate(p.Z));

        /// <summary>
        /// 清理向量的NaN/Inf值
        /// 将NaN替换为0，将Inf替换为对应方向的 Precision.Infinite * 0.5
        /// 超大值钳制到有效范围
        /// </summary>
        public static Vector3d Sanitize(Vector3d v)
            => new(ClampCoordinate(v.X), ClampCoordinate(v.Y), ClampCoordinate(v.Z));

        /// <summary>
        /// 验证几何运算结果点
        /// 如果包含NaN/Inf，将其设为 Point3d.Unset 并返回false；否则返回true
        /// 用于几何计算后对结果进行安全校验，防止无效数据传播
        /// </summary>
        public static bool ValidateGeometryResult(ref Point3d point)
        {
            if (IsNaNOrInfinity(point))
            {
                point = Point3d.Unset;
                return false;
            }
            return true;
        }

        /// <summary>
        /// 验证几何运算结果向量
        /// 如果包含NaN/Inf，将其设为 Vector3d.Zero 并返回false；否则返回true
        /// 用于几何计算后对结果进行安全校验，防止无效数据传播
        /// </summary>
        public static bool ValidateGeometryResult(ref Vector3d vector)
        {
            if (IsNaNOrInfinity(vector))
            {
                vector = Vector3d.Zero;
                return false;
            }
            return true;
        }

        #endregion

        #region Newton-Raphson 迭代求根

        /// <summary>
        /// 一维 Newton-Raphson 迭代求根
        /// 参考 OCCT 的 Newton 迭代实现
        /// 求解 f(x) = 0 的根，从初始猜测值 x 开始迭代
        /// </summary>
        /// <param name="f">目标函数 f(x)</param>
        /// <param name="df">目标函数的导数 f'(x)</param>
        /// <param name="x">初始猜测值（输入）和根（输出），通过引用修改</param>
        /// <param name="maxIterations">最大迭代次数（默认20）</param>
        /// <param name="tolerance">收敛容差（默认使用 Precision.Confusion）</param>
        /// <returns>是否收敛到根</returns>
        public static bool NewtonRaphson(Func<double, double> f, Func<double, double> df, ref double x, int maxIterations = 20, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = Precision.Confusion;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                double fx = f(x);
                if (Math.Abs(fx) < tolerance)
                    return true;

                double dfx = df(x);

                // 导数接近零时钳制步长，防止除零和过大步长
                if (Math.Abs(dfx) < 1e-15)
                    dfx = dfx >= 0 ? 1e-15 : -1e-15;

                double dx = fx / dfx;

                // 钳制步长大小，防止迭代发散
                const double maxStep = 1e8;
                if (Math.Abs(dx) > maxStep)
                    dx = Math.Sign(dx) * maxStep;

                x -= dx;

                // 检查 x 是否为有效值
                if (!IsValidDouble(x))
                    return false;
            }

            // 达到最大迭代次数，检查最终残差
            return Math.Abs(f(x)) < tolerance;
        }

        /// <summary>
        /// 二维 Newton-Raphson 迭代求根
        /// 参考 OCCT 的 Newton 迭代实现
        /// 求解 f(x) = 0 的根，其中 f 返回2个残差，x 为2维向量
        /// 使用 SolveLinearSystem 求解雅可比方程得到增量
        /// </summary>
        /// <param name="f">返回2个残差的函数 f(x)</param>
        /// <param name="jacobian">返回2×2雅可比矩阵的函数 J(x)</param>
        /// <param name="x">初始猜测值（输入）和根（输出），长度为2，通过引用修改</param>
        /// <param name="maxIterations">最大迭代次数（默认20）</param>
        /// <param name="tolerance">收敛容差（默认使用 Precision.Confusion）</param>
        /// <returns>是否收敛到根</returns>
        public static bool NewtonRaphson2D(Func<double[], double[]> f, Func<double[], double[,]> jacobian, double[] x, int maxIterations = 20, double tolerance = -1)
        {
            if (tolerance < 0)
                tolerance = Precision.Confusion;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                double[] fx = f(x);

                // 检查残差是否已收敛
                double residual = Math.Sqrt(fx[0] * fx[0] + fx[1] * fx[1]);
                if (residual < tolerance)
                    return true;

                // 计算雅可比矩阵
                double[,] J = jacobian(x);

                // 求解 J * dx = -f(x)，即 dx = -J^{-1} * f(x)
                double[] negFx = [-fx[0], -fx[1]];
                double[]? dx = SolveLinearSystem(J, negFx);

                if (dx is null)
                    return false;

                // 钳制步长大小，防止迭代发散
                double stepSize = Math.Sqrt(dx[0] * dx[0] + dx[1] * dx[1]);
                const double maxStep = 1e8;
                if (stepSize > maxStep)
                {
                    double scale = maxStep / stepSize;
                    dx[0] *= scale;
                    dx[1] *= scale;
                }

                x[0] += dx[0];
                x[1] += dx[1];

                // 检查 x 是否为有效值
                if (!IsValidDouble(x[0]) || !IsValidDouble(x[1]))
                    return false;
            }

            // 达到最大迭代次数，检查最终残差
            double[] finalFx = f(x);
            double finalResidual = Math.Sqrt(finalFx[0] * finalFx[0] + finalFx[1] * finalFx[1]);
            return finalResidual < tolerance;
        }

        #endregion

        #region BFGS 优化器

        /// <summary>
        /// BFGS拟牛顿优化器
        /// 参考 GShark 的 BFGS 实现
        /// 用于曲线拟合/能量最小化等无约束优化问题
        /// 最小化目标函数 f(x)，x为n维向量
        /// </summary>
        /// <param name="objective">目标函数，输入n维向量，返回标量值</param>
        /// <param name="gradient">梯度函数，输入n维向量，返回n维梯度向量</param>
        /// <param name="x">初始猜测值（输入）和最优解（输出）</param>
        /// <param name="maxIterations">最大迭代次数（默认100）</param>
        /// <param name="tolerance">收敛容差（默认Precision.Approximation = 1e-6）</param>
        /// <returns>是否收敛</returns>
        public static bool BFGS(Func<double[], double> objective, Func<double[], double[]> gradient, double[] x, int maxIterations = 100, double tolerance = -1)
        {
            if (tolerance < 0) tolerance = Precision.Approximation;

            int n = x.Length;
            if (n == 0) return false;

            // 初始化逆Hessian近似为单位矩阵
            double[,] H = new double[n, n];
            for (int i = 0; i < n; i++) H[i, i] = 1.0;

            double[] grad = gradient(x);
            double fVal = objective(x);

            for (int iter = 0; iter < maxIterations; iter++)
            {
                // 检查梯度是否足够小（收敛条件）
                double gradNorm = 0;
                for (int i = 0; i < n; i++) gradNorm += grad[i] * grad[i];
                gradNorm = Math.Sqrt(gradNorm);
                if (gradNorm < tolerance) return true;

                // 计算搜索方向：p = -H * grad
                double[] p = new double[n];
                for (int i = 0; i < n; i++)
                {
                    p[i] = 0;
                    for (int j = 0; j < n; j++)
                        p[i] -= H[i, j] * grad[j];
                }

                // 线搜索（Armijo回溯法）
                double alpha = 1.0;
                double c1 = 1e-4; // Armijo条件常数
                double[] xNew = new double[n];
                double fNew;

                bool lineSearchSuccess = false;
                for (int ls = 0; ls < 30; ls++)
                {
                    for (int i = 0; i < n; i++) xNew[i] = x[i] + alpha * p[i];
                    fNew = objective(xNew);

                    // Armijo条件：f(x + α*p) ≤ f(x) + c1*α*grad^T*p
                    double directionalDerivative = 0;
                    for (int i = 0; i < n; i++) directionalDerivative += grad[i] * p[i];

                    if (fNew <= fVal + c1 * alpha * directionalDerivative)
                    {
                        lineSearchSuccess = true;
                        break;
                    }
                    alpha *= 0.5;
                }

                if (!lineSearchSuccess) break;

                // 计算新梯度
                double[] gradNew = gradient(xNew);
                fNew = objective(xNew);

                // 计算s和y
                double[] s = new double[n];
                double[] y = new double[n];
                for (int i = 0; i < n; i++)
                {
                    s[i] = xNew[i] - x[i];
                    y[i] = gradNew[i] - grad[i];
                }

                // 检查曲率条件：y^T*s > 0
                double ys = 0;
                for (int i = 0; i < n; i++) ys += y[i] * s[i];
                if (ys < 1e-15) break;

                // BFGS更新逆Hessian近似
                // H_new = (I - ρ*s*y^T)*H*(I - ρ*y*s^T) + ρ*s*s^T
                // 其中 ρ = 1/(y^T*s)
                double rho = 1.0 / ys;

                double[,] HNew = new double[n, n];
                for (int i = 0; i < n; i++)
                    for (int j = 0; j < n; j++)
                    {
                        double sum = H[i, j];
                        // 减去 ρ*(H*y)*s^T 和 ρ*s*(y^T*H) 的第(i,j)元素
                        double Hy_i = 0, yH_j = 0;
                        for (int k = 0; k < n; k++)
                        {
                            Hy_i += H[i, k] * y[k];
                            yH_j += y[k] * H[k, j];
                        }
                        sum -= rho * Hy_i * s[j];
                        sum -= rho * s[i] * yH_j;
                        sum += rho * rho * ys * s[i] * s[j]; // 修正项
                        sum += rho * s[i] * s[j]; // 加上 ρ*s*s^T
                        HNew[i, j] = sum;
                    }

                H = HNew;

                // 更新x和梯度
                for (int i = 0; i < n; i++) x[i] = xNew[i];
                grad = gradNew;
                fVal = fNew;
            }

            // 检查最终梯度
            double finalGradNorm = 0;
            for (int i = 0; i < n; i++) finalGradNorm += grad[i] * grad[i];
            return Math.Sqrt(finalGradNorm) < tolerance;
        }

        #endregion
    }
}
