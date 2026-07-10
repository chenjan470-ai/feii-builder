using System.Runtime.CompilerServices;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 分块动态数组
    /// 参考 geometry4Sharp DVector&lt;T&gt;，使用固定大小块存储替代连续数组
    ///
    /// 优势：
    /// - 扩容时无需整块拷贝，仅增加新块
    /// - 大数组遍历缓存友好（按块连续访问）
    /// - 索引计算使用位移和掩码，高效
    ///
    /// 块大小为 2048（2^11），索引计算：
    /// - 块索引 = index >> 11
    /// - 块内偏移 = index &amp; 0x7FF
    /// </summary>
    public class DVector<T> : IReadOnlyList<T>
        where T : struct
    {
        private const int BlockSizeBits = 11;
        private const int BlockSize = 1 << BlockSizeBits;   // 2048
        private const int BlockIndexMask = BlockSize - 1;   // 0x7FF

        private readonly List<T[]> _blocks = [];
        private int _count;

        /// <summary>元素数量</summary>
        public int Count => _count;

        /// <summary>块数量</summary>
        public int BlockCount => _blocks.Count;

        /// <summary>总容量（块数 × 块大小）</summary>
        public int Capacity => _blocks.Count * BlockSize;

        /// <summary>
        /// 按索引访问元素
        /// 使用位移和掩码计算，避免除法和取模
        /// </summary>
        public T this[int index]
        {
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            get
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index);
                if (index >= _count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"索引 {index} 超出范围 [0, {_count})");
                return _blocks[index >> BlockSizeBits][index & BlockIndexMask];
            }
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            set
            {
                ArgumentOutOfRangeException.ThrowIfNegative(index);
                if (index >= _count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"索引 {index} 超出范围 [0, {_count})");
                _blocks[index >> BlockSizeBits][index & BlockIndexMask] = value;
            }
        }

        /// <summary>IReadOnlyList 显式实现</summary>
        T IReadOnlyList<T>.this[int index] => this[index];

        /// <summary>空构造</summary>
        public DVector() { }

        /// <summary>预分配容量构造</summary>
        public DVector(int initialCapacity)
        {
            EnsureCapacity(initialCapacity);
        }

        /// <summary>从 ReadOnlySpan 构造</summary>
        public DVector(ReadOnlySpan<T> source)
        {
            EnsureCapacity(source.Length);
            CopySpanToBlocks(source, _count);
            _count += source.Length;
        }

        /// <summary>从可枚举集合构造</summary>
        public DVector(IEnumerable<T> source)
        {
            ArgumentNullException.ThrowIfNull(source);

            // 优先尝试获取 Count 以预分配容量
            if (source is ICollection<T> collection)
                EnsureCapacity(collection.Count);

            foreach (T item in source)
                Add(item);
        }

        /// <summary>添加单个元素</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Add(T value)
        {
            int blockIndex = _count >> BlockSizeBits;
            int offset = _count & BlockIndexMask;

            if (blockIndex >= _blocks.Count)
                _blocks.Add(GC.AllocateUninitializedArray<T>(BlockSize));

            _blocks[blockIndex][offset] = value;
            _count++;
        }

        /// <summary>批量添加元素（Span 版本）</summary>
        public void AddRange(ReadOnlySpan<T> values)
        {
            if (values.IsEmpty)
                return;

            EnsureCapacity(_count + values.Length);
            CopySpanToBlocks(values, _count);
            _count += values.Length;
        }

        /// <summary>批量添加元素（可枚举版本）</summary>
        public void AddRange(IEnumerable<T> values)
        {
            ArgumentNullException.ThrowIfNull(values);

            if (values is ICollection<T> collection)
                EnsureCapacity(_count + collection.Count);

            foreach (T item in values)
                Add(item);
        }

        /// <summary>获取指定块的数据引用</summary>
        public T[] GetBlock(int blockIndex)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(blockIndex);
            if (blockIndex >= _blocks.Count)
                throw new ArgumentOutOfRangeException(nameof(blockIndex), $"块索引 {blockIndex} 超出范围 [0, {_blocks.Count})");
            return _blocks[blockIndex];
        }

        /// <summary>
        /// 按块遍历，对每个元素执行操作
        /// 遍历顺序按块连续访问，缓存友好
        /// </summary>
        /// <param name="func">操作函数，参数为 (元素值, 全局索引)</param>
        public void Apply(Action<T, int> func)
        {
            ArgumentNullException.ThrowIfNull(func);

            int remaining = _count;
            for (int bi = 0; bi < _blocks.Count && remaining > 0; bi++)
            {
                T[] block = _blocks[bi];
                int countInBlock = Math.Min(BlockSize, remaining);
                int baseIndex = bi << BlockSizeBits;

                for (int i = 0; i < countInBlock; i++)
                    func(block[i], baseIndex + i);

                remaining -= countInBlock;
            }
        }

        /// <summary>
        /// 按块遍历并替换元素
        /// 遍历顺序按块连续访问，缓存友好
        /// </summary>
        /// <param name="func">替换函数，参数为 (元素值, 全局索引)，返回替换后的值</param>
        public void ApplyReplace(Func<T, int, T> func)
        {
            ArgumentNullException.ThrowIfNull(func);

            int remaining = _count;
            for (int bi = 0; bi < _blocks.Count && remaining > 0; bi++)
            {
                T[] block = _blocks[bi];
                int countInBlock = Math.Min(BlockSize, remaining);
                int baseIndex = bi << BlockSizeBits;

                for (int i = 0; i < countInBlock; i++)
                    block[i] = func(block[i], baseIndex + i);

                remaining -= countInBlock;
            }
        }

        /// <summary>
        /// 清空所有元素
        /// 保留已分配的块供复用，避免重新分配
        /// </summary>
        public void Clear()
        {
            if (_count == 0)
                return;

            // 清零所有有效块中的已使用区域，防止持有块引用的外部代码读到脏数据
            int fullBlocks = _count >> BlockSizeBits;
            int lastBlockUsed = _count & BlockIndexMask;

            for (int bi = 0; bi < fullBlocks; bi++)
                Array.Clear(_blocks[bi], 0, BlockSize);

            if (lastBlockUsed > 0)
                Array.Clear(_blocks[fullBlocks], 0, lastBlockUsed);

            _count = 0;
        }

        /// <summary>释放多余的未使用块，仅保留容纳当前元素所需的最少块数</summary>
        public void TrimExcess()
        {
            int requiredBlocks = _count == 0 ? 0 : ((_count - 1) >> BlockSizeBits) + 1;
            while (_blocks.Count > requiredBlocks)
                _blocks.RemoveAt(_blocks.Count - 1);
        }

        /// <summary>转为连续数组</summary>
        public T[] ToArray()
        {
            if (_count == 0)
                return [];

            T[] result = GC.AllocateUninitializedArray<T>(_count);
            CopyTo(result);
            return result;
        }

        /// <summary>拷贝所有元素到目标 Span</summary>
        public void CopyTo(Span<T> destination)
        {
            if (destination.Length < _count)
                throw new ArgumentException($"目标 Span 长度 {destination.Length} 小于元素数量 {_count}", nameof(destination));

            int remaining = _count;
            int destOffset = 0;
            for (int bi = 0; bi < _blocks.Count && remaining > 0; bi++)
            {
                int countInBlock = Math.Min(BlockSize, remaining);
                _blocks[bi].AsSpan(0, countInBlock).CopyTo(destination.Slice(destOffset, countInBlock));
                destOffset += countInBlock;
                remaining -= countInBlock;
            }
        }

        /// <summary>
        /// 拷贝指定块的有效元素到目标 Span
        /// </summary>
        /// <param name="blockIndex">块索引</param>
        /// <param name="destination">目标 Span，长度必须 >= 该块的有效元素数</param>
        public void CopyBlockTo(int blockIndex, Span<T> destination)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(blockIndex);
            if (blockIndex >= _blocks.Count)
                throw new ArgumentOutOfRangeException(nameof(blockIndex), $"块索引 {blockIndex} 超出范围 [0, {_blocks.Count})");

            int elementsInBlock = GetBlockElementCount(blockIndex);

            if (destination.Length < elementsInBlock)
                throw new ArgumentException($"目标 Span 长度 {destination.Length} 小于块内元素数量 {elementsInBlock}", nameof(destination));

            _blocks[blockIndex].AsSpan(0, elementsInBlock).CopyTo(destination);
        }

        /// <summary>确保最小容量</summary>
        public void EnsureCapacity(int minCapacity)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(minCapacity);

            int requiredBlocks = (minCapacity + BlockSize - 1) >> BlockSizeBits;
            while (_blocks.Count < requiredBlocks)
                _blocks.Add(GC.AllocateUninitializedArray<T>(BlockSize));
        }

        /// <summary>获取枚举器</summary>
        public IEnumerator<T> GetEnumerator()
        {
            int remaining = _count;
            for (int bi = 0; bi < _blocks.Count && remaining > 0; bi++)
            {
                T[] block = _blocks[bi];
                int countInBlock = Math.Min(BlockSize, remaining);
                for (int i = 0; i < countInBlock; i++)
                    yield return block[i];
                remaining -= countInBlock;
            }
        }

        /// <summary>显式实现非泛型枚举器</summary>
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        /// <summary>
        /// 将源 Span 数据拷贝到从 destGlobalIndex 开始的块存储中
        /// 调用方须确保容量已足够，且数据可能跨越多个块边界
        /// </summary>
        private void CopySpanToBlocks(ReadOnlySpan<T> source, int destGlobalIndex)
        {
            int srcOffset = 0;
            int remaining = source.Length;

            while (remaining > 0)
            {
                int blockIndex = destGlobalIndex >> BlockSizeBits;
                int blockOffset = destGlobalIndex & BlockIndexMask;
                int availableInBlock = BlockSize - blockOffset;
                int copyCount = Math.Min(availableInBlock, remaining);

                source.Slice(srcOffset, copyCount).CopyTo(_blocks[blockIndex].AsSpan(blockOffset, copyCount));

                srcOffset += copyCount;
                destGlobalIndex += copyCount;
                remaining -= copyCount;
            }
        }

        /// <summary>
        /// 获取指定块中的有效元素数量
        /// 最后一个块可能不满，其余块都是满的
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private int GetBlockElementCount(int blockIndex)
        {
            if (_count == 0)
                return 0;

            int fullBlocks = _count >> BlockSizeBits;
            int lastBlockUsed = _count & BlockIndexMask;

            // 满块
            if (blockIndex < fullBlocks)
                return BlockSize;

            // 最后一个不完整块（或恰好满的最后一个块）
            if (blockIndex == fullBlocks)
                return lastBlockUsed == 0 ? BlockSize : lastBlockUsed;

            // 超出有效范围的块
            return 0;
        }
    }
}
