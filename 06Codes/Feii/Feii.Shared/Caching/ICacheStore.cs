namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存存储接口，定义缓存的基本读写操作
    /// </summary>
    /// <typeparam name="T">缓存值类型</typeparam>
    public interface ICacheStore<T> : IDisposable
    {
        /// <summary>存储名称</summary>
        string StoreName { get; }

        /// <summary>
        /// 尝试获取缓存值
        /// </summary>
        bool TryGet(CacheKey key, out T? value);

        /// <summary>
        /// 设置缓存值
        /// </summary>
        void Set(CacheKey key, T value, ICachePolicy? policy = null);

        /// <summary>
        /// 移除指定缓存条目
        /// </summary>
        bool Remove(CacheKey key);

        /// <summary>
        /// 是否包含指定键的缓存条目
        /// </summary>
        bool Contains(CacheKey key);

        /// <summary>
        /// 清空所有缓存条目
        /// </summary>
        void Clear();

        /// <summary>当前缓存条目数量</summary>
        int Count { get; }

        /// <summary>当前缓存估算大小（字节）</summary>
        long SizeInBytes { get; }

        /// <summary>条目被淘汰时触发</summary>
        event EventHandler<CacheKey>? EntryEvicted;
    }

}
