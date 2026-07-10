namespace Feii.Shared.EventBuses
{
    public interface IEventBus
    {
        void Publish<TEvent>(TEvent eventData) where TEvent : class;

        Task PublishAsync<TEvent>(TEvent eventData, CancellationToken ct = default) where TEvent : class;

        IEventSubscription Subscribe<TEvent>(IEventHandler<TEvent> handler, int priority = 0) where TEvent : class;

        IEventSubscription Subscribe<TEvent>(IEventHandler<TEvent> handler, bool keepSubscriberReferenceAlive, int priority = 0) where TEvent : class;

        void Unsubscribe<TEvent>(IEventHandler<TEvent> handler) where TEvent : class;

        void Clear();

        int GetSubscriptionCount<TEvent>() where TEvent : class;

        IEventSubscription Subscribe<TEvent>(Action<TEvent> handler, int priority = 0) where TEvent : class;

        void PublishWithDedup<TEvent>(TEvent eventData, long? deduplicateKey = null) where TEvent : class;

        void FlushPendingNotifications();

        int PendingNotificationCount { get; }
    }
}
