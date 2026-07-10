namespace Feii.Shared.Errors
{
    /// <summary>
    /// 无返回值的操作结果结构体
    /// </summary>
    public readonly struct VoidResult : IResult
    {
        public bool IsSuccess { get; }
        public bool IsFailed => !IsSuccess;
        public bool IsFailure => IsFailed;
        public IError? Error { get; }
        public string? Message => Error?.Message;

        private VoidResult(bool isSuccess, IError? error)
        {
            IsSuccess = isSuccess;
            Error = error;
        }

        /// <summary>
        /// 创建成功结果
        /// </summary>
        public static VoidResult Success()
        {
            return new VoidResult(true, null);
        }

        /// <summary>
        /// 创建失败结果
        /// </summary>
        public static VoidResult Failure(IError error)
        {
            return new VoidResult(false, error);
        }

        /// <summary>
        /// 通过错误码创建失败结果
        /// </summary>
        public static VoidResult Failure(string errorCode, string? source = null)
        {
            return new VoidResult(false, new Error(errorCode, string.Empty, source));
        }

        /// <summary>
        /// 通过错误码和消息创建失败结果
        /// </summary>
        public static VoidResult Failure(string errorCode, string message, string? source = null)
        {
            return new VoidResult(false, new Error(errorCode, message, source));
        }
    }
}
