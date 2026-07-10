using Feii.Shared.Config;
using System.Globalization;

namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位系统实现类，提供线程安全的单位管理、转换、格式化和解析能力
    /// 支持与 PrecisionConfig 联动：设置 PrecisionConfig 后，显示精度自动跟随行业领域变化
    /// </summary>
    public class UnitSystem : IUnitSystem
    {
        private readonly object _lock = new();
        private UnitType _currentUnit = UnitType.Millimeters;
        private int _manualPrecision = 4;
        private IPrecisionConfig? _precisionConfig;
        private LengthUnit _lengthUnit = LengthUnit.Millimeter;
        private AngleUnit _angleUnit = AngleUnit.Degree;
        private int _lengthPrecision = 3;
        private int _anglePrecision = 1;
        private double _customUnitInMeters = 1.0;

        /// <summary>
        /// 当前活动单位类型，变更时触发 UnitChanged 事件
        /// </summary>
        public UnitType CurrentUnit
        {
            get
            {
                lock (_lock)
                {
                    return _currentUnit;
                }
            }
            set
            {
                UnitType oldUnit;
                lock (_lock)
                {
                    oldUnit = _currentUnit;
                    if (oldUnit == value)
                        return;
                    _currentUnit = value;
                }
                OnUnitChanged(oldUnit, value);
            }
        }

        /// <summary>
        /// 长度单位，默认 Millimeter
        /// </summary>
        public LengthUnit LengthUnit
        {
            get
            {
                lock (_lock)
                {
                    return _lengthUnit;
                }
            }
            set
            {
                lock (_lock)
                {
                    _lengthUnit = value;
                }
            }
        }

        /// <summary>
        /// 角度单位，默认 Degree
        /// </summary>
        public AngleUnit AngleUnit
        {
            get
            {
                lock (_lock)
                {
                    return _angleUnit;
                }
            }
            set
            {
                lock (_lock)
                {
                    _angleUnit = value;
                }
            }
        }

        /// <summary>
        /// 长度显示精度（小数位数），默认 3
        /// </summary>
        public int LengthPrecision
        {
            get
            {
                lock (_lock)
                {
                    return _lengthPrecision;
                }
            }
            set
            {
                lock (_lock)
                {
                    _lengthPrecision = Math.Max(0, value);
                }
            }
        }

        /// <summary>
        /// 角度显示精度（小数位数），默认 1
        /// </summary>
        public int AnglePrecision
        {
            get
            {
                lock (_lock)
                {
                    return _anglePrecision;
                }
            }
            set
            {
                lock (_lock)
                {
                    _anglePrecision = Math.Max(0, value);
                }
            }
        }

        /// <summary>
        /// 自定义单位换算系数（1个自定义单位=多少米），仅当 LengthUnit=Custom 时有效
        /// </summary>
        public double CustomUnitInMeters
        {
            get
            {
                lock (_lock)
                {
                    return _customUnitInMeters;
                }
            }
            set
            {
                lock (_lock)
                {
                    _customUnitInMeters = Math.Max(0, value);
                }
            }
        }

        /// <summary>
        /// 显示精度（小数位数）
        /// 当关联了 PrecisionConfig 时，读取当前行业的显示精度
        /// 手动设置此值时，仅在未关联 PrecisionConfig 时生效
        /// </summary>
        public int Precision
        {
            get
            {
                lock (_lock)
                {
                    if (_precisionConfig is not null)
                        return _precisionConfig.GetDisplayPrecision(_precisionConfig.CurrentDomain);
                    return _manualPrecision;
                }
            }
            set
            {
                lock (_lock)
                {
                    _manualPrecision = Math.Max(0, value);
                }
            }
        }

        /// <summary>
        /// 关联的精度配置，设置后显示精度自动跟随行业领域变化
        /// 设为 null 则断开联动，回退到手动精度值
        /// </summary>
        public IPrecisionConfig? PrecisionConfig
        {
            get
            {
                lock (_lock)
                {
                    return _precisionConfig;
                }
            }
            set
            {
                lock (_lock)
                {
                    _precisionConfig = value;
                }
            }
        }

        /// <summary>
        /// 当前单位变更时触发
        /// </summary>
        public event EventHandler<UnitChangedEventArgs>? UnitChanged;

        public double Convert(double value, UnitType fromUnit, UnitType toUnit)
        {
            return UnitConverter.Convert(value, fromUnit, toUnit);
        }

        public string Format(double value, UnitType unit, bool showUnit = true)
        {
            var precision = Precision;
            return UnitFormatter.Format(value, unit, precision, showUnit);
        }

        public bool TryParse(string input, out double value, out UnitType unit)
        {
            return UnitFormatter.TryParse(input, out value, out unit);
        }

        public string GetUnitSymbol(UnitType unit)
        {
            return UnitFormatter.GetSymbol(unit);
        }

        public string GetUnitName(UnitType unit)
        {
            return unit switch
            {
                // 长度
                UnitType.Microns => "微米",
                UnitType.Millimeters => "毫米",
                UnitType.Centimeters => "厘米",
                UnitType.Decimeters => "分米",
                UnitType.Meters => "米",
                UnitType.Dekameters => "十米",
                UnitType.Hectometers => "百米",
                UnitType.Kilometers => "千米",
                UnitType.Megameters => "兆米",
                UnitType.Microinches => "微英寸",
                UnitType.Mils => "密耳",
                UnitType.Inches => "英寸",
                UnitType.Feet => "英尺",
                UnitType.Yards => "码",
                UnitType.Miles => "英里",
                UnitType.PrinterPoints => "印刷点",
                UnitType.PrinterPicas => "印刷派卡",
                UnitType.NauticalMiles => "海里",
                // 角度
                UnitType.Degrees => "度",
                UnitType.Radians => "弧度",
                UnitType.Gradians => "梯度",
                // 面积
                UnitType.SquareMillimeters => "平方毫米",
                UnitType.SquareCentimeters => "平方厘米",
                UnitType.SquareMeters => "平方米",
                UnitType.SquareKilometers => "平方千米",
                UnitType.SquareInches => "平方英寸",
                UnitType.SquareFeet => "平方英尺",
                // 体积
                UnitType.CubicMillimeters => "立方毫米",
                UnitType.CubicCentimeters => "立方厘米",
                UnitType.CubicMeters => "立方米",
                UnitType.CubicInches => "立方英寸",
                UnitType.CubicFeet => "立方英尺",
                UnitType.Liters => "升",
                _ => string.Empty
            };
        }

        /// <summary>
        /// 将当前长度单位的值转换为米
        /// </summary>
        /// <param name="value">当前长度单位的值</param>
        /// <returns>以米为单位的值</returns>
        public double ConvertToMeters(double value)
        {
            return LengthUnitHelper.ConvertToMeters(value, _lengthUnit, _customUnitInMeters);
        }

        /// <summary>
        /// 将米值转换为当前长度单位
        /// </summary>
        /// <param name="valueInMeters">以米为单位的值</param>
        /// <returns>当前长度单位的值</returns>
        public double ConvertFromMeters(double valueInMeters)
        {
            return LengthUnitHelper.ConvertFromMeters(valueInMeters, _lengthUnit, _customUnitInMeters);
        }

        /// <summary>
        /// 格式化长度值（含精度和单位缩写）
        /// <para>输入值为米，自动转换为当前长度单位后格式化显示。</para>
        /// <para>示例："12.500 mm"、"1.000 m"、"0.500 in"</para>
        /// </summary>
        /// <param name="valueMeters">以米为单位的长度值</param>
        /// <returns>格式化后的长度字符串</returns>
        public string FormatLength(double valueMeters)
        {
            var localValue = ConvertFromMeters(valueMeters);
            var symbol = LengthUnitHelper.GetSymbol(_lengthUnit);
            var formatted = localValue.ToString($"F{_lengthPrecision}", CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(symbol) ? formatted : $"{formatted} {symbol}";
        }

        /// <summary>
        /// 格式化角度值
        /// <para>输入值为度，根据当前角度单位转换后格式化显示。</para>
        /// <para>示例："45.0°"、"0.785 rad"、"50.0 gon"</para>
        /// </summary>
        /// <param name="valueDegrees">以度为单位的角度值</param>
        /// <returns>格式化后的角度字符串</returns>
        public string FormatAngle(double valueDegrees)
        {
            var localValue = AngleUnitHelper.ConvertFromDegrees(valueDegrees, _angleUnit);
            var symbol = AngleUnitHelper.GetSymbol(_angleUnit);
            var formatted = localValue.ToString($"F{_anglePrecision}", CultureInfo.InvariantCulture);
            return string.IsNullOrEmpty(symbol) ? formatted : $"{formatted}{symbol}";
        }

        /// <summary>
        /// 获取当前长度单位符号
        /// </summary>
        public string LengthSymbol => LengthUnitHelper.GetSymbol(_lengthUnit);

        /// <summary>
        /// 获取当前角度单位符号
        /// </summary>
        public string AngleSymbol => AngleUnitHelper.GetSymbol(_angleUnit);

        protected virtual void OnUnitChanged(UnitType oldUnit, UnitType newUnit)
        {
            UnitChanged?.Invoke(this, new UnitChangedEventArgs(oldUnit, newUnit));
        }
    }
}
