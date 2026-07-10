namespace Feii.Shared.Logging
{
    /// <summary>
    /// 环形缓冲区，参考 Bamboo ringbuffer_sink 设计
    /// 固定容量的环形存储，新条目覆盖最旧条目
    /// 相比 LinkedList 实现，内存分配更少，缓存局部性更好
    /// </summary>
    public sealed class RingBuffer<T>
    {
        private readonly T[] _buffer;
        private readonly int _capacity;
        private int _head;
        private int _count;
        private readonly object _lock = new();

        /// <summary>当前元素数量</summary>
        public int Count
        {
            get
            {
                lock (_lock) { return _count; }
            }
        }

        /// <summary>
        /// 创建环形缓冲区
        /// </summary>
        /// <param name="capacity">缓冲区容量，必须大于0</param>
        public RingBuffer(int capacity)
        {
            if (capacity <= 0)
                throw new ArgumentOutOfRangeException(nameof(capacity), "容量必须大于0");
            _capacity = capacity;
            _buffer = new T[capacity];
            _head = 0;
            _count = 0;
        }

        /// <summary>
        /// 添加一个元素，缓冲区满时覆盖最旧元素
        /// </summary>
        public void Add(T item)
        {
            ArgumentNullException.ThrowIfNull(item);

            lock (_lock)
            {
                if (_count < _capacity)
                {
                    _buffer[_count] = item;
                    _count++;
                }
                else
                {
                    _buffer[_head] = item;
                    _head = (_head + 1) % _capacity;
                }
            }
        }

        /// <summary>
        /// 获取最近的 N 个元素（按添加顺序，最旧在前）
        /// </summary>
        /// <param name="count">获取数量</param>
        /// <param name="filter">可选过滤条件</param>
        public IReadOnlyList<T> GetRecent(int count, Func<T, bool>? filter = null)
        {
            if (count <= 0) return [];

            lock (_lock)
            {
                int toSkip = Math.Max(0, _count - count);
                var result = new List<T>(Math.Min(count, _count));

                for (int i = 0; i < _count; i++)
                {
                    int idx = (_head + i) % _count;
                    // 修正：当 _count < _capacity 时，_head=0，idx 直接为 i
                    if (_count < _capacity)
                        idx = i;

                    var item = _buffer[idx];
                    if (filter is null || filter(item))
                    {
                        if (toSkip > 0)
                        {
                            toSkip--;
                            continue;
                        }
                        result.Add(item);
                    }
                }

                return result;
            }
        }

        /// <summary>
        /// 清空缓冲区
        /// </summary>
        public void Clear()
        {
            lock (_lock)
            {
                Array.Clear(_buffer, 0, _count);
                _head = 0;
                _count = 0;
            }
        }
    }
}
