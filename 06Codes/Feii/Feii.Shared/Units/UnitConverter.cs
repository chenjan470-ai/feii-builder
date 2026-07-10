namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位转换器，提供基于基准的静态无状态单位换算
    /// 扩展支持角度、面积、体积单位的转换
    /// 参考 RhinoCommon UnitSystem 的转换系数设计
    /// </summary>
    public static class UnitConverter
    {
        /// <summary>
        /// 长度单位到米的转换系数
        /// </summary>
        private static readonly Dictionary<UnitType, double> s_lengthFactors = new()
        {
            { UnitType.Microns, 1e-6 },
            { UnitType.Millimeters, 0.001 },
            { UnitType.Centimeters, 0.01 },
            { UnitType.Decimeters, 0.1 },
            { UnitType.Meters, 1.0 },
            { UnitType.Dekameters, 10.0 },
            { UnitType.Hectometers, 100.0 },
            { UnitType.Kilometers, 1000.0 },
            { UnitType.Megameters, 1e6 },
            { UnitType.Microinches, 2.54e-8 },
            { UnitType.Mils, 2.54e-5 },
            { UnitType.Inches, 0.0254 },
            { UnitType.Feet, 0.3048 },
            { UnitType.Yards, 0.9144 },
            { UnitType.Miles, 1609.344 },
            { UnitType.PrinterPoints, 0.0254 / 72.0 },
            { UnitType.PrinterPicas, 0.0254 / 6.0 },
            { UnitType.NauticalMiles, 1852.0 }
        };

        /// <summary>
        /// 面积单位到平方米的转换系数
        /// </summary>
        private static readonly Dictionary<UnitType, double> s_areaFactors = new()
        {
            { UnitType.SquareMillimeters, 1e-6 },
            { UnitType.SquareCentimeters, 1e-4 },
            { UnitType.SquareMeters, 1.0 },
            { UnitType.SquareKilometers, 1e6 },
            { UnitType.SquareInches, 0.0254 * 0.0254 },
            { UnitType.SquareFeet, 0.3048 * 0.3048 }
        };

        /// <summary>
        /// 体积单位到立方米的转换系数
        /// </summary>
        private static readonly Dictionary<UnitType, double> s_volumeFactors = new()
        {
            { UnitType.CubicMillimeters, 1e-9 },
            { UnitType.CubicCentimeters, 1e-6 },
            { UnitType.CubicMeters, 1.0 },
            { UnitType.CubicInches, 0.0254 * 0.0254 * 0.0254 },
            { UnitType.CubicFeet, 0.3048 * 0.3048 * 0.3048 },
            { UnitType.Liters, 0.001 }
        };

        /// <summary>
        /// 获取指定单位类别
        /// </summary>
        public static UnitCategory GetCategory(UnitType unit)
        {
            return unit switch
            {
                UnitType.None or UnitType.Unset => UnitCategory.None,
                >= UnitType.Microns and <= UnitType.NauticalMiles => UnitCategory.Length,
                >= UnitType.Degrees and <= UnitType.Gradians => UnitCategory.Angle,
                >= UnitType.SquareMillimeters and <= UnitType.SquareFeet => UnitCategory.Area,
                >= UnitType.CubicMillimeters and <= UnitType.Liters => UnitCategory.Volume,
                _ => UnitCategory.None
            };
        }

        /// <summary>
        /// 获取指定长度单位到米的转换系数
        /// </summary>
        public static double GetFactor(UnitType unit)
        {
            return s_lengthFactors.TryGetValue(unit, out var factor) ? factor : 1.0;
        }

        /// <summary>
        /// 将数值从源单位转换为目标单位
        /// 仅支持同类别单位之间的转换
        /// 不支持的单位返回 NaN
        /// </summary>
        public static double Convert(double value, UnitType fromUnit, UnitType toUnit)
        {
            if (fromUnit == toUnit)
                return value;

            var category = GetCategory(fromUnit);
            if (category != GetCategory(toUnit) || category == UnitCategory.None)
                return double.NaN;

            return category switch
            {
                UnitCategory.Length => ConvertByFactors(value, fromUnit, toUnit, s_lengthFactors),
                UnitCategory.Angle => ConvertAngle(value, fromUnit, toUnit),
                UnitCategory.Area => ConvertByFactors(value, fromUnit, toUnit, s_areaFactors),
                UnitCategory.Volume => ConvertByFactors(value, fromUnit, toUnit, s_volumeFactors),
                _ => double.NaN
            };
        }

        /// <summary>
        /// 判断指定的单位类型是否受支持
        /// </summary>
        public static bool IsSupported(UnitType unit)
        {
            return GetCategory(unit) != UnitCategory.None || unit == UnitType.None;
        }

        /// <summary>
        /// 使用系数表进行换算
        /// </summary>
        private static double ConvertByFactors(double value, UnitType fromUnit, UnitType toUnit,
            Dictionary<UnitType, double> factors)
        {
            if (!factors.TryGetValue(fromUnit, out var fromFactor) ||
                !factors.TryGetValue(toUnit, out var toFactor))
                return double.NaN;

            return value * (fromFactor / toFactor);
        }

        /// <summary>
        /// 角度单位转换
        /// 以弧度为基准：度→弧度 = deg * π/180，梯度→弧度 = grad * π/200
        /// </summary>
        private static double ConvertAngle(double value, UnitType fromUnit, UnitType toUnit)
        {
            // 先转为弧度
            double radians = fromUnit switch
            {
                UnitType.Degrees => value * Math.PI / 180.0,
                UnitType.Radians => value,
                UnitType.Gradians => value * Math.PI / 200.0,
                _ => double.NaN
            };

            if (double.IsNaN(radians))
                return double.NaN;

            // 再从弧度转为目标
            return toUnit switch
            {
                UnitType.Degrees => radians * 180.0 / Math.PI,
                UnitType.Radians => radians,
                UnitType.Gradians => radians * 200.0 / Math.PI,
                _ => double.NaN
            };
        }
    }
}
