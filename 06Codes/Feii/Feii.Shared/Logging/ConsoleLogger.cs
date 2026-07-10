namespace Feii.Shared.Logging
{

    /// <summary>
    /// 控制台日志记录器，实现 ILogger 接口
    /// </summary>
    public sealed class ConsoleLogger : ILogger, IDisposable
    {
        private readonly ConsoleLogWriter _writer;

        public ConsoleLogger()
        {
            _writer = new ConsoleLogWriter();
        }

        public void Dispose()
        {
            _writer.Dispose();
        }

        public void Log(LogLevel level, string message, Exception? exception = null)
        {
            _writer.Write(level, message, exception);
        }

        public void LogTrace(string message) => Log(LogLevel.Trace, message);
        public void LogDebug(string message) => Log(LogLevel.Debug, message);
        public void LogInfo(string message) => Log(LogLevel.Info, message);
        public void LogWarn(string message) => Log(LogLevel.Warn, message);
        public void LogError(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);
        public void LogFatal(string message, Exception? exception = null) => Log(LogLevel.Fatal, message, exception);
    }

}
