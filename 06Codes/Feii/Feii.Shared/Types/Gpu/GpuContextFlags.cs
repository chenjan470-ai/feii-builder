namespace Feii.Shared.Types
{

    /// <summary>GPU 上下文标志</summary>
    [Flags]
    public enum GpuContextFlags
    {
        /// <summary>无标志</summary>
        None = 0,

        /// <summary>调试模式</summary>
        Debug = 1,

        /// <summary>鲁棒访问</summary>
        RobustAccess = 2,

        /// <summary>无错误报告</summary>
        NoError = 4,

        /// <summary>前向兼容</summary>
        ForwardCompatible = 8,

        /// <summary>核心配置</summary>
        CoreProfile = 16,

        /// <summary>兼容配置</summary>
        CompatibilityProfile = 32
    }

}
