namespace Feii.Shared.EventBuses
{
    /// <summary>
    /// 事件处理器接口，定义同步和异步的事件处理契约
    /// </summary>
    /// <typeparam name="TEvent">事件数据类型，必须为引用类型</typeparam>
    public interface IEventHandler<TEvent> where TEvent : class
    {
        /// <summary>
        /// 同步处理事件
        /// </summary>
        /// <param name="eventData">事件数据实例</param>
        void Handle(TEvent eventData);

        /// <summary>
        /// 异步处理事件，支持取消令牌
        /// </summary>
        /// <param name="eventData">事件数据实例</param>
        /// <param name="ct">取消令牌</param>
        Task HandleAsync(TEvent eventData, CancellationToken ct);
    }
}
