namespace Feii.Shared.Config
{
    /// <summary>
    /// 精度上下文实现类
    /// 不可变对象，封装几何操作所需的全部精度参数
    /// 通过 DocumentSettings.CreatePrecisionContext() 或 PrecisionConfig.GetPrecisionContext() 创建
    /// </summary>
    public sealed class PrecisionContext : IPrecisionContext
    {
        /// <inheritdoc />
        public double AbsoluteTolerance { get; }

        /// <inheritdoc />
        public double AngleTolerance { get; }

        /// <inheritdoc />
        public double RelativeTolerance { get; }

        /// <inheritdoc />
        public IndustryDomain Industry { get; }

        /// <summary>
        /// 构造精度上下文
        /// </summary>
        /// <param name="absoluteTolerance">绝对公差（模型单位），必须大于0</param>
        /// <param name="angleTolerance">角度公差（弧度），必须大于0</param>
        /// <param name="relativeTolerance">相对公差（无量纲比例），必须大于0</param>
        /// <param name="industry">行业领域</param>
        /// <exception cref="ArgumentOutOfRangeException">公差值非正时抛出</exception>
        public PrecisionContext(double absoluteTolerance, double angleTolerance, double relativeTolerance, IndustryDomain industry)
        {
            if (absoluteTolerance <= 0)
                throw new ArgumentOutOfRangeException(nameof(absoluteTolerance), "绝对公差必须大于0");
            if (angleTolerance <= 0)
                throw new ArgumentOutOfRangeException(nameof(angleTolerance), "角度公差必须大于0");
            if (relativeTolerance <= 0)
                throw new ArgumentOutOfRangeException(nameof(relativeTolerance), "相对公差必须大于0");

            AbsoluteTolerance = absoluteTolerance;
            AngleTolerance = angleTolerance;
            RelativeTolerance = relativeTolerance;
            Industry = industry;
        }

        /// <summary>
        /// 默认精度上下文（机械行业，绝对公差0.001mm，角度公差1°≈0.01745rad，相对公差1%）
        /// 用于无文档上下文时的回退精度
        /// </summary>
        public static PrecisionContext Default => new(0.001, 0.0174532925199433, 0.01, IndustryDomain.Mechanical);

        /// <summary>
        /// 从文档设置创建精度上下文
        /// </summary>
        /// <param name="absoluteTolerance">绝对公差</param>
        /// <param name="angleToleranceRadians">角度公差（弧度）</param>
        /// <param name="relativeTolerance">相对公差</param>
        /// <param name="industry">行业领域</param>
        /// <returns>精度上下文实例</returns>
        public static PrecisionContext FromSettings(double absoluteTolerance, double angleToleranceRadians, double relativeTolerance, IndustryDomain industry)
            => new(absoluteTolerance, angleToleranceRadians, relativeTolerance, industry);
    }
}
