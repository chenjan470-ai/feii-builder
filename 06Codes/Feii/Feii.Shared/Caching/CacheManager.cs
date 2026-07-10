namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存管理器，管理多个缓存存储实例的生命周期
    /// </summary>
    public sealed class CacheManager : ICacheManager
    {
        private readonly ConcurrentDictionary<string, object> _stores = new();
        private readonly ConcurrentDictionary<string, ICachePolicy> _policies = new();
        private bool _disposed;

        public event EventHandler<string>? StoreCreated;
        public event EventHandler<string>? StoreRemoved;

        /// <summary>
        /// 获取或创建指定名称的内存缓存存储
        /// </summary>
        public ICacheStore<T> GetStore<T>(string storeName)
        {
            ThrowIfDisposed();

            var store = (ICacheStore<T>)_stores.GetOrAdd(storeName, name =>
            {
                var policy = _policies.GetValueOrDefault(name);
                var newStore = new MemoryCacheStore<T>(name, policy);
                StoreCreated?.Invoke(this, name);
                return newStore;
            });

            return store;
        }

        /// <summary>
        /// 获取或创建指定名称的内存缓存存储，使用指定策略
        /// </summary>
        public ICacheStore<T> GetStore<T>(string storeName, ICachePolicy policy)
        {
            ThrowIfDisposed();

            _policies[storeName] = policy;

            var store = (ICacheStore<T>)_stores.GetOrAdd(storeName, name =>
            {
                var newStore = new MemoryCacheStore<T>(name, policy);
                StoreCreated?.Invoke(this, name);
                return newStore;
            });

            return store;
        }

        public void RemoveStore(string storeName)
        {
            ThrowIfDisposed();

            if (_stores.TryRemove(storeName, out var store))
            {
                _policies.TryRemove(storeName, out _);

                if (store is IDisposable disposable)
                {
                    disposable.Dispose();
                }

                StoreRemoved?.Invoke(this, storeName);
            }
        }

        public bool HasStore(string storeName)
        {
            ThrowIfDisposed();
            return _stores.ContainsKey(storeName);
        }

        public void ClearAll()
        {
            ThrowIfDisposed();

            foreach (var store in _stores.Values)
            {
                if (store is IDisposable disposable)
                {
                    try
                    {
                        var clearMethod = disposable.GetType().GetMethod("Clear");
                        clearMethod?.Invoke(disposable, null);
                    }
                    catch
                    {
                    }
                }
            }
        }

        public IReadOnlyList<string> GetStoreNames()
        {
            ThrowIfDisposed();
            return _stores.Keys.ToList();
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            foreach (var store in _stores.Values)
            {
                if (store is IDisposable disposable)
                {
                    try
                    {
                        disposable.Dispose();
                    }
                    catch
                    {
                    }
                }
            }

            _stores.Clear();
            _policies.Clear();
        }
    }

}
