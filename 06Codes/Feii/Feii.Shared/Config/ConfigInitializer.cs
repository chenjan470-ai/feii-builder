using Feii.Shared.Logging;

namespace Feii.Shared.Config
{

    /// <summary>
    /// ★ [2026-07-10新增] 配置初始化辅助类
    /// 用于在应用程序启动时初始化配置系统并设置默认值
    /// </summary>
    public static class ConfigInitializer
    {
        /// <summary>
        /// 初始化配置系统和调试日志
        /// </summary>
        /// <param name="defaultDebugLogDirectory">默认调试日志输出目录</param>
        /// <param name="configDirectory">配置文件存储目录（可选）</param>
        /// <returns>初始化完成的 ConfigManager 实例</returns>
        public static IConfigManager Initialize(
            string? defaultDebugLogDirectory = null,
            string? configDirectory = null)
        {
            // 创建 ConfigManager
            var configManager = new ConfigManager(configDirectory);

            // 加载现有配置（如果有）
            configManager.Load();

            // 设置调试日志默认配置
            InitializeDebugLogConfig(configManager, defaultDebugLogDirectory);

            // ★ [2026-07-10新增] 设置控制台文档默认配置
            InitializeConsoleDocConfig(configManager, defaultDebugLogDirectory);

            // 初始化调试日志输出
            LoggerFactory.InitializeDebugLogging(
                configManager,
                defaultDebugLogDirectory);

            // ★ [2026-07-10新增] 初始化控制台文档输出
            LoggerFactory.InitializeConsoleDocLogging(
                configManager,
                defaultDebugLogDirectory);

            // 保存配置
            configManager.Save();

            return configManager;
        }

        /// <summary>
        /// 初始化调试日志配置（设置默认值）
        /// </summary>
        private static void InitializeDebugLogConfig(IConfigManager configManager, string? defaultDebugLogDirectory)
        {
            // 如果配置中没有调试日志目录，设置默认值
            var existingDebugLogDirectory = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogDirectory);

            if (string.IsNullOrWhiteSpace(existingDebugLogDirectory))
            {
                // 使用用户指定的默认目录或系统默认目录
                var debugLogDirectory = defaultDebugLogDirectory ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Feii",
                    "07工作记录",
                    "01调试日志");

                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.DebugLogDirectory,
                    debugLogDirectory);
            }

            // 设置调试日志文件名（如果未设置）
            var existingFileName = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogFileName);

            if (string.IsNullOrWhiteSpace(existingFileName))
            {
                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.DebugLogFileName,
                    "02调试日志");
            }

            // 设置启用状态（默认启用）
            var existingEnabled = configManager.GetValue<bool?>(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogEnabled);

            if (existingEnabled == null)
            {
                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.DebugLogEnabled,
                    true);
            }
        }

        /// <summary>
        /// ★ [2026-07-10新增] 初始化控制台文档配置（设置默认值）
        /// </summary>
        private static void InitializeConsoleDocConfig(IConfigManager configManager, string? defaultDebugLogDirectory)
        {
            // 如果配置中没有控制台文档目录，设置默认值（与调试日志目录相同）
            var existingConsoleDocDirectory = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocDirectory);

            if (string.IsNullOrWhiteSpace(existingConsoleDocDirectory))
            {
                // 使用用户指定的默认目录或系统默认目录
                var consoleDocDirectory = defaultDebugLogDirectory ?? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "Feii",
                    "07工作记录",
                    "01调试日志");

                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.ConsoleDocDirectory,
                    consoleDocDirectory);
            }

            // 设置控制台文档文件名（如果未设置）
            var existingFileName = configManager.GetValue<string>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocFileName);

            if (string.IsNullOrWhiteSpace(existingFileName))
            {
                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.ConsoleDocFileName,
                    "01调试控制台信息");
            }

            // 设置启用状态（默认启用）
            var existingEnabled = configManager.GetValue<bool?>(
                LoggingConfig.SectionName,
                LoggingConfig.ConsoleDocEnabled);

            if (existingEnabled == null)
            {
                configManager.SetValue(
                    LoggingConfig.SectionName,
                    LoggingConfig.ConsoleDocEnabled,
                    true);
            }
        }

        /// <summary>
        /// 修改调试日志输出目录
        /// </summary>
        /// <param name="configManager">配置管理器实例</param>
        /// <param name="newDirectory">新的调试日志输出目录</param>
        /// <param name="restartLogger">是否重新启动调试日志记录器</param>
        public static void SetDebugLogDirectory(
            IConfigManager configManager,
            string newDirectory,
            bool restartLogger = true)
        {
            // 更新配置
            configManager.SetValue(
                LoggingConfig.SectionName,
                LoggingConfig.DebugLogDirectory,
                newDirectory);

            // 保存配置
            configManager.Save();

            // 如果需要重新启动调试日志记录器
            if (restartLogger)
            {
                // 销毁旧的 DebugDocLogger
                var oldLogger = LoggerFactory.GetSharedDebugDocLogger();
                if (oldLogger is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                // 创建新的 DebugDocLogger
                LoggerFactory.InitializeDebugLogging(configManager);
            }
        }
    }
}