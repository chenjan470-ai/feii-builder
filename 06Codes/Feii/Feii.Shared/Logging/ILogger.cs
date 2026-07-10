namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志记录器接口，提供分级日志记录能力
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// 记录指定级别的日志
        /// </summary>
        void Log(LogLevel level, string message, Exception? exception = null);

        /// <summary>
        /// 记录 Trace 级别日志
        /// </summary>
        void LogTrace(string message);

        /// <summary>
        /// 记录 Debug 级别日志
        /// </summary>
        void LogDebug(string message);

        /// <summary>
        /// 记录 Info 级别日志
        /// </summary>
        void LogInfo(string message);

        /// <summary>
        /// 记录 Warn 级别日志
        /// </summary>
        void LogWarn(string message);

        /// <summary>
        /// 记录 Error 级别日志
        /// </summary>
        void LogError(string message, Exception? exception = null);

        /// <summary>
        /// 记录 Fatal 级别日志
        /// </summary>
        void LogFatal(string message, Exception? exception = null);
    }

}
