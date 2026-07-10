namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存策略实现，提供多种工厂方法创建策略实例
    /// </summary>
    public sealed class CachePolicy : ICachePolicy
    {
        private const long DefaultMaxSizeBytes = 100 * 1024 * 1024;
        private const int DefaultMaxEntryCount = 10000;

        public EvictionPolicy EvictionPolicy { get; }
        public TimeSpan? DefaultTtl { get; }
        public long MaxSizeBytes { get; }
        public int MaxEntryCount { get; }

        private CachePolicy(
            EvictionPolicy evictionPolicy,
            TimeSpan? defaultTtl,
            long maxSizeBytes,
            int maxEntryCount)
        {
            EvictionPolicy = evictionPolicy;
            DefaultTtl = defaultTtl;
            MaxSizeBytes = maxSizeBytes;
            MaxEntryCount = maxEntryCount;
        }

        /// <summary>
        /// 默认策略：LRU 淘汰，无 TTL，最大 100MB，最多 10000 条
        /// </summary>
        public static CachePolicy Default() => new(
            EvictionPolicy.LRU,
            defaultTtl: null,
            maxSizeBytes: DefaultMaxSizeBytes,
            maxEntryCount: DefaultMaxEntryCount);

        /// <summary>
        /// 指定 TTL 的策略
        /// </summary>
        public static CachePolicy WithTtl(TimeSpan ttl) => new(
            EvictionPolicy.LRU,
            defaultTtl: ttl,
            maxSizeBytes: DefaultMaxSizeBytes,
            maxEntryCount: DefaultMaxEntryCount);

        /// <summary>
        /// 指定最大缓存大小的策略
        /// </summary>
        public static CachePolicy WithMaxSize(long maxSizeBytes) => new(
            EvictionPolicy.LRU,
            defaultTtl: null,
            maxSizeBytes: maxSizeBytes,
            maxEntryCount: DefaultMaxEntryCount);

        /// <summary>
        /// 指定淘汰策略
        /// </summary>
        public static CachePolicy WithEviction(EvictionPolicy evictionPolicy) => new(
            evictionPolicy,
            defaultTtl: null,
            maxSizeBytes: DefaultMaxSizeBytes,
            maxEntryCount: DefaultMaxEntryCount);

        /// <summary>
        /// 自定义所有参数的策略
        /// </summary>
        public static CachePolicy Custom(
            EvictionPolicy evictionPolicy,
            TimeSpan? defaultTtl = null,
            long maxSizeBytes = DefaultMaxSizeBytes,
            int maxEntryCount = DefaultMaxEntryCount) => new(
            evictionPolicy,
            defaultTtl,
            maxSizeBytes,
            maxEntryCount);

        public bool ShouldEvict<T>(CacheEntry<T> entry, int currentCount, long currentSizeBytes)
        {
            if (entry.IsExpired)
                return true;

            if (currentCount > MaxEntryCount)
                return true;

            if (currentSizeBytes > MaxSizeBytes)
                return true;

            return false;
        }
    }

}
