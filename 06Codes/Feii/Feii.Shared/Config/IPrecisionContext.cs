namespace Feii.Shared.Config
{
    /// <summary>
    /// 精度上下文接口
    /// 封装几何创建和操作所需的精度参数，打通从文档设置到几何创建的精度传递链
    /// 对标 OCCT Precision / Rhino DocTolerance / CATIA 精度体系
    /// </summary>
    public interface IPrecisionContext
    {
        /// <summary>
        /// 绝对公差（模型单位）
        /// 用于点重合判断、曲线拟合、曲面逼近等实空间几何操作
        /// 对标 OCCT Precision.Confusion() / Rhino AbsoluteTolerance
        /// </summary>
        double AbsoluteTolerance { get; }

        /// <summary>
        /// 角度公差（弧度）
        /// 用于向量平行/垂直判断、切线连续性检查等角度相关操作
        /// 对标 OCCT Precision.Angular() / Rhino AngleToleranceRadians
        /// </summary>
        double AngleTolerance { get; }

        /// <summary>
        /// 相对公差（无量纲比例）
        /// 用于大尺度模型的相对偏差判断，公式：|a-b| &lt;= RelativeTolerance * |b|
        /// 对标 OCCT isRelative 模式 / CATIA Proportional 模式
        /// </summary>
        double RelativeTolerance { get; }

        /// <summary>
        /// 行业领域
        /// 决定精度体系的全局策略（建筑/机械/模具/仿真/科研/游戏/PCB）
        /// </summary>
        IndustryDomain Industry { get; }
    }
}
