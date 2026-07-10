namespace Feii.Shared.Errors
{
    /// <summary>
    /// 错误处理器接口
    /// </summary>
    public interface IErrorHandler
    {
        /// <summary>
        /// 处理错误
        /// </summary>
        void Handle(IError error);

        /// <summary>
        /// 异步处理错误
        /// </summary>
        Task HandleAsync(IError error);
    }
}
