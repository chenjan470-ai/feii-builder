namespace Feii.Shared.Units
{
    /// <summary>
    /// 角度单位枚举
    /// <para>对标 Rhino.AngleUnitSystem，支持度/弧度/梯度三种角度表示。</para>
    /// </summary>
    public enum AngleUnit
    {
        /// <summary>度（默认），直角=90°</summary>
        Degree = 0,

        /// <summary>弧度，直角=π/2</summary>
        Radian = 1,

        /// <summary>梯度（Gradian），直角=100梯度</summary>
        Gradian = 2
    }

    /// <summary>
    /// 角度单位辅助方法，提供转换和格式化能力
    /// </summary>
    public static class AngleUnitHelper
    {
        /// <summary>
        /// 角度单位符号
        /// </summary>
        private static readonly Dictionary<AngleUnit, string> s_symbols = new()
        {
            { AngleUnit.Degree, "°" },
            { AngleUnit.Radian, "rad" },
            { AngleUnit.Gradian, "gon" }
        };

        /// <summary>
        /// 获取角度单位符号
        /// </summary>
        public static string GetSymbol(AngleUnit unit)
        {
            return s_symbols.TryGetValue(unit, out var symbol) ? symbol : string.Empty;
        }

        /// <summary>
        /// 将角度值从指定单位转换为度
        /// </summary>
        public static double ConvertToDegrees(double value, AngleUnit fromUnit) => fromUnit switch
        {
            AngleUnit.Degree => value,
            AngleUnit.Radian => value * 180.0 / Math.PI,
            AngleUnit.Gradian => value * 0.9,
            _ => value
        };

        /// <summary>
        /// 将角度值从度转换为指定单位
        /// </summary>
        public static double ConvertFromDegrees(double degrees, AngleUnit toUnit) => toUnit switch
        {
            AngleUnit.Degree => degrees,
            AngleUnit.Radian => degrees * Math.PI / 180.0,
            AngleUnit.Gradian => degrees / 0.9,
            _ => degrees
        };

        /// <summary>
        /// 将 AngleUnit 转换为对应的 UnitType
        /// </summary>
        public static UnitType ToUnitType(AngleUnit unit) => unit switch
        {
            AngleUnit.Degree => UnitType.Degrees,
            AngleUnit.Radian => UnitType.Radians,
            AngleUnit.Gradian => UnitType.Gradians,
            _ => UnitType.None
        };

        /// <summary>
        /// 将 UnitType 转换为对应的 AngleUnit（不支持时返回 null）
        /// </summary>
        public static AngleUnit? FromUnitType(UnitType unitType) => unitType switch
        {
            UnitType.Degrees => AngleUnit.Degree,
            UnitType.Radians => AngleUnit.Radian,
            UnitType.Gradians => AngleUnit.Gradian,
            _ => null
        };
    }
}
