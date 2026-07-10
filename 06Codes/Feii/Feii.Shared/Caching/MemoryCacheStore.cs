namespace Feii.Shared.Caching
{

    /// <summary>
    /// 内存缓存存储，基于 ConcurrentDictionary 实现线程安全的缓存操作
    /// </summary>
    public sealed class MemoryCacheStore<T> : ICacheStore<T>
    {
        private readonly ConcurrentDictionary<CacheKey, CacheEntry<T>> _entries = new();
        private readonly ICachePolicy _policy;
        private long _estimatedSizeBytes;
        private bool _disposed;

        public string StoreName { get; }
        public int Count => _entries.Count;
        public long SizeInBytes => Interlocked.Read(ref _estimatedSizeBytes);

        public event EventHandler<CacheKey>? EntryEvicted;

        public MemoryCacheStore(string storeName, ICachePolicy? policy = null)
        {
            StoreName = storeName ?? throw new ArgumentNullException(nameof(storeName));
            _policy = policy ?? CachePolicy.Default();
        }

        public bool TryGet(CacheKey key, out T? value)
        {
            ThrowIfDisposed();

            if (_entries.TryGetValue(key, out var entry))
            {
                if (entry.IsExpired)
                {
                    RemoveEntry(key, entry);
                    value = default;
                    return false;
                }

                entry.Touch();
                value = entry.Value;
                return true;
            }

            value = default;
            return false;
        }

        public void Set(CacheKey key, T value, ICachePolicy? policy = null)
        {
            ThrowIfDisposed();

            var effectivePolicy = policy ?? _policy;
            var expiresAt = effectivePolicy.DefaultTtl.HasValue
                ? DateTime.UtcNow.Add(effectivePolicy.DefaultTtl.Value)
                : (DateTime?)null;

            var entry = new CacheEntry<T>(key, value, expiresAt);

            if (_entries.TryGetValue(key, out var existingEntry))
            {
                Interlocked.Add(ref _estimatedSizeBytes, -EstimateSize(existingEntry));
            }

            _entries[key] = entry;
            Interlocked.Add(ref _estimatedSizeBytes, EstimateSize(entry));

            EvictIfNeeded(effectivePolicy);
        }

        public bool Remove(CacheKey key)
        {
            ThrowIfDisposed();

            if (_entries.TryRemove(key, out var entry))
            {
                Interlocked.Add(ref _estimatedSizeBytes, -EstimateSize(entry));
                return true;
            }

            return false;
        }

        public bool Contains(CacheKey key)
        {
            ThrowIfDisposed();

            if (_entries.TryGetValue(key, out var entry))
            {
                if (entry.IsExpired)
                {
                    RemoveEntry(key, entry);
                    return false;
                }

                return true;
            }

            return false;
        }

        public void Clear()
        {
            ThrowIfDisposed();

            _entries.Clear();
            Interlocked.Exchange(ref _estimatedSizeBytes, 0);
        }

        private void RemoveEntry(CacheKey key, CacheEntry<T> entry)
        {
            if (_entries.TryRemove(key, out _))
            {
                Interlocked.Add(ref _estimatedSizeBytes, -EstimateSize(entry));
            }
        }

        private void EvictIfNeeded(ICachePolicy policy)
        {
            var expiredKeys = _entries.Where(e => e.Value.IsExpired)
                .Select(e => e.Key)
                .ToList();

            foreach (var key in expiredKeys)
            {
                if (_entries.TryRemove(key, out var expiredEntry))
                {
                    Interlocked.Add(ref _estimatedSizeBytes, -EstimateSize(expiredEntry));
                    EntryEvicted?.Invoke(this, key);
                }
            }

            while (_entries.Count > policy.MaxEntryCount ||
                   Interlocked.Read(ref _estimatedSizeBytes) > policy.MaxSizeBytes)
            {
                var keyToEvict = SelectEvictionKey(policy.EvictionPolicy);
                if (keyToEvict == null)
                    break;

                if (_entries.TryRemove(keyToEvict.Value, out var evictedEntry))
                {
                    Interlocked.Add(ref _estimatedSizeBytes, -EstimateSize(evictedEntry));
                    EntryEvicted?.Invoke(this, keyToEvict.Value);
                }
            }
        }

        private CacheKey? SelectEvictionKey(EvictionPolicy policy)
        {
            if (_entries.IsEmpty)
                return null;

            return policy switch
            {
                EvictionPolicy.LRU => _entries.OrderBy(e => e.Value.LastAccessedAt).FirstOrDefault().Key,
                EvictionPolicy.LFU => _entries.OrderBy(e => e.Value.AccessCount).FirstOrDefault().Key,
                EvictionPolicy.FIFO => _entries.OrderBy(e => e.Value.CreatedAt).FirstOrDefault().Key,
                _ => null
            };
        }

        private static long EstimateSize(CacheEntry<T> entry)
        {
            long size = 24 + IntPtr.Size * 2;

            size += entry.Key.FullKey.Length * 2L;

            if (entry.Value is not null)
            {
                size += entry.Value switch
                {
                    string s => 24 + s.Length * 2L,
                    Array array => 24 + array.Length * IntPtr.Size,
                    _ => IntPtr.Size <= 8 ? 64 : 32
                };
            }

            return size;
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _entries.Clear();
            Interlocked.Exchange(ref _estimatedSizeBytes, 0);
        }
    }

}
