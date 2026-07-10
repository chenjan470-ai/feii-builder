using Feii.Shared.Config;

namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志记录器工厂实现类，管理日志记录器的创建和生命周期
    /// </summary>
    public sealed class LoggerFactory : ILoggerFactory, IDisposable
    {
        private readonly ConcurrentDictionary<string, ILogger> _loggers = new();
        private readonly List<ILogWriter> _writers = [];
        private readonly LogDirectoryManager _directoryManager;
        private readonly object _lock = new();
        private bool _disposed;

        /// <summary>
        /// 全局共享的DebugDocLogger实例，由DI容器设置。
        /// 确保通过 LoggerFactory.CreateLogger() 独立创建的Logger也能写入调试文档。
        /// </summary>
        private static DebugDocLogger? _sharedDebugDocLogger;

        /// <summary>
        /// ★ [2026-07-10新增] 全局共享的ConsoleDocLogger实例
        /// 确保所有控制台信息输出到文档
        /// </summary>
        private static ConsoleDocLogger? _sharedConsoleDocLogger;

        /// <summary>
        /// 静态日志记录器缓存，用于无法通过DI获取ILogger的场景（如GPU层、静态方法等）
        /// </summary>
        private static readonly ConcurrentDictionary<string, ILogger> _staticLoggers = new();

        /// <summary>
        /// 设置全局共享的DebugDocLogger，由DI容器在注册服务时调用
        /// </summary>
        public static void SetSharedDebugDocLogger(DebugDocLogger? logger) => _sharedDebugDocLogger = logger;

        /// <summary>
        /// ★ [2026-07-10新增] 获取全局共享的DebugDocLogger实例
        /// </summary>
        /// <returns>全局共享的DebugDocLogger实例，可能为null</returns>
        public static DebugDocLogger? GetSharedDebugDocLogger() => _sharedDebugDocLogger;

        /// <summary>
        /// ★ [2026-07-10新增] 设置全局共享的ConsoleDocLogger
        /// </summary>
        public static void SetSharedConsoleDocLogger(ConsoleDocLogger? logger) => _sharedConsoleDocLogger = logger;

        /// <summary>
        /// ★ [2026-07-10新增] 获取全局共享的ConsoleDocLogger实例
        /// </summary>
        /// <returns>全局共享的ConsoleDocLogger实例，可能为null</returns>
        public static ConsoleDocLogger? GetSharedConsoleDocLogger() => _sharedConsoleDocLogger;

        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;
        public int MaxFileCount { get; set; } = 10;
        public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;

        public LoggerFactory()
        {
            _directoryManager = new LogDirectoryManager();
        }

        public LoggerFactory(string baseLogDirectory)
        {
            _directoryManager = new LogDirectoryManager(baseLogDirectory);
        }

        /// <summary>
        /// ★ [2026-07-10新增] 初始化调试日志输出
        /// 通过配置管理器读取调试日志配置，创建DebugDocLogger并设置为全局共享实例
        /// </summary>
        /// <param name="configManager">配置管理器实例</param>
        /// <param name="defaultDebugLogDirectory">默认调试日志输出目录（当配置未指定时使用）</param>
        /// <param name="defaultDebugLogFileName">默认调试日志文件名（不含扩展名）</param>
        /// <param name="minimumLevel">调试日志最低级别</param>
        public static void InitializeDebugLogging(
            IConfigManager configManager,
            string? defaultDebugLogDirectory = null,
            string defaultDebugLogFileName = "02调试日志",
            LogLevel minimumLevel = LogLevel.Info)
        {
            // 从配置读取调试日志目录
            var debugLogDirectory = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogDirectory);

            // 如果配置未指定，使用默认值或系统默认目录
            if (string.IsNullOrWhiteSpace(debugLogDirectory))
            {
                debugLogDirectory = defaultDebugLogDirectory ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Feii",
                    "07工作记录",
                    "01调试日志");
            }

            // 从配置读取文件名
            var debugLogFileName = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogFileName) ?? defaultDebugLogFileName;

            // 从配置读取是否启用调试日志
            var debugLogEnabled = configManager.GetValue<bool>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogEnabled);

            // 如果未明确禁用（默认启用），则创建DebugDocLogger
            if (debugLogEnabled || !configManager.HasSection(LoggingConfig.SectionName))
            {
                var filePath = Path.Combine(debugLogDirectory, $"{debugLogFileName}.md");
                var debugDocLogger = new DebugDocLogger(filePath, minimumLevel);
                SetSharedDebugDocLogger(debugDocLogger);
            }
        }

        /// <summary>
        /// ★ [2026-07-10新增] 初始化控制台文档输出
        /// 通过配置管理器读取控制台文档配置，创建ConsoleDocLogger并设置为全局共享实例
        /// </summary>
        /// <param name="configManager">配置管理器实例</param>
        /// <param name="defaultConsoleDocDirectory">默认控制台文档输出目录（当配置未指定时使用）</param>
        /// <param name="defaultConsoleDocFileName">默认控制台文档文件名（不含扩展名）</param>
        /// <param name="minimumLevel">控制台文档最低级别</param>
        public static void InitializeConsoleDocLogging(
            IConfigManager configManager,
            string? defaultConsoleDocDirectory = null,
            string defaultConsoleDocFileName = "01调试控制台信息",
            LogLevel minimumLevel = LogLevel.Debug)
        {
            // 从配置读取控制台文档目录
            var consoleDocDirectory = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocDirectory);

            // 如果配置未指定，使用默认值或系统默认目录
            if (string.IsNullOrWhiteSpace(consoleDocDirectory))
            {
                consoleDocDirectory = defaultConsoleDocDirectory ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Feii",
                    "07工作记录",
                    "01调试日志");
            }

            // 从配置读取文件名
            var consoleDocFileName = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocFileName) ?? defaultConsoleDocFileName;

            // 从配置读取是否启用控制台文档输出
            var consoleDocEnabled = configManager.GetValue<bool>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocEnabled);

            // 如果未明确禁用（默认启用），则创建ConsoleDocLogger
            if (consoleDocEnabled || !configManager.HasSection(LoggingConfig.SectionName))
            {
                var filePath = Path.Combine(consoleDocDirectory, $"{consoleDocFileName}.md");
                var consoleDocLogger = new ConsoleDocLogger(filePath, minimumLevel);
                SetSharedConsoleDocLogger(consoleDocLogger);
            }
        }

        /// <summary>
        /// 创建指定分类名称的日志记录器
        /// </summary>
        public ILogger CreateLogger(string categoryName)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            return _loggers.GetOrAdd(categoryName, name =>
            {
                var logger = new Logger { MinimumLevel = MinimumLevel };

                var logFilePath = _directoryManager.CreateLogFile(name);
                var rotationPolicies = new ILogRotationPolicy[]
                {
                    new SizeBasedRotation(MaxFileSizeBytes),
                    new TimeBasedRotation()
                };
                var fileLogger = new FileLogger(logFilePath, name, MaxFileCount, rotationPolicies);
                logger.AddLogger(fileLogger);

                // 添加全局共享的DebugDocLogger
                //    确保独立创建的Logger也能将DEBUG级别日志写入调试文档
                if (_sharedDebugDocLogger is not null)
                {
                    logger.AddLogger(_sharedDebugDocLogger);
                }

                // ★ [2026-07-10新增] 添加全局共享的ConsoleDocLogger
                //    确保所有控制台信息写入文档
                if (_sharedConsoleDocLogger is not null)
                {
                    logger.AddLogger(_sharedConsoleDocLogger);
                }

                return logger;
            });
        }

        /// <summary>
        /// 获取或创建静态日志记录器，用于无法通过DI获取ILogger的场景。
        /// 创建的Logger包含ConsoleLogger和共享DebugDocLogger，确保日志同时输出到控制台和调试文档。
        /// </summary>
        /// <param name="categoryName">分类名称（通常为类名，如"VkContext"）</param>
        /// <returns>ILogger实例</returns>
        public static ILogger GetStaticLogger(string categoryName)
        {
            return _staticLoggers.GetOrAdd(categoryName, name =>
            {
                var logger = new Logger { MinimumLevel = LogLevel.Debug };
                if (_sharedDebugDocLogger is not null)
                {
                    logger.AddLogger(_sharedDebugDocLogger);
                }
                // ★ [2026-07-10新增] 添加全局共享的ConsoleDocLogger
                if (_sharedConsoleDocLogger is not null)
                {
                    logger.AddLogger(_sharedConsoleDocLogger);
                }
                return logger;
            });
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            foreach (var logger in _loggers.Values)
            {
                if (logger is IDisposable disposable)
                    disposable.Dispose();
            }
            _loggers.Clear();

            lock (_lock)
            {
                foreach (var writer in _writers)
                    writer.Dispose();
                _writers.Clear();
            }
        }
    }

}
