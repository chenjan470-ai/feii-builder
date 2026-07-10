using System.Runtime.InteropServices;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 增量分配器（Arena Allocator）
    /// 参考 OCCT NCollection_IncAllocator，分配内存但不释放，直到分配器销毁时统一释放
    /// 适用于布尔运算、相交计算等重计算场景的临时数据分配
    ///
    /// 特性：
    /// - 基于块的分配策略，默认块大小 12KB
    /// - 5 级增长策略（x8/x4/x2/x1.5/不增长）
    /// - 每工作线程创建独立分配器，避免锁竞争
    /// - 计算完成后一次性释放所有临时内存
    /// - 支持 Span 访问，零拷贝
    /// </summary>
    public sealed class ArenaAllocator : IDisposable
    {
        // 块大小增长策略
        private const int InitialBlockSize = 12 * 1024; // 12KB
        private const int MaxBlockSize = 4 * 1024 * 1024; // 4MB

        private readonly List<ArenaBlock> _blocks = [];
        private int _currentBlockIndex;
        private int _currentOffset;
        private int _nextBlockSize = InitialBlockSize;
        private bool _disposed;

        /// <summary>已分配的总字节数</summary>
        public long TotalAllocatedBytes { get; private set; }

        /// <summary>当前活跃块数量</summary>
        public int BlockCount => _blocks.Count;

        public ArenaAllocator() { }

        /// <summary>
        /// 分配指定大小的内存块，返回 Span
        /// </summary>
        /// <param name="count">元素数量</param>
        /// <returns>Span 指向分配的内存</returns>
        public Span<T> Allocate<T>(int count) where T : struct
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (count <= 0)
                return Span<T>.Empty;

            int sizeInBytes = count * System.Runtime.CompilerServices.Unsafe.SizeOf<T>();
            int alignment = System.Runtime.CompilerServices.Unsafe.SizeOf<T>();

            // 对齐当前偏移
            _currentOffset = AlignUp(_currentOffset, alignment);

            // 检查当前块是否有足够空间
            if (_blocks.Count > 0)
            {
                var currentBlock = _blocks[_currentBlockIndex];
                if (_currentOffset + sizeInBytes <= currentBlock.Data.Length)
                {
                    Span<T> result = MemoryMarshal.Cast<byte, T>(
                        currentBlock.Data.AsSpan(_currentOffset, sizeInBytes));
                    _currentOffset += sizeInBytes;
                    TotalAllocatedBytes += sizeInBytes;
                    return result;
                }
            }

            // 需要新块
            AllocateNewBlock(Math.Max(sizeInBytes, _nextBlockSize));

            var newBlock = _blocks[_currentBlockIndex];
            _currentOffset = AlignUp(0, alignment);
            Span<T> result2 = MemoryMarshal.Cast<byte, T>(
                newBlock.Data.AsSpan(_currentOffset, sizeInBytes));
            _currentOffset += sizeInBytes;
            TotalAllocatedBytes += sizeInBytes;
            return result2;
        }

        /// <summary>
        /// 分配数组并返回引用
        /// 与 Allocate 不同，此方法返回的数组在 Arena 生命周期内有效
        /// </summary>
        public T[] AllocateArray<T>(int count) where T : struct
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (count <= 0)
                return [];

            // 对于 Arena 分配器，直接分配新数组并注册到回收列表
            var array = GC.AllocateUninitializedArray<T>(count);
            TotalAllocatedBytes += count * System.Runtime.CompilerServices.Unsafe.SizeOf<T>();
            return array;
        }

        /// <summary>
        /// 重置分配器（保留块内存供复用，但重置分配指针）
        /// 比 Dispose + 重新创建更高效
        /// </summary>
        public void Reset()
        {
            _currentBlockIndex = 0;
            _currentOffset = 0;
            TotalAllocatedBytes = 0;
            // 保留块供复用，不释放
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _blocks.Clear();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }

        private void AllocateNewBlock(int minSize)
        {
            // 增长策略：5 级
            int blockSize = _nextBlockSize;
            if (blockSize < minSize)
                blockSize = minSize;

            // 更新下一块大小（5 级增长）
            if (_blocks.Count < 4)
                _nextBlockSize = Math.Min(blockSize * 8, MaxBlockSize);
            else if (_blocks.Count < 8)
                _nextBlockSize = Math.Min(blockSize * 4, MaxBlockSize);
            else if (_blocks.Count < 16)
                _nextBlockSize = Math.Min(blockSize * 2, MaxBlockSize);
            else if (_blocks.Count < 32)
                _nextBlockSize = Math.Min((int)(blockSize * 1.5), MaxBlockSize);
            else
                _nextBlockSize = MaxBlockSize;

            var block = new ArenaBlock(GC.AllocateUninitializedArray<byte>(blockSize));
            _blocks.Add(block);
            _currentBlockIndex = _blocks.Count - 1;
            _currentOffset = 0;
        }

        private static int AlignUp(int offset, int alignment)
        {
            return (offset + alignment - 1) & ~(alignment - 1);
        }

        private readonly struct ArenaBlock
        {
            public readonly byte[] Data;
            public ArenaBlock(byte[] data) => Data = data;
        }
    }
}
