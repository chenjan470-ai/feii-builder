namespace Feii.Shared.Errors
{
    /// <summary>
    /// 泛型操作结果类
    /// </summary>
    public class Result<T> : Result<T, IError>, IResult<T>
    {
        private Result(bool isSuccess, T? value, IError? error)
            : base(isSuccess, value, error)
        {
        }

        public IError? Error => TypedError;

        /// <summary>
        /// 创建成功结果
        /// </summary>
        public new static Result<T> Success(T value)
        {
            return new Result<T>(true, value, null);
        }

        /// <summary>
        /// 创建失败结果
        /// </summary>
        public new static Result<T> Failure(IError error)
        {
            return new Result<T>(false, default, error);
        }

        /// <summary>
        /// 通过错误码创建失败结果
        /// </summary>
        public static Result<T> Failure(string errorCode, string? source = null)
        {
            return new Result<T>(false, default, new Error(errorCode, string.Empty, source));
        }

        /// <summary>
        /// 通过错误码和消息创建失败结果
        /// </summary>
        public static Result<T> Failure(string errorCode, string message, string? source = null)
        {
            return new Result<T>(false, default, new Error(errorCode, message, source));
        }

        public static implicit operator Result<T>(T value)
        {
            return Success(value);
        }

        public static implicit operator Result<T>(Error error)
        {
            return Failure(error);
        }

        public new Result<TResult> Map<TResult>(Func<T, TResult> selector)
        {
            if (IsSuccess && Value != null)
            {
                return Result<TResult>.Success(selector(Value));
            }
            return Result<TResult>.Failure(TypedError!);
        }
    }
}
