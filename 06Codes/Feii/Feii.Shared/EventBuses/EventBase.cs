namespace Feii.Shared.EventBuses
{
    /// <summary>
    /// 事件基类，所有 Feii 事件必须继承此类
    /// 参考 Bamboo EventSystem 的 Event 基类 + EEventType 枚举驱动设计
    /// 每个事件携带 FeiiEventType 标识，用于类型化路由和日志追踪
    /// </summary>
    public abstract class EventBase
    {
        /// <summary>
        /// 事件类型标识，由子类在构造时指定
        /// </summary>
        public FeiiEventType EventType { get; }

        /// <summary>
        /// 事件创建时间戳（UTC）
        /// </summary>
        public DateTime Timestamp { get; }

        /// <summary>
        /// 事件来源标识，用于日志追踪（可选）
        /// </summary>
        public string? Source { get; init; }

        protected EventBase(FeiiEventType eventType)
        {
            EventType = eventType;
            Timestamp = DateTime.UtcNow;
        }

        public override string ToString()
        {
            return Source is not null
                ? $"[{EventType}] {Source}"
                : $"[{EventType}]";
        }
    }
}
