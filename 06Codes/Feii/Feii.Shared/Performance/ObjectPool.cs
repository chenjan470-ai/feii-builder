namespace Feii.Shared.Performance
{
    /// <summary>
    /// 通用对象池
    /// 提供线程安全的对象复用机制，减少GC压力
    /// 使用栈结构（LIFO）优化缓存局部性，支持工厂委托和重置回调
    /// </summary>
    /// <typeparam name="T">池化对象类型，必须为引用类型</typeparam>
    public class ObjectPool<T> where T : class
    {
        private readonly Stack<T> _pool;
        private readonly Func<T> _factory;
        private readonly Action<T>? _resetAction;
        private readonly int _maxSize;
        private readonly object _lock = new();

        /// <summary>当前可用对象数量</summary>
        public int AvailableCount
        {
            get { lock (_lock) { return _pool.Count; } }
        }

        /// <summary>
        /// 创建对象池
        /// </summary>
        /// <param name="factory">对象工厂委托，用于创建新实例</param>
        /// <param name="maxSize">池最大容量</param>
        /// <param name="resetAction">对象重置回调，在归还时调用</param>
        public ObjectPool(Func<T> factory, int maxSize = 64, Action<T>? resetAction = null)
        {
            ArgumentNullException.ThrowIfNull(factory);
            _factory = factory;
            _maxSize = maxSize;
            _resetAction = resetAction;
            _pool = new Stack<T>(Math.Min(16, maxSize));
        }

        /// <summary>
        /// 从池中获取对象，池为空时通过工厂创建新实例
        /// </summary>
        public T Acquire()
        {
            lock (_lock)
            {
                if (_pool.Count > 0)
                    return _pool.Pop();
            }
            return _factory();
        }

        /// <summary>
        /// 将对象归还到池中，归还前会调用重置回调
        /// </summary>
        public void Release(T item)
        {
            if (item is null) return;

            _resetAction?.Invoke(item);

            lock (_lock)
            {
                if (_pool.Count < _maxSize)
                    _pool.Push(item);
            }
        }

        /// <summary>
        /// 清空池中所有对象
        /// </summary>
        public void Clear()
        {
            lock (_lock) { _pool.Clear(); }
        }

        /// <summary>
        /// 裁剪池中多余的对象，保留指定数量
        /// </summary>
        public void TrimExcess(int retainCount = 0)
        {
            lock (_lock)
            {
                while (_pool.Count > retainCount)
                    _pool.Pop();
            }
        }
    }
}
