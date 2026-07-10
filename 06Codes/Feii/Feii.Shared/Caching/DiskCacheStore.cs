using System.Text.Json;

namespace Feii.Shared.Caching
{

    /// <summary>
    /// 磁盘缓存存储，基于 JSON 序列化将缓存持久化到磁盘
    /// </summary>
    public sealed class DiskCacheStore<T> : ICacheStore<T>
    {
        private readonly string _cacheDirectory;
        private readonly ICachePolicy _policy;
        private readonly ConcurrentDictionary<CacheKey, string> _keyToFileMap = new();
        private readonly Lock _fileLock = new();
        private bool _disposed;

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            WriteIndented = false
        };

        public string StoreName { get; }

        public int Count
        {
            get
            {
                ThrowIfDisposed();
                EnsureDirectoryExists();
                lock (_fileLock)
                {
                    return Directory.GetFiles(_cacheDirectory, "*.cache").Length;
                }
            }
        }

        public long SizeInBytes
        {
            get
            {
                ThrowIfDisposed();
                EnsureDirectoryExists();
                lock (_fileLock)
                {
                    if (!Directory.Exists(_cacheDirectory))
                        return 0;

                    return Directory.GetFiles(_cacheDirectory, "*.cache")
                       .Sum(f => new FileInfo(f).Length);
                }
            }
        }

#pragma warning disable CS0067 // 事件由接口契约要求，当前未实现触发逻辑
        public event EventHandler<CacheKey>? EntryEvicted;
#pragma warning restore CS0067

        public DiskCacheStore(string storeName, string cacheDirectory, ICachePolicy? policy = null)
        {
            StoreName = storeName ?? throw new ArgumentNullException(nameof(storeName));
            _cacheDirectory = cacheDirectory ?? throw new ArgumentNullException(nameof(cacheDirectory));
            _policy = policy ?? CachePolicy.Default();
            EnsureDirectoryExists();
        }

        public bool TryGet(CacheKey key, out T? value)
        {
            ThrowIfDisposed();

            var filePath = GetFilePath(key);
            lock (_fileLock)
            {
                if (!File.Exists(filePath))
                {
                    value = default;
                    return false;
                }

                try
                {
                    var json = File.ReadAllText(filePath);
                    var entry = JsonSerializer.Deserialize<DiskCacheEntry>(json, JsonOptions);

                    if (entry == null)
                    {
                        value = default;
                        return false;
                    }

                    if (entry.ExpiresAt.HasValue && DateTime.UtcNow > entry.ExpiresAt.Value)
                    {
                        TryDeleteFile(filePath);
                        _keyToFileMap.TryRemove(key, out _);
                        value = default;
                        return false;
                    }

                    value = entry.Value;
                    return true;
                }
                catch
                {
                    value = default;
                    return false;
                }
            }
        }

        public void Set(CacheKey key, T value, ICachePolicy? policy = null)
        {
            ThrowIfDisposed();

            var effectivePolicy = policy ?? _policy;
            var expiresAt = effectivePolicy.DefaultTtl.HasValue
                ? DateTime.UtcNow.Add(effectivePolicy.DefaultTtl.Value)
                : (DateTime?)null;

            var entry = new DiskCacheEntry
            {
                Key = key.FullKey,
                Value = value,
                CreatedAt = DateTime.UtcNow,
                ExpiresAt = expiresAt
            };

            var filePath = GetFilePath(key);
            lock (_fileLock)
            {
                try
                {
                    var json = JsonSerializer.Serialize(entry, JsonOptions);
                    File.WriteAllText(filePath, json);
                    _keyToFileMap[key] = filePath;
                }
                catch
                {
                }
            }
        }

        public bool Remove(CacheKey key)
        {
            ThrowIfDisposed();

            var filePath = GetFilePath(key);
            _keyToFileMap.TryRemove(key, out _);

            lock (_fileLock)
            {
                return TryDeleteFile(filePath);
            }
        }

        public bool Contains(CacheKey key)
        {
            ThrowIfDisposed();

            var filePath = GetFilePath(key);
            lock (_fileLock)
            {
                if (!File.Exists(filePath))
                    return false;

                try
                {
                    var json = File.ReadAllText(filePath);
                    var entry = JsonSerializer.Deserialize<DiskCacheEntry>(json, JsonOptions);

                    if (entry?.ExpiresAt.HasValue == true && DateTime.UtcNow > entry.ExpiresAt.Value)
                    {
                        TryDeleteFile(filePath);
                        _keyToFileMap.TryRemove(key, out _);
                        return false;
                    }

                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        public void Clear()
        {
            ThrowIfDisposed();

            _keyToFileMap.Clear();
            lock (_fileLock)
            {
                if (!Directory.Exists(_cacheDirectory))
                    return;

                foreach (var file in Directory.GetFiles(_cacheDirectory, "*.cache"))
                {
                    TryDeleteFile(file);
                }
            }
        }

        private string GetFilePath(CacheKey key)
        {
            if (_keyToFileMap.TryGetValue(key, out var cachedPath))
                return cachedPath;

            var hash = key.FullKey.GetHashCode(StringComparison.Ordinal);
            var fileName = $"{Math.Abs(hash):X8}_{key.Module}_{key.ObjectType}.cache";
            var invalidChars = Path.GetInvalidFileNameChars();
            fileName = string.Join("_", fileName.Split(invalidChars));

            var path = Path.Combine(_cacheDirectory, fileName);
            _keyToFileMap[key] = path;
            return path;
        }

        private void EnsureDirectoryExists()
        {
            lock (_fileLock)
            {
                if (!Directory.Exists(_cacheDirectory))
                {
                    Directory.CreateDirectory(_cacheDirectory);
                }
            }
        }

        private static bool TryDeleteFile(string filePath)
        {
            try
            {
                if (File.Exists(filePath))
                {
                    File.Delete(filePath);
                    return true;
                }
            }
            catch
            {
            }

            return false;
        }

        private void ThrowIfDisposed()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _keyToFileMap.Clear();
        }

        private sealed class DiskCacheEntry
        {
            public string? Key { get; set; }
            public T? Value { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime? ExpiresAt { get; set; }
        }
    }

}
