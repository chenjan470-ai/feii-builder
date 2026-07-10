using Feii.Shared.Units;

namespace Feii.Shared.Config
{

    /// <summary>
    /// 精度配置接口
    /// </summary>
    public interface IPrecisionConfig
    {
        /// <summary>当前行业领域</summary>
        IndustryDomain CurrentDomain { get; set; }

        /// <summary>
        /// 获取指定行业和终端的计算精度
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <param name="terminal">终端类型</param>
        /// <returns>计算精度值</returns>
        double GetPrecision(IndustryDomain domain, TerminalType terminal);

        /// <summary>
        /// 获取指定行业的建模容差
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>建模容差值</returns>
        double GetModelingTolerance(IndustryDomain domain);

        /// <summary>
        /// 获取指定行业的显示精度（小数位数）
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>显示精度位数</returns>
        int GetDisplayPrecision(IndustryDomain domain);

        /// <summary>
        /// 获取指定行业的角度公差（弧度）
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>角度公差（弧度）</returns>
        double GetAngleTolerance(IndustryDomain domain);

        /// <summary>
        /// 获取指定行业的相对公差（无量纲比例）
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>相对公差（0~1之间的比例值）</returns>
        double GetRelativeTolerance(IndustryDomain domain);

        /// <summary>
        /// 获取指定行业的默认单位
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>默认单位类型</returns>
        UnitType GetDefaultUnit(IndustryDomain domain);

        /// <summary>
        /// 设置自定义精度覆盖
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <param name="terminal">终端类型</param>
        /// <param name="precision">自定义精度值</param>
        void SetCustomPrecision(IndustryDomain domain, TerminalType terminal, double precision);

        /// <summary>
        /// 从配置创建指定行业的精度上下文
        /// 将行业级的建模公差、角度公差、相对公差封装为IPrecisionContext
        /// 用于无文档上下文时从全局配置获取精度参数
        /// </summary>
        /// <param name="domain">行业领域</param>
        /// <returns>精度上下文实例</returns>
        IPrecisionContext GetPrecisionContext(IndustryDomain domain);
    }

}
