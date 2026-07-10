using System.Runtime.InteropServices;

namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 平台信息实现类，基于 System.Environment 提供运行时环境信息
    /// </summary>
    public sealed class PlatformInfo : IPlatformInfo
    {
        public Platform Platform => DetectPlatform();

        public string OsVersion => Environment.OSVersion.VersionString;

        public string MachineName => Environment.MachineName;

        public bool Is64BitOperatingSystem => Environment.Is64BitOperatingSystem;

        public bool Is64BitProcess => Environment.Is64BitProcess;

        public int ProcessorCount => Environment.ProcessorCount;

        public long TotalPhysicalMemoryBytes => EstimatePhysicalMemory();

        public string ApplicationDataDirectory { get; }

        public string TemporaryDirectory { get; }

        public PlatformInfo()
            : this(null, null)
        {
        }

        public PlatformInfo(string? applicationDataDirectory, string? temporaryDirectory)
        {
            ApplicationDataDirectory = applicationDataDirectory
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Feii");
            TemporaryDirectory = temporaryDirectory
                ?? Path.GetTempPath();
        }

        private static Platform DetectPlatform()
        {
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
                return Platform.Windows;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
                return Platform.Linux;
            if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
                return Platform.macOS;
            return Platform.Unknown;
        }

        private static long EstimatePhysicalMemory()
        {
            var gcInfo = GC.GetGCMemoryInfo();
            return gcInfo.TotalAvailableMemoryBytes;
        }
    }
}
