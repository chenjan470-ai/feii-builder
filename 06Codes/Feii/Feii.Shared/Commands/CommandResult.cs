using Feii.Shared.Errors;

namespace Feii.Shared.Commands
{
    /// <summary>
    /// 命令执行结果结构体（参考Rhino Result枚举）
    /// </summary>
    public readonly struct CommandResult
    {
        /// <summary>是否执行成功</summary>
        public bool IsSuccess { get; }

        /// <summary>是否执行失败</summary>
        public bool IsFailed => !IsSuccess && !IsCancelled;

        /// <summary>是否执行失败（<see cref="IsFailed"/> 的别名，与 <see cref="Errors.Result{T}"/> 保持一致）</summary>
        public bool IsFailure => IsFailed;

        /// <summary>
        /// ★ [P0-4修复] 是否被取消（参考Rhino Result.Cancel）
        /// </summary>
        public bool IsCancelled { get; }

        /// <summary>错误信息，成功时为 null</summary>
        public IError? Error { get; }

        /// <summary>结果消息</summary>
        public string? Message { get; }

        private CommandResult(bool isSuccess, bool isCancelled, IError? error, string? message)
        {
            IsSuccess = isSuccess;
            IsCancelled = isCancelled;
            Error = error;
            Message = message;
        }

        /// <summary>
        /// 创建成功结果
        /// </summary>
        /// <param name="message">可选的成功消息</param>
        /// <returns>成功的命令结果</returns>
        public static CommandResult Success(string? message = null)
        {
            return new CommandResult(true, false, null, message);
        }

        /// <summary>
        /// 创建失败结果
        /// </summary>
        /// <param name="error">错误信息</param>
        /// <returns>失败的命令结果</returns>
        public static CommandResult Failure(IError error)
        {
            return new CommandResult(false, false, error, error.Message);
        }

        /// <summary>
        /// 通过错误码和消息创建失败结果
        /// </summary>
        /// <param name="errorCode">错误码</param>
        /// <param name="message">错误消息</param>
        /// <returns>失败的命令结果</returns>
        public static CommandResult Failure(string errorCode, string message)
        {
            return new CommandResult(false, false, new Error(errorCode, message, "Commands"), message);
        }

        /// <summary>
        /// ★ [P0-4修复] 创建取消结果（参考Rhino Result.Cancel）
        /// </summary>
        /// <param name="message">可选的取消消息</param>
        /// <returns>取消的命令结果</returns>
        public static CommandResult Cancel(string? message = null)
        {
            return new CommandResult(false, true, null, message ?? "命令已取消");
        }
    }
}
