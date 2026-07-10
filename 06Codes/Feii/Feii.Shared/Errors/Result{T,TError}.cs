namespace Feii.Shared.Errors
{
    /// <summary>
    /// 双泛型操作结果基类
    /// </summary>
    public class Result<T, TError> : IResult<T, TError> where TError : class, IError
    {
        public bool IsSuccess { get; }
        public bool IsFailed => !IsSuccess;
        public bool IsFailure => IsFailed;
        public T? Value { get; }
        public TError? TypedError { get; }
        IError? IResult.Error => TypedError;
        public string? Message => TypedError?.Message;

        protected Result(bool isSuccess, T? value, TError? error)
        {
            IsSuccess = isSuccess;
            Value = value;
            TypedError = error;
        }

        /// <summary>
        /// 创建成功结果
        /// </summary>
        public static Result<T, TError> Success(T value)
        {
            return new Result<T, TError>(true, value, null);
        }

        /// <summary>
        /// 创建失败结果
        /// </summary>
        public static Result<T, TError> Failure(TError error)
        {
            return new Result<T, TError>(false, default, error);
        }

        public Result<TResult, TError> Map<TResult>(Func<T, TResult> selector)
        {
            if (IsSuccess && Value != null)
            {
                return Result<TResult, TError>.Success(selector(Value));
            }
            return Result<TResult, TError>.Failure(TypedError!);
        }

        public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<TError, TResult> onFailure)
        {
            return IsSuccess ? onSuccess(Value!) : onFailure(TypedError!);
        }

        public Result<T, TError> OnSuccess(Action<T> action)
        {
            if (IsSuccess && Value != null) action(Value);
            return this;
        }

        public Result<T, TError> OnFailure(Action<TError> action)
        {
            if (IsFailed && TypedError != null) action(TypedError);
            return this;
        }
    }
}
