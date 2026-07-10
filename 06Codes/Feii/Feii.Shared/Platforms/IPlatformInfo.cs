namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 平台信息接口，提供运行时操作系统与硬件环境信息
    /// </summary>
    public interface IPlatformInfo
    {
        /// <summary>
        /// 当前操作系统平台
        /// </summary>
        Platform Platform { get; }

        /// <summary>
        /// 操作系统版本字符串
        /// </summary>
        string OsVersion { get; }

        /// <summary>
        /// 机器名称
        /// </summary>
        string MachineName { get; }

        /// <summary>
        /// 是否为64位操作系统
        /// </summary>
        bool Is64BitOperatingSystem { get; }

        /// <summary>
        /// 当前进程是否为64位
        /// </summary>
        bool Is64BitProcess { get; }

        /// <summary>
        /// 逻辑处理器数量
        /// </summary>
        int ProcessorCount { get; }

        /// <summary>
        /// 物理内存总量（字节）
        /// </summary>
        long TotalPhysicalMemoryBytes { get; }

        /// <summary>
        /// 应用程序数据目录
        /// </summary>
        string ApplicationDataDirectory { get; }

        /// <summary>
        /// 临时文件目录
        /// </summary>
        string TemporaryDirectory { get; }
    }
}
