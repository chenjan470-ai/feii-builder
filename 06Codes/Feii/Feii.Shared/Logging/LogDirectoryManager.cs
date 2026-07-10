namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志目录管理器，管理日志文件的目录结构
    /// </summary>
    public sealed class LogDirectoryManager
    {
        private readonly string _baseLogDirectory;
        private readonly object _lock = new();

        /// <summary>
        /// 初始化日志目录管理器
        /// </summary>
        /// <param name="baseLogDirectory">基础日志目录，默认为 %AppData%/Feii/Logs</param>
        public LogDirectoryManager(string? baseLogDirectory = null)
        {
            _baseLogDirectory = baseLogDirectory
                ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Feii", "Logs");
        }

        /// <summary>
        /// 获取模块日志目录路径
        /// </summary>
        public string GetModuleLogDirectory(string moduleName)
        {
            var moduleDir = Path.Combine(_baseLogDirectory, moduleName);
            if (!Directory.Exists(moduleDir))
                Directory.CreateDirectory(moduleDir);
            return moduleDir;
        }

        /// <summary>
        /// 创建日志文件并返回文件路径
        /// </summary>
        public string CreateLogFile(string moduleName, string? prefix = null)
        {
            lock (_lock)
            {
                var moduleDir = GetModuleLogDirectory(moduleName);
                var dateStr = DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                var prefixPart = string.IsNullOrEmpty(prefix) ? "" : $"{prefix}_";
                var fileName = $"{prefixPart}{moduleName}_{dateStr}.log";
                var filePath = Path.Combine(moduleDir, fileName);

                if (!File.Exists(filePath))
                {
                    File.WriteAllText(filePath, "");
                }

                return filePath;
            }
        }

        /// <summary>
        /// 获取所有模块目录列表
        /// </summary>
        public IReadOnlyList<string> GetModuleDirectories()
        {
            if (!Directory.Exists(_baseLogDirectory))
                return [];

            return Directory.GetDirectories(_baseLogDirectory);
        }

        /// <summary>
        /// 清理超过指定天数的旧日志文件
        /// </summary>
        public void CleanupOldLogs(int maxAgeDays = 30)
        {
            if (!Directory.Exists(_baseLogDirectory)) return;

            var cutoff = DateTime.Now.AddDays(-maxAgeDays);

            try
            {
                foreach (var file in Directory.GetFiles(_baseLogDirectory, "*.log", SearchOption.AllDirectories))
                {
                    try
                    {
                        var info = new FileInfo(file);
                        if (info.LastWriteTime < cutoff)
                            File.Delete(file);
                    }
                    catch
                    {
                    }
                }

                foreach (var dir in Directory.GetDirectories(_baseLogDirectory))
                {
                    try
                    {
                        if (!Directory.EnumerateFileSystemEntries(dir).Any())
                            Directory.Delete(dir);
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }
    }

}
