using Feii.Shared.Config;

namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位系统接口，提供单位切换、转换、格式化和解析能力
    /// 支持与 PrecisionConfig 联动，自动根据行业领域调整显示精度
    /// </summary>
    public interface IUnitSystem
    {
        /// <summary>
        /// 当前活动单位类型
        /// </summary>
        UnitType CurrentUnit { get; set; }

        /// <summary>
        /// 显示精度（小数位数）
        /// 当关联了 PrecisionConfig 时，此值由 PrecisionConfig.GetDisplayPrecision 驱动
        /// </summary>
        int Precision { get; set; }

        /// <summary>
        /// 关联的精度配置，设置后显示精度自动跟随行业领域变化
        /// </summary>
        IPrecisionConfig? PrecisionConfig { get; set; }

        /// <summary>
        /// 将数值从源单位转换为目标单位
        /// </summary>
        double Convert(double value, UnitType fromUnit, UnitType toUnit);

        /// <summary>
        /// 将数值格式化为带单位的字符串
        /// </summary>
        string Format(double value, UnitType unit, bool showUnit = true);

        /// <summary>
        /// 尝试解析带单位的字符串为数值和单位类型
        /// </summary>
        bool TryParse(string input, out double value, out UnitType unit);

        /// <summary>获取指定单位的符号（如"mm"、"m"）</summary>
        string GetUnitSymbol(UnitType unit);

        /// <summary>获取指定单位的显示名称（如"毫米"、"米"）</summary>
        string GetUnitName(UnitType unit);

        /// <summary>
        /// 当前单位变更时触发
        /// </summary>
        event EventHandler<UnitChangedEventArgs> UnitChanged;
    }
}
