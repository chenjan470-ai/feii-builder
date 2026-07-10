namespace Feii.Shared.Logging
{
    /// <summary>
    /// 空日志记录器，用于不需要日志输出的场景
    /// 参考：Godot Logger、Skia SkLogger的空实现模式
    /// </summary>
    public sealed class NullLogger : ILogger
    {
        /// <summary>
        /// 空日志记录器的单例实例
        /// </summary>
        public static readonly NullLogger Instance = new();

        private NullLogger()
        {
        }

        /// <summary>
        /// 记录日志（空实现）
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void Log(LogLevel level, string message, Exception? exception = null)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Trace级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogTrace(string message)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Debug级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogDebug(string message)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Info级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogInfo(string message)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Warn级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        public void LogWarn(string message)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Error级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void LogError(string message, Exception? exception = null)
        {
            // 空实现：不输出任何日志
        }

        /// <summary>
        /// 记录Fatal级别日志（空实现）
        /// </summary>
        /// <param name="message">日志消息</param>
        /// <param name="exception">异常对象</param>
        public void LogFatal(string message, Exception? exception = null)
        {
            // 空实现：不输出任何日志
        }
    }
}