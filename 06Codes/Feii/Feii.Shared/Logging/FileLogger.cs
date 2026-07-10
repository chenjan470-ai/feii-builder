namespace Feii.Shared.Logging
{

    /// <summary>
    /// 文件日志记录器，实现 ILogger 和 IDisposable 接口
    /// </summary>
    public sealed class FileLogger : ILogger, IDisposable
    {
        private readonly FileLogWriter _writer;
        private readonly string _categoryName;
        private bool _disposed;

        public FileLogger(string filePath, string categoryName, int maxFileCount = 10,
            IEnumerable<ILogRotationPolicy>? rotationPolicies = null)
        {
            _categoryName = categoryName;
            _writer = new FileLogWriter(filePath, maxFileCount, rotationPolicies);
        }

        public void Log(LogLevel level, string message, Exception? exception = null)
        {
            if (_disposed) return;
            var formattedMessage = $"[{_categoryName}] {message}";
            _writer.Write(level, formattedMessage, exception);
        }

        public void LogTrace(string message) => Log(LogLevel.Trace, message);
        public void LogDebug(string message) => Log(LogLevel.Debug, message);
        public void LogInfo(string message) => Log(LogLevel.Info, message);
        public void LogWarn(string message) => Log(LogLevel.Warn, message);
        public void LogError(string message, Exception? exception = null) => Log(LogLevel.Error, message, exception);
        public void LogFatal(string message, Exception? exception = null) => Log(LogLevel.Fatal, message, exception);

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _writer.Dispose();
        }
    }

}
