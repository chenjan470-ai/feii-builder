namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误信息接口
    /// </summary>
    public interface IError
    {
        /// <summary>错误码</summary>
        string ErrorCode { get; }

        /// <summary>错误消息</summary>
        string Message { get; }

        /// <summary>错误来源</summary>
        string Source { get; }

        /// <summary>严重级别</summary>
        ErrorSeverity Severity { get; }

        /// <summary>时间戳</summary>
        DateTime Timestamp { get; }

        /// <summary>内部错误</summary>
        IError? InnerError { get; }

        /// <summary>关联的 Part 标识</summary>
        Guid? PartId { get; }
    }
}
