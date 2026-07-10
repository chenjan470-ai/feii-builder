namespace Feii.Shared.Caching
{

    /// <summary>
    /// 缓存淘汰策略
    /// </summary>
    public enum EvictionPolicy
    {
        /// <summary>不淘汰</summary>
        None = 0,

        /// <summary>最近最少使用</summary>
        LRU = 1,

        /// <summary>最不经常使用</summary>
        LFU = 2,

        /// <summary>先进先出</summary>
        FIFO = 3
    }

}
