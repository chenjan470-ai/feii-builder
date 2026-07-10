namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位格式化器，提供数值的格式化显示和带单位字符串的解析
    /// 扩展支持角度、面积、体积单位的格式化和解析
    /// </summary>
    public static class UnitFormatter
    {
        private static readonly Dictionary<UnitType, string> s_symbols = new()
        {
            // 长度
            { UnitType.Microns, "μm" },
            { UnitType.Millimeters, "mm" },
            { UnitType.Centimeters, "cm" },
            { UnitType.Decimeters, "dm" },
            { UnitType.Meters, "m" },
            { UnitType.Dekameters, "dam" },
            { UnitType.Hectometers, "hm" },
            { UnitType.Kilometers, "km" },
            { UnitType.Megameters, "Mm" },
            { UnitType.Microinches, "μin" },
            { UnitType.Mils, "mil" },
            { UnitType.Inches, "in" },
            { UnitType.Feet, "ft" },
            { UnitType.Yards, "yd" },
            { UnitType.Miles, "mi" },
            { UnitType.PrinterPoints, "pt" },
            { UnitType.PrinterPicas, "pc" },
            { UnitType.NauticalMiles, "nmi" },
            // 角度
            { UnitType.Degrees, "°" },
            { UnitType.Radians, "rad" },
            { UnitType.Gradians, "gon" },
            // 面积
            { UnitType.SquareMillimeters, "mm²" },
            { UnitType.SquareCentimeters, "cm²" },
            { UnitType.SquareMeters, "m²" },
            { UnitType.SquareKilometers, "km²" },
            { UnitType.SquareInches, "in²" },
            { UnitType.SquareFeet, "ft²" },
            // 体积
            { UnitType.CubicMillimeters, "mm³" },
            { UnitType.CubicCentimeters, "cm³" },
            { UnitType.CubicMeters, "m³" },
            { UnitType.CubicInches, "in³" },
            { UnitType.CubicFeet, "ft³" },
            { UnitType.Liters, "L" }
        };

        private static readonly Dictionary<string, UnitType> s_symbolToUnit = new(StringComparer.OrdinalIgnoreCase)
        {
            // 长度
            { "μm", UnitType.Microns }, { "um", UnitType.Microns }, { "micron", UnitType.Microns },
            { "mm", UnitType.Millimeters },
            { "cm", UnitType.Centimeters },
            { "dm", UnitType.Decimeters },
            { "m", UnitType.Meters },
            { "dam", UnitType.Dekameters },
            { "hm", UnitType.Hectometers },
            { "km", UnitType.Kilometers },
            { "megameter", UnitType.Megameters },
            { "μin", UnitType.Microinches }, { "uin", UnitType.Microinches },
            { "mil", UnitType.Mils },
            { "in", UnitType.Inches }, { "\"", UnitType.Inches },
            { "ft", UnitType.Feet }, { "'", UnitType.Feet },
            { "yd", UnitType.Yards },
            { "mi", UnitType.Miles },
            { "pt", UnitType.PrinterPoints },
            { "pc", UnitType.PrinterPicas },
            { "nmi", UnitType.NauticalMiles },
            // 角度
            { "°", UnitType.Degrees }, { "deg", UnitType.Degrees }, { "degree", UnitType.Degrees },
            { "rad", UnitType.Radians }, { "radian", UnitType.Radians },
            { "gon", UnitType.Gradians }, { "grad", UnitType.Gradians }, { "gradian", UnitType.Gradians },
            // 面积
            { "mm²", UnitType.SquareMillimeters }, { "mm2", UnitType.SquareMillimeters },
            { "cm²", UnitType.SquareCentimeters }, { "cm2", UnitType.SquareCentimeters },
            { "m²", UnitType.SquareMeters }, { "m2", UnitType.SquareMeters },
            { "km²", UnitType.SquareKilometers }, { "km2", UnitType.SquareKilometers },
            { "in²", UnitType.SquareInches }, { "in2", UnitType.SquareInches },
            { "ft²", UnitType.SquareFeet }, { "ft2", UnitType.SquareFeet },
            // 体积
            { "mm³", UnitType.CubicMillimeters }, { "mm3", UnitType.CubicMillimeters },
            { "cm³", UnitType.CubicCentimeters }, { "cm3", UnitType.CubicCentimeters },
            { "m³", UnitType.CubicMeters }, { "m3", UnitType.CubicMeters },
            { "in³", UnitType.CubicInches }, { "in3", UnitType.CubicInches },
            { "ft³", UnitType.CubicFeet }, { "ft3", UnitType.CubicFeet },
            { "L", UnitType.Liters }, { "liter", UnitType.Liters }
        };

        /// <summary>
        /// 获取指定单位的显示符号
        /// </summary>
        public static string GetSymbol(UnitType unit)
        {
            return s_symbols.TryGetValue(unit, out var symbol) ? symbol : string.Empty;
        }

        /// <summary>
        /// 将数值格式化为带单位的字符串
        /// NaN 显示为 "---"，Infinity 显示为 "∞"，-Infinity 显示为 "-∞"
        /// </summary>
        public static string Format(double value, UnitType unit, int precision, bool showUnit = true)
        {
            if (double.IsNaN(value))
                return showUnit ? $"--- {GetSymbol(unit)}".TrimEnd() : "---";
            if (double.IsPositiveInfinity(value))
                return showUnit ? $"∞ {GetSymbol(unit)}".TrimEnd() : "∞";
            if (double.IsNegativeInfinity(value))
                return showUnit ? $"-∞ {GetSymbol(unit)}".TrimEnd() : "-∞";

            var formatted = value.ToString($"F{precision}", CultureInfo.InvariantCulture);
            if (!showUnit)
                return formatted;

            var symbol = GetSymbol(unit);
            return string.IsNullOrEmpty(symbol) ? formatted : $"{formatted} {symbol}";
        }

        /// <summary>
        /// 尝试解析带单位的字符串（如 "1234.56 mm"）为数值和单位类型
        /// </summary>
        public static bool TryParse(string input, out double value, out UnitType unit)
        {
            value = 0.0;
            unit = UnitType.None;

            if (string.IsNullOrWhiteSpace(input))
                return false;

            input = input.Trim();

            var lastSpaceIndex = input.LastIndexOf(' ');
            if (lastSpaceIndex > 0 && lastSpaceIndex < input.Length - 1)
            {
                var numberPart = input[..lastSpaceIndex].Trim();
                var symbolPart = input[(lastSpaceIndex + 1)..].Trim();

                if (!double.TryParse(numberPart, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsedValue))
                    return false;

                if (!s_symbolToUnit.TryGetValue(symbolPart, out var parsedUnit))
                    return false;

                value = parsedValue;
                unit = parsedUnit;
                return true;
            }

            if (double.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var bareValue))
            {
                value = bareValue;
                unit = UnitType.None;
                return true;
            }

            return false;
        }
    }
}
