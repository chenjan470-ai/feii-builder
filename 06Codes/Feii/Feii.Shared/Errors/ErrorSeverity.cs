namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误严重级别
    /// </summary>
    public enum ErrorSeverity
    {
        /// <summary>跟踪级别</summary>
        Trace = 0,

        /// <summary>调试级别</summary>
        Debug = 1,

        /// <summary>信息级别</summary>
        Info = 2,

        /// <summary>警告级别</summary>
        Warn = 3,

        /// <summary>错误级别</summary>
        Error = 4,

        /// <summary>致命级别</summary>
        Fatal = 5
    }
}
