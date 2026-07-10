namespace Feii.Core.Geometry
{
    /// <summary>
    /// 分层精度体系
    /// 参考 OCCT Precision.hxx 实现
    /// 提供不同几何操作场景的推荐精度值
    /// </summary>
    public static class Precision
    {
        /// <summary>
        /// 角度精度 (1e-12)
        /// 用于检查两个角度是否相等（弧度）
        /// 也用于检查向量是否平行或垂直
        /// </summary>
        public static double Angular => 1e-12;

        /// <summary>
        /// 方向点积容差 (1e-6)
        /// 用于通过点积判断向量方向是否一致（dot > 1.0 - DirectionTolerance）
        /// 对应角度约 0.0014 弧度 ≈ 0.08°，适用于几何体法线/切线方向判断
        /// 与 Angular 的区别：Angular 用于角度值直接比较，DirectionTolerance 用于点积比较
        /// </summary>
        public static double DirectionTolerance => 1e-6;

        /// <summary>
        /// 距离精度/混淆精度 (1e-7)
        /// 用于检查两点在实空间是否重合
        /// 用于检查向量是否为零
        /// 这是几何操作的基础精度
        /// </summary>
        public static double Confusion => 1e-7;

        /// <summary>
        /// Confusion 的平方
        /// 用于距离平方比较，提高性能
        /// </summary>
        public static double SquareConfusion => Confusion * Confusion;

        /// <summary>
        /// 零值容差 (2^-32 ≈ 2.328e-10)
        /// 用于判断浮点运算结果是否可视为零
        /// 对标 RhinoCommon RhinoMath.ZeroTolerance
        /// </summary>
        public static double ZeroTolerance => Math.Pow(2, -32);

        /// <summary>
        /// 交集精度 (1e-9)
        /// 用于交集算法判断是否达到解
        /// 比 Confusion 更严格，确保交集点确实在交集上
        /// </summary>
        public static double Intersection => Confusion * 0.01;

        /// <summary>
        /// 近似精度 (1e-6)
        /// 用于近似算法，比 Confusion 更宽松
        /// 平衡计算时间和精度
        /// </summary>
        public static double Approximation => Confusion * 10.0;

        /// <summary>
        /// 机器精度 (DBL_EPSILON ≈ 2.22e-16)
        /// 用于底层数值计算和浮点比较
        /// 这是双精度浮点运算的基本限制
        /// 不应用于几何比较
        /// 注意：double.Epsilon = 4.94e-324 是非规格化最小正值，不是机器精度
        /// </summary>
        public static double Computational => 2.2204460492503131e-16;

        /// <summary>
        /// Computational 的平方
        /// 用于平方值比较
        /// </summary>
        public static double SquareComputational => Computational * Computational;

        /// <summary>
        /// 无穷大阈值 (2e100)
        /// 用于判断数值是否可视为无穷大
        /// </summary>
        public static double Infinite => 2e100;

        /// <summary>
        /// 将实空间精度转换为参数空间精度
        /// T 是曲线或曲面切线的平均长度
        /// 公式：P / T
        /// </summary>
        public static double Parametric(double realPrecision, double tangentLength) => realPrecision / tangentLength;

        /// <summary>
        /// 默认参数空间精度
        /// 假设参数变化1对应长度100
        /// </summary>
        public static double Parametric(double realPrecision) => realPrecision * 0.01;

        /// <summary>
        /// 参数空间混淆精度（默认）
        /// 用于参数空间两点重合判断
        /// </summary>
        public static double PConfusionDefault => Confusion * 0.01;

        /// <summary>
        /// PConfusion 的平方
        /// </summary>
        public static double SquarePConfusion => PConfusionDefault * PConfusionDefault;

        /// <summary>
        /// 参数空间交集精度（默认）
        /// </summary>
        public static double PIntersectionDefault => Intersection * 0.01;

        /// <summary>
        /// 参数空间近似精度（默认）
        /// </summary>
        public static double PApproximationDefault => Approximation * 0.01;

        /// <summary>
        /// 参数空间混淆精度（指定切线长度）
        /// </summary>
        public static double PConfusionWithTangent(double tangentLength) => Parametric(Confusion, tangentLength);

        /// <summary>
        /// 参数空间交集精度（指定切线长度）
        /// </summary>
        public static double PIntersectionWithTangent(double tangentLength) => Parametric(Intersection, tangentLength);

        /// <summary>
        /// 参数空间近似精度（指定切线长度）
        /// </summary>
        public static double PApproximationWithTangent(double tangentLength) => Parametric(Approximation, tangentLength);

        /// <summary>
        /// 判断数值是否为无穷大
        /// 当前阈值：|R| >= 1e100
        /// </summary>
        public static bool IsInfinite(double value) => Math.Abs(value) >= 0.5 * Infinite;

        /// <summary>
        /// 判断数值是否为正无穷大
        /// </summary>
        public static bool IsPositiveInfinite(double value) => value >= 0.5 * Infinite;

        /// <summary>
        /// 判断数值是否为负无穷大
        /// </summary>
        public static bool IsNegativeInfinite(double value) => value <= -0.5 * Infinite;

        /// <summary>
        /// 判断两点是否重合（使用 Confusion 精度）
        /// </summary>
        public static bool IsCoincident(Point3d p1, Point3d p2) => p1.DistanceTo(p2) < Confusion;

        /// <summary>
        /// 判断向量是否为零（使用 Confusion 精度）
        /// </summary>
        public static bool IsZeroVector(Vector3d v) => v.Length < Confusion;

        /// <summary>
        /// 判断两个向量是否平行（使用 Angular 精度）
        /// 返回 true 表示平行或反向平行
        /// </summary>
        public static bool IsParallel(Vector3d v1, Vector3d v2) => v1.IsParallelTo(v2, Angular) != 0;

        /// <summary>
        /// 判断两个向量是否垂直（使用 Angular 精度）
        /// </summary>
        public static bool IsPerpendicular(Vector3d v1, Vector3d v2) => v1.IsPerpendicularTo(v2, Angular);

        /// <summary>
        /// 判断角度是否相等（使用 Angular 精度）
        /// </summary>
        public static bool IsAngleEqual(double angle1, double angle2) => Math.Abs(angle1 - angle2) < Angular;

        /// <summary>
        /// 判断两个值是否接近（相对容差 + 绝对容差）
        /// 参考 NumPy isclose 和 Open3D IsClose 模板
        /// 公式：|a - b| &lt;= atol + rtol * |b|
        /// </summary>
        /// <param name="a">第一个值</param>
        /// <param name="b">第二个值（参考值）</param>
        /// <param name="rtol">相对容差（默认 1e-4，即 0.01%）</param>
        /// <param name="atol">绝对容差（默认 Confusion = 1e-7）</param>
        /// <returns>是否在容差范围内</returns>
        public static bool IsClose(double a, double b, double rtol = 1e-4, double atol = 1e-7)
        {
            double diff = Math.Abs(a - b);
            return diff <= atol + rtol * Math.Abs(b);
        }

        /// <summary>
        /// 判断两个3D点是否接近（相对容差 + 绝对容差）
        /// 使用距离公式和 IsClose 判断
        /// </summary>
        /// <param name="p1">第一个点</param>
        /// <param name="p2">第二个点</param>
        /// <param name="rtol">相对容差</param>
        /// <param name="atol">绝对容差</param>
        /// <returns>是否在容差范围内</returns>
        public static bool IsClose(Point3d p1, Point3d p2, double rtol = 1e-4, double atol = 1e-7)
        {
            double dist = p1.DistanceTo(p2);
            double refDist = Math.Max(p1.MaximumCoordinate, p2.MaximumCoordinate);
            return dist <= atol + rtol * refDist;
        }
    }
}