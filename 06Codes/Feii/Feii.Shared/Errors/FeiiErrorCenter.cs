using Feii.Shared.Logging;

namespace Feii.Shared.Errors
{
    public static class FeiiErrorCenter
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(FeiiErrorCenter));

        /// <summary>是否启用调试日志（只读，线程安全）</summary>
        public static readonly bool EnableDebugLog = true;

        /// <summary>是否启用错误提示（只读，线程安全）</summary>
        public static readonly bool EnableTooltip = true;

        private static readonly ErrorHandler _handler = new();

        public static void LogError(string message, ErrorSeverity severity = ErrorSeverity.Error)
        {
            if (EnableDebugLog)
            {
                switch (severity)
                {
                    case ErrorSeverity.Trace:
                    case ErrorSeverity.Debug:
                        _logger.LogDebug($"[FEII_{severity.ToString().ToUpperInvariant()}] {message}");
                        break;
                    case ErrorSeverity.Info:
                        _logger.LogInfo($"[FEII_INFO] {message}");
                        break;
                    case ErrorSeverity.Warn:
                        _logger.LogWarn($"[FEII_WARN] {message}");
                        break;
                    case ErrorSeverity.Error:
                    case ErrorSeverity.Fatal:
                        _logger.LogError($"[FEII_{severity.ToString().ToUpperInvariant()}] {message}");
                        break;
                    default:
                        _logger.LogDebug($"[FEII_UNKNOWN] {message}");
                        break;
                }
            }

            if (EnableTooltip && severity == ErrorSeverity.Fatal)
                ShowErrorTooltip(message);
        }

        public static Result<T> HandleError<T>(string errorCode, string message, string source)
        {
            LogError($"{source}: {message}", ErrorSeverity.Error);
            return Result<T>.Failure(errorCode, message, source);
        }

        private static void ShowErrorTooltip(string message)
        {
            _logger.LogError($"[FEII_TOOLTIP] {message}");
        }
    }
}
