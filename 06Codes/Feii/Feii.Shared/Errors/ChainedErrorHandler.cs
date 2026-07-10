namespace Feii.Shared.Errors
{
    /// <summary>
    /// 链式错误处理器，参考 ASP.NET Core 中间件模式
    /// 支持多个处理器按优先级链式处理，每个处理器可决定继续传递或终止
    /// </summary>
    public sealed class ChainedErrorHandler : IErrorHandler
    {
        private readonly List<IErrorMiddleware> _middlewares = [];
        private readonly object _lock = new();

        /// <summary>
        /// 注册中间件处理器，后注册的先执行（洋葱模型）
        /// </summary>
        public void Use(IErrorMiddleware middleware)
        {
            ArgumentNullException.ThrowIfNull(middleware);
            lock (_lock)
            {
                _middlewares.Add(middleware);
            }
        }

        /// <summary>
        /// 使用 Func 快捷注册中间件
        /// </summary>
        public void Use(Func<IError, ErrorHandlerContext, bool> handler)
        {
            ArgumentNullException.ThrowIfNull(handler);
            Use(new DelegateMiddleware(handler));
        }

        /// <summary>
        /// 处理错误，通过中间件链依次执行
        /// </summary>
        public void Handle(IError error)
        {
            ArgumentNullException.ThrowIfNull(error);

            List<IErrorMiddleware> snapshot;
            lock (_lock)
            {
                snapshot = [.. _middlewares];
            }

            var context = new ErrorHandlerContext();

            // 从最外层（最后注册）到最内层（最先注册）执行
            for (int i = snapshot.Count - 1; i >= 0; i--)
            {
                if (context.IsHandled) break;

                try
                {
                    bool continueProcessing = snapshot[i].Process(error, context);
                    if (!continueProcessing)
                    {
                        context.IsHandled = true;
                        break;
                    }
                }
                catch
                {
                    // 中间件异常不中断链，继续执行下一个
                }
            }
        }

        /// <summary>
        /// 异步处理错误
        /// </summary>
        public async Task HandleAsync(IError error)
        {
            ArgumentNullException.ThrowIfNull(error);

            List<IErrorMiddleware> snapshot;
            lock (_lock)
            {
                snapshot = [.. _middlewares];
            }

            var context = new ErrorHandlerContext();

            for (int i = snapshot.Count - 1; i >= 0; i--)
            {
                if (context.IsHandled) break;

                try
                {
                    bool continueProcessing = await snapshot[i].ProcessAsync(error, context);
                    if (!continueProcessing)
                    {
                        context.IsHandled = true;
                        break;
                    }
                }
                catch
                {
                    // 中间件异常不中断链
                }
            }
        }

        private sealed class DelegateMiddleware(Func<IError, ErrorHandlerContext, bool> handler) : IErrorMiddleware
        {
            private readonly Func<IError, ErrorHandlerContext, bool> _handler = handler;

            public bool Process(IError error, ErrorHandlerContext context) => _handler(error, context);

            public Task<bool> ProcessAsync(IError error, ErrorHandlerContext context)
                => Task.FromResult(_handler(error, context));
        }
    }

    /// <summary>
    /// 错误处理中间件接口，参考 ASP.NET Core 中间件设计
    /// 返回 true 继续传递，返回 false 终止链
    /// </summary>
    public interface IErrorMiddleware
    {
        /// <summary>
        /// 同步处理错误
        /// </summary>
        /// <param name="error">错误对象</param>
        /// <param name="context">处理上下文</param>
        /// <returns>true 继续传递，false 终止链</returns>
        bool Process(IError error, ErrorHandlerContext context);

        /// <summary>
        /// 异步处理错误
        /// </summary>
        Task<bool> ProcessAsync(IError error, ErrorHandlerContext context);
    }

    /// <summary>
    /// 错误处理上下文，在中间件之间传递状态
    /// </summary>
    public sealed class ErrorHandlerContext
    {
        /// <summary>是否已被处理（终止链传播）</summary>
        public bool IsHandled { get; set; }

        /// <summary>附加数据字典，中间件间传递自定义状态</summary>
        public Dictionary<string, object> Properties { get; } = [];
    }
}
