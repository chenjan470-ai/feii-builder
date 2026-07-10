namespace Feii.Shared.Units
{
    /// <summary>
    /// 长度单位枚举，用于文档级模型单位设置
    /// <para>对标 Rhino.UnitSystem，仅包含建模常用长度单位。</para>
    /// <para>更全面的单位类型（含面积、体积等）见 <see cref="UnitType"/>。</para>
    /// <para>转换系数以米为基准，例如 Millimeter 换算 0.001m。</para>
    /// </summary>
    public enum LengthUnit
    {
        /// <summary>毫米 (0.001 m)，默认单位</summary>
        Millimeter = 0,

        /// <summary>厘米 (0.01 m)</summary>
        Centimeter = 1,

        /// <summary>米 (1.0 m)</summary>
        Meter = 2,

        /// <summary>千米 (1000.0 m)</summary>
        Kilometer = 3,

        /// <summary>英寸 (0.0254 m)</summary>
        Inch = 4,

        /// <summary>英尺 (0.3048 m)</summary>
        Foot = 5,

        /// <summary>微英寸 (2.54e-8 m)</summary>
        Microinch = 6,

        /// <summary>密耳 (2.54e-5 m)</summary>
        Mil = 7,

        /// <summary>自定义单位，换算系数由 CustomUnitInMeters 指定</summary>
        Custom = 99
    }

    /// <summary>
    /// 长度单位辅助方法，提供转换系数、符号和名称查询
    /// </summary>
    public static class LengthUnitHelper
    {
        /// <summary>
        /// 长度单位到米的转换系数
        /// </summary>
        private static readonly Dictionary<LengthUnit, double> s_factorsToMeters = new()
        {
            { LengthUnit.Millimeter, 0.001 },
            { LengthUnit.Centimeter, 0.01 },
            { LengthUnit.Meter, 1.0 },
            { LengthUnit.Kilometer, 1000.0 },
            { LengthUnit.Inch, 0.0254 },
            { LengthUnit.Foot, 0.3048 },
            { LengthUnit.Microinch, 2.54e-8 },
            { LengthUnit.Mil, 2.54e-5 }
        };

        /// <summary>
        /// 长度单位符号
        /// </summary>
        private static readonly Dictionary<LengthUnit, string> s_symbols = new()
        {
            { LengthUnit.Millimeter, "mm" },
            { LengthUnit.Centimeter, "cm" },
            { LengthUnit.Meter, "m" },
            { LengthUnit.Kilometer, "km" },
            { LengthUnit.Inch, "in" },
            { LengthUnit.Foot, "ft" },
            { LengthUnit.Microinch, "μin" },
            { LengthUnit.Mil, "mil" },
            { LengthUnit.Custom, "custom" }
        };

        /// <summary>
        /// 长度单位中文名称
        /// </summary>
        private static readonly Dictionary<LengthUnit, string> s_chineseNames = new()
        {
            { LengthUnit.Millimeter, "毫米" },
            { LengthUnit.Centimeter, "厘米" },
            { LengthUnit.Meter, "米" },
            { LengthUnit.Kilometer, "千米" },
            { LengthUnit.Inch, "英寸" },
            { LengthUnit.Foot, "英尺" },
            { LengthUnit.Microinch, "微英寸" },
            { LengthUnit.Mil, "密耳" },
            { LengthUnit.Custom, "自定义" }
        };

        /// <summary>
        /// 获取长度单位到米的换算系数
        /// </summary>
        /// <param name="unit">长度单位</param>
        /// <param name="customFactor">自定义单位换算系数（仅当 unit=Custom 时使用）</param>
        /// <returns>换算系数</returns>
        public static double GetFactorToMeters(LengthUnit unit, double customFactor = 1.0)
        {
            return unit == LengthUnit.Custom
                ? customFactor
                : s_factorsToMeters.TryGetValue(unit, out var factor) ? factor : 1.0;
        }

        /// <summary>
        /// 获取长度单位符号
        /// </summary>
        public static string GetSymbol(LengthUnit unit)
        {
            return s_symbols.TryGetValue(unit, out var symbol) ? symbol : string.Empty;
        }

        /// <summary>
        /// 获取长度单位中文名称
        /// </summary>
        public static string GetChineseName(LengthUnit unit)
        {
            return s_chineseNames.TryGetValue(unit, out var name) ? name : string.Empty;
        }

        /// <summary>
        /// 将值从指定长度单位转换为米
        /// </summary>
        public static double ConvertToMeters(double value, LengthUnit unit, double customFactor = 1.0)
        {
            return value * GetFactorToMeters(unit, customFactor);
        }

        /// <summary>
        /// 将米值转换为指定长度单位
        /// </summary>
        public static double ConvertFromMeters(double valueInMeters, LengthUnit unit, double customFactor = 1.0)
        {
            var factor = GetFactorToMeters(unit, customFactor);
            return factor != 0 ? valueInMeters / factor : valueInMeters;
        }

        /// <summary>
        /// 将 LengthUnit 转换为对应的 UnitType
        /// </summary>
        public static UnitType ToUnitType(LengthUnit unit) => unit switch
        {
            LengthUnit.Millimeter => UnitType.Millimeters,
            LengthUnit.Centimeter => UnitType.Centimeters,
            LengthUnit.Meter => UnitType.Meters,
            LengthUnit.Kilometer => UnitType.Kilometers,
            LengthUnit.Inch => UnitType.Inches,
            LengthUnit.Foot => UnitType.Feet,
            LengthUnit.Microinch => UnitType.Microinches,
            LengthUnit.Mil => UnitType.Mils,
            _ => UnitType.None
        };

        /// <summary>
        /// 将 UnitType 转换为对应的 LengthUnit（不支持时返回 null）
        /// </summary>
        public static LengthUnit? FromUnitType(UnitType unitType) => unitType switch
        {
            UnitType.Millimeters => LengthUnit.Millimeter,
            UnitType.Centimeters => LengthUnit.Centimeter,
            UnitType.Meters => LengthUnit.Meter,
            UnitType.Kilometers => LengthUnit.Kilometer,
            UnitType.Inches => LengthUnit.Inch,
            UnitType.Feet => LengthUnit.Foot,
            UnitType.Microinches => LengthUnit.Microinch,
            UnitType.Mils => LengthUnit.Mil,
            _ => null
        };
    }
}
