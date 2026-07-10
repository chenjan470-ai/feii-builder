namespace Feii.Shared.EventBuses
{
    /// <summary>
    /// 事件订阅接口，管理单个订阅的生命周期
    /// </summary>
    public interface IEventSubscription : IDisposable
    {
        /// <summary>
        /// 订阅关联的事件类型
        /// </summary>
        Type EventType { get; }

        /// <summary>
        /// 取消当前订阅，从事件总线中移除对应的处理器
        /// </summary>
        void Unsubscribe();
    }
}
