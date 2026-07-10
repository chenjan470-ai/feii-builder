namespace Feii.Shared.Errors
{
    /// <summary>
    /// 操作结果基础接口
    /// </summary>
    public interface IResult
    {
        /// <summary>是否成功</summary>
        bool IsSuccess { get; }

        /// <summary>是否失败</summary>
        bool IsFailed { get; }

        /// <summary>错误信息</summary>
        IError? Error { get; }
    }

    /// <summary>
    /// 带返回值的操作结果接口
    /// </summary>
    public interface IResult<T> : IResult
    {
        /// <summary>成功时的值</summary>
        T? Value { get; }
    }

    /// <summary>
    /// 带返回值和强类型错误的操作结果接口
    /// </summary>
    public interface IResult<T, TError> : IResult<T> where TError : class, IError
    {
        /// <summary>强类型错误</summary>
        TError? TypedError { get; }
    }
}
