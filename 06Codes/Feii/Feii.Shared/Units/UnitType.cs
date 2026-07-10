namespace Feii.Shared.Units
{
    /// <summary>
    /// 单位类别，用于区分类别不同的单位
    /// 参考 RhinoCommon UnitSystem 的分类设计
    /// </summary>
    public enum UnitCategory
    {
        /// <summary>无类别</summary>
        None = 0,
        /// <summary>长度</summary>
        Length = 1,
        /// <summary>角度</summary>
        Angle = 2,
        /// <summary>面积</summary>
        Area = 3,
        /// <summary>体积</summary>
        Volume = 4
    }

    /// <summary>
    /// 单位类型枚举，扩展支持角度、面积、体积单位
    /// 参考 RhinoCommon UnitSystem : byte 设计，底层使用 byte 节省内存
    /// 枚举值不连续，为未来扩展预留空间
    /// </summary>
    public enum UnitType : byte
    {
        // ---- 无单位 ----
        /// <summary>无单位（缩放因子为1.0，用于无缩放导入）</summary>
        None = 0,

        // ---- 长度单位 (1-49) ----
        /// <summary>微米 (1e-6 m)</summary>
        Microns = 1,
        /// <summary>毫米 (0.001 m)</summary>
        Millimeters = 2,
        /// <summary>厘米 (0.01 m)</summary>
        Centimeters = 3,
        /// <summary>分米 (0.1 m)</summary>
        Decimeters = 4,
        /// <summary>米 (1.0 m)</summary>
        Meters = 5,
        /// <summary>十米 (10 m)</summary>
        Dekameters = 6,
        /// <summary>百米 (100 m)</summary>
        Hectometers = 7,
        /// <summary>千米 (1000 m)</summary>
        Kilometers = 8,
        /// <summary>兆米 (1e6 m)</summary>
        Megameters = 9,

        /// <summary>微英寸 (2.54e-8 m)</summary>
        Microinches = 15,
        /// <summary>密耳 (2.54e-5 m)</summary>
        Mils = 16,
        /// <summary>英寸 (0.0254 m)</summary>
        Inches = 17,
        /// <summary>英尺 (0.3048 m)</summary>
        Feet = 18,
        /// <summary>码 (0.9144 m)</summary>
        Yards = 19,
        /// <summary>英里 (1609.344 m)</summary>
        Miles = 20,

        /// <summary>印刷点 (1/72 英寸)</summary>
        PrinterPoints = 25,
        /// <summary>印刷派卡 (1/6 英寸)</summary>
        PrinterPicas = 26,

        /// <summary>海里 (1852 m)</summary>
        NauticalMiles = 30,

        // ---- 角度单位 (50-59) ----
        /// <summary>度</summary>
        Degrees = 50,
        /// <summary>弧度</summary>
        Radians = 51,
        /// <summary>梯度 (grad，直角=100梯度)</summary>
        Gradians = 52,

        // ---- 面积单位 (60-69) ----
        /// <summary>平方毫米</summary>
        SquareMillimeters = 60,
        /// <summary>平方厘米</summary>
        SquareCentimeters = 61,
        /// <summary>平方米</summary>
        SquareMeters = 62,
        /// <summary>平方千米</summary>
        SquareKilometers = 63,
        /// <summary>平方英寸</summary>
        SquareInches = 64,
        /// <summary>平方英尺</summary>
        SquareFeet = 65,

        // ---- 体积单位 (70-79) ----
        /// <summary>立方毫米</summary>
        CubicMillimeters = 70,
        /// <summary>立方厘米</summary>
        CubicCentimeters = 71,
        /// <summary>立方米</summary>
        CubicMeters = 72,
        /// <summary>立方英寸</summary>
        CubicInches = 73,
        /// <summary>立方英尺</summary>
        CubicFeet = 74,
        /// <summary>升 (0.001 m³)</summary>
        Liters = 75,

        // ---- 特殊 ----
        /// <summary>未设置（与 None 语义不同：None=无缩放，Unset=未设置）</summary>
        Unset = 255
    }
}
