namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误信息实现类
    /// </summary>
    public class Error : IError
    {
        /// <summary>错误码</summary>
        public string ErrorCode { get; }

        /// <summary>错误消息</summary>
        public string Message { get; }

        /// <summary>错误来源</summary>
        public string Source { get; }

        /// <summary>严重级别</summary>
        public ErrorSeverity Severity { get; }

        /// <summary>时间戳</summary>
        public DateTime Timestamp { get; }

        /// <summary>内部错误</summary>
        public IError? InnerError { get; }

        /// <summary>关联的 Part 标识</summary>
        public Guid? PartId { get; }

        /// <summary>
        /// 初始化错误实例
        /// </summary>
        /// <param name="errorCode">错误码</param>
        /// <param name="message">错误消息</param>
        /// <param name="source">错误来源</param>
        /// <param name="severity">严重级别</param>
        /// <param name="innerError">内部错误</param>
        /// <param name="partId">关联的 Part 标识</param>
        public Error(string errorCode, string message, string? source = null,
            ErrorSeverity severity = ErrorSeverity.Error, IError? innerError = null, Guid? partId = null)
        {
            ErrorCode = errorCode;
            Message = message;
            Source = source ?? string.Empty;
            Severity = severity;
            Timestamp = DateTime.UtcNow;
            InnerError = innerError;
            PartId = partId;
        }

        /// <summary>
        /// 创建错误实例的工厂方法
        /// </summary>
        public static Error Create(string errorCode, string message, string? source = null,
            ErrorSeverity severity = ErrorSeverity.Error, IError? innerError = null, Guid? partId = null)
        {
            return new Error(errorCode, message, source, severity, innerError, partId);
        }

        public override string ToString()
        {
            var result = $"[{Severity}] {ErrorCode}: {Message}";
            if (!string.IsNullOrEmpty(Source))
            {
                result += $" (Source: {Source})";
            }
            if (PartId.HasValue)
            {
                result += $" (PartId: {PartId.Value})";
            }
            return result;
        }
    }
}
