namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存管理器接口，管理多个缓存存储实例
    /// </summary>
    public interface ICacheManager : IDisposable
    {
        /// <summary>
        /// 获取或创建指定名称的缓存存储
        /// </summary>
        ICacheStore<T> GetStore<T>(string storeName);

        /// <summary>
        /// 移除指定名称的缓存存储
        /// </summary>
        void RemoveStore(string storeName);

        /// <summary>
        /// 是否存在指定名称的缓存存储
        /// </summary>
        bool HasStore(string storeName);

        /// <summary>
        /// 清空所有缓存存储
        /// </summary>
        void ClearAll();

        /// <summary>
        /// 获取所有缓存存储名称
        /// </summary>
        IReadOnlyList<string> GetStoreNames();

        /// <summary>存储创建时触发</summary>
        event EventHandler<string>? StoreCreated;

        /// <summary>存储移除时触发</summary>
        event EventHandler<string>? StoreRemoved;
    }

}
