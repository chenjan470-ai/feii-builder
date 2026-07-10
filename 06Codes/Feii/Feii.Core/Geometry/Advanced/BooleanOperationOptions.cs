namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 布尔运算配置选项
    /// 定义在Advanced命名空间，用于高级几何运算
    /// </summary>
    public class BooleanOperationOptions
    {
        public double Tolerance { get; set; } = 1e-6;
        public bool AllowMeshFallback { get; set; } = true;
        public bool RequireUserConfirmation { get; set; } = true;
        public Func<string, bool>? UserConfirmationCallback { get; set; }
        public Action<string, string>? LogCallback { get; set; }
        public bool VerboseLogging { get; set; }

        /// <summary>
        /// 是否启用自动模糊容差（AutoFuzzy）
        /// 根据参与运算形状的包围盒尺寸自动计算模糊值
        /// 公式：fuzzy = sqrt(bounds.SquareExtent) * 1e-10
        /// 解决浮点精度导致的布尔失败问题
        /// </summary>
        public bool AutoFuzzy { get; set; } = true;

        public static BooleanOperationOptions Default => new BooleanOperationOptions();

        public static BooleanOperationOptions Silent => new BooleanOperationOptions
        {
            RequireUserConfirmation = false,
            AllowMeshFallback = true
        };

        public static BooleanOperationOptions PreciseOnly => new BooleanOperationOptions
        {
            AllowMeshFallback = false,
            RequireUserConfirmation = false
        };
    }
}