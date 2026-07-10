namespace Feii.Shared.Logging
{

    /// <summary>
    /// 日志条目，包含单条日志的所有信息
    /// </summary>
    public sealed class LogEntry
    {
        public LogLevel Level { get; init; }
        public string Message { get; init; } = string.Empty;
        public string CategoryName { get; init; } = string.Empty;
        public Exception? Exception { get; init; }
        public DateTime Timestamp { get; init; } = DateTime.Now;
    }

    /// <summary>
    /// 日志缓存服务，使用 RingBuffer 环形缓冲区存储最近的日志条目
    /// 参考 Bamboo ringbuffer_sink 设计，替代原来的 LinkedList 实现
    /// 优势：固定容量环形覆盖，无需手动 RemoveFirst，内存分配更少
    /// </summary>
    public sealed class LogCacheService
    {
        private readonly RingBuffer<LogEntry> _buffer;

        public int Count => _buffer.Count;

        public LogCacheService(int maxCapacity = 1000)
        {
            if (maxCapacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxCapacity), "最大容量必须大于0");
            _buffer = new RingBuffer<LogEntry>(maxCapacity);
        }

        /// <summary>
        /// 添加一条日志条目
        /// </summary>
        public void Add(LogEntry entry)
        {
            ArgumentNullException.ThrowIfNull(entry);
            _buffer.Add(entry);
        }

        /// <summary>
        /// 获取最近的日志条目
        /// </summary>
        /// <param name="count">获取的条目数量</param>
        /// <param name="filter">可选的日志级别过滤</param>
        public IReadOnlyList<LogEntry> GetRecentLogs(int count, LogLevel? filter = null)
        {
            return _buffer.GetRecent(count,
                filter.HasValue ? (e => e.Level >= filter.Value) : null);
        }

        /// <summary>
        /// 清空所有缓存日志
        /// </summary>
        public void Clear()
        {
            _buffer.Clear();
        }
    }

}
