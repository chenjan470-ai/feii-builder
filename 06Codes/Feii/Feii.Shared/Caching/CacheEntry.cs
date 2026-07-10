namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存条目，封装缓存值及其元数据
    /// </summary>
    public class CacheEntry<T>
    {
        /// <summary>缓存键</summary>
        public CacheKey Key { get; }

        /// <summary>缓存值</summary>
        public T? Value { get; }

        /// <summary>创建时间（UTC）</summary>
        public DateTime CreatedAt { get; }

        /// <summary>过期时间（UTC），为 null 表示永不过期</summary>
        public DateTime? ExpiresAt { get; }

        /// <summary>最后访问时间（UTC）</summary>
        public DateTime LastAccessedAt { get; set; }

        /// <summary>访问次数</summary>
        public int AccessCount { get; set; }

        public CacheEntry(CacheKey key, T? value, DateTime? expiresAt = null)
        {
            Key = key;
            Value = value;
            CreatedAt = DateTime.UtcNow;
            ExpiresAt = expiresAt;
            LastAccessedAt = CreatedAt;
            AccessCount = 0;
        }

        /// <summary>是否已过期</summary>
        public bool IsExpired => ExpiresAt.HasValue && DateTime.UtcNow > ExpiresAt.Value;

        /// <summary>
        /// 标记条目被访问，更新访问时间和计数
        /// </summary>
        public void Touch()
        {
            LastAccessedAt = DateTime.UtcNow;
            AccessCount++;
        }
    }

}
