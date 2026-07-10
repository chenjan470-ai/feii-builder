namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志记录器实现类，将日志分发到多个子记录器，支持最低日志级别过滤
    /// </summary>
    public sealed class Logger : ILogger
    {
        private readonly List<ILogger> _loggers = [];
        private readonly object _lock = new();

        /// <summary>最低日志级别</summary>
        public LogLevel MinimumLevel { get; set; } = LogLevel.Debug;

        /// <summary>
        /// 初始化日志记录器
        /// </summary>
        /// <param name="loggers">初始子记录器列表</param>
        public Logger(IEnumerable<ILogger>? loggers = null)
        {
            if (loggers != null)
                _loggers.AddRange(loggers);
        }

        /// <summary>
        /// 添加子记录器
        /// </summary>
        /// <param name="logger">子记录器</param>
        public void AddLogger(ILogger logger)
        {
            lock (_lock)
            {
                _loggers.Add(logger);
            }
        }

        /// <summary>
        /// 移除子记录器
        /// </summary>
        /// <param name="logger">要移除的子记录器</param>
        /// <returns>是否移除成功</returns>
        public bool RemoveLogger(ILogger logger)
        {
            lock (_lock)
            {
                return _loggers.Remove(logger);
            }
        }

        /// <summary>
        /// 记录指定级别的日志
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void Log(LogLevel level, string message, Exception? exception = null)
        {
            if (level < MinimumLevel) return;

            List<ILogger> snapshot;
            lock (_lock)
            {
                snapshot = [.. _loggers];
            }

            foreach (var logger in snapshot)
            {
                try
                {
                    logger.Log(level, message, exception);
                }
                catch
                {
                }
            }
        }

        /// <summary>记录 Trace 级别日志</summary>
        public void LogTrace(string message) => Log(LogLevel.Trace, message);

        /// <summary>记录 Debug 级别日志</summary>
        public void LogDebug(string message) => Log(LogLevel.Debug, message);

        /// <summary>记录 Info 级别日志</summary>
        public void LogInfo(string message) => Log(LogLevel.Info, message);

        /// <summary>记录 Warn 级别日志</summary>
        public void LogWarn(string message) => Log(LogLevel.Warn, message);

        /// <summary>记录 Error 级别日志</summary>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void LogError(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);

        /// <summary>记录 Fatal 级别日志</summary>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void LogFatal(string message, Exception? exception = null) => Log(LogLevel.Fatal, message, exception);
    }

}
