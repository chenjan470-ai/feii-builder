namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存策略接口，定义缓存淘汰规则和容量限制
    /// </summary>
    public interface ICachePolicy
    {
        /// <summary>淘汰策略</summary>
        EvictionPolicy EvictionPolicy { get; }

        /// <summary>默认存活时间，为 null 表示永不过期</summary>
        TimeSpan? DefaultTtl { get; }

        /// <summary>最大缓存大小（字节）</summary>
        long MaxSizeBytes { get; }

        /// <summary>最大条目数量</summary>
        int MaxEntryCount { get; }

        /// <summary>
        /// 判断指定条目是否应被淘汰
        /// </summary>
        bool ShouldEvict<T>(CacheEntry<T> entry, int currentCount, long currentSizeBytes);
    }

}
