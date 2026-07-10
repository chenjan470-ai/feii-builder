namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存键，格式为 {Module}:{PartId}:{ObjectType}
    /// </summary>
    public readonly struct CacheKey : IEquatable<CacheKey>
    {
        /// <summary>模块名称</summary>
        public string Module { get; }

        /// <summary>部件标识</summary>
        public string PartId { get; }

        /// <summary>对象类型</summary>
        public string ObjectType { get; }

        /// <summary>完整缓存键字符串</summary>
        public string FullKey { get; }

        public CacheKey(string module, string partId, string objectType)
        {
            Module = module ?? throw new ArgumentNullException(nameof(module));
            PartId = partId ?? throw new ArgumentNullException(nameof(partId));
            ObjectType = objectType ?? throw new ArgumentNullException(nameof(objectType));
            FullKey = $"{Module}:{PartId}:{ObjectType}";
        }

        /// <summary>
        /// 创建缓存键
        /// </summary>
        public static CacheKey Create(string module, string partId, string objectType)
        {
            return new CacheKey(module, partId, objectType);
        }

        public bool Equals(CacheKey other) => FullKey == other.FullKey;
        public override bool Equals(object? obj) => obj is CacheKey other && Equals(other);
        public override int GetHashCode() => FullKey.GetHashCode();
        public override string ToString() => FullKey;

        public static bool operator ==(CacheKey left, CacheKey right) => left.Equals(right);
        public static bool operator !=(CacheKey left, CacheKey right) => !left.Equals(right);
    }

}
