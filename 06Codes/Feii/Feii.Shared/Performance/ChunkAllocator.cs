using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Feii.Shared.Performance
{
    /// <summary>
    /// 分块内存分配器，参考 Blender BLI_memiter 和 ImGui ImChunkStream 设计
    /// 核心思想：固定大小分块 + 链表连接，避免频繁 GC 分配
    /// 适用于高频临时对象批量分配场景（如几何计算中间结果、渲染命令缓冲）
    /// 
    /// 使用方式：
    ///   var allocator = new ChunkAllocator(4096);
    ///   var span = allocator.Allocate<double>(64);  // 分配64个double
    ///   allocator.Reset();  // 批量释放，保留分块供下次使用
    /// </summary>
    public sealed class ChunkAllocator : IDisposable
    {
        private readonly int _chunkSize;
        private readonly List<Chunk> _chunks = [];
        private int _currentChunkIndex;
        private int _currentOffset;
        private bool _disposed;

        /// <summary>当前已分配的总字节数</summary>
        public long AllocatedBytes
        {
            get
            {
                long total = 0;
                for (int i = 0; i <= _currentChunkIndex && i < _chunks.Count; i++)
                {
                    total += (i < _currentChunkIndex) ? _chunks[i].Used : _currentOffset;
                }
                return total;
            }
        }

        /// <summary>当前分块数量</summary>
        public int ChunkCount => _chunks.Count;

        /// <summary>
        /// 创建分块内存分配器
        /// </summary>
        /// <param name="chunkSize">每个分块的字节大小，默认 4096。应远大于平均元素大小</param>
        public ChunkAllocator(int chunkSize = 4096)
        {
            if (chunkSize <= 0)
                throw new ArgumentOutOfRangeException(nameof(chunkSize), "分块大小必须大于0");

            _chunkSize = chunkSize;
            _chunks.Add(new Chunk(_chunkSize));
            _currentChunkIndex = 0;
            _currentOffset = 0;
        }

        /// <summary>
        /// 分配指定数量元素的内存空间，返回可写入的 Span
        /// 当当前分块空间不足时，自动创建新分块
        /// </summary>
        /// <typeparam name="T">元素类型，必须为非托管类型</typeparam>
        /// <param name="count">元素数量</param>
        /// <returns>可写入的 Span，在 Reset 或 Dispose 前有效</returns>
        public Span<T> Allocate<T>(int count) where T : struct
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (count < 0)
                throw new ArgumentOutOfRangeException(nameof(count), "元素数量不能为负数");
            if (count == 0)
                return [];

            int elementSize = Unsafe.SizeOf<T>();
            int requiredBytes = elementSize * count;

            // 如果单个分配超过分块大小，创建专用大分块
            if (requiredBytes > _chunkSize)
            {
                return AllocateLarge<T>(requiredBytes);
            }

            // 当前分块空间不足，切换到下一个分块
            if (_currentOffset + requiredBytes > _chunkSize)
            {
                MoveToNextChunk();
            }

            var chunk = _chunks[_currentChunkIndex];
            var span = chunk.GetSpan<T>(_currentOffset, count);
            _currentOffset += requiredBytes;
            return span;
        }

        /// <summary>
        /// 分配单个元素并初始化
        /// </summary>
        /// <typeparam name="T">元素类型</typeparam>
        /// <param name="value">初始值</param>
        /// <returns>分配的 Span（单元素）</returns>
        public Span<T> Allocate<T>(in T value) where T : struct
        {
            var span = Allocate<T>(1);
            span[0] = value;
            return span;
        }

        /// <summary>
        /// 从源数据拷贝分配，参考 BLI_memiter 的 alloc_from 语义
        /// </summary>
        /// <typeparam name="T">元素类型</typeparam>
        /// <param name="source">源数据</param>
        /// <returns>分配的 Span，内容与 source 相同</returns>
        public Span<T> AllocateFrom<T>(ReadOnlySpan<T> source) where T : struct
        {
            var span = Allocate<T>(source.Length);
            source.CopyTo(span);
            return span;
        }

        /// <summary>
        /// 重置分配器，保留已分配的分块供下次使用
        /// 参考 BLI_memiter 的 clear 语义：清空但保留内存
        /// </summary>
        public void Reset()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            _currentChunkIndex = 0;
            _currentOffset = 0;
        }

        /// <summary>
        /// 释放所有分块内存
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            foreach (var chunk in _chunks)
            {
                chunk.Dispose();
            }
            _chunks.Clear();
        }

        /// <summary>
        /// 获取已分配数据的分块遍历信息
        /// 参考 BLI_memiter 的迭代器设计，提供分块级别的访问
        /// 返回每个分块的（偏移，已用字节数）元组
        /// </summary>
        public IReadOnlyList<(int ChunkIndex, int UsedBytes)> GetChunkLayout()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            var result = new List<(int, int)>(_chunks.Count);
            for (int i = 0; i < _chunks.Count; i++)
            {
                int used = (i < _currentChunkIndex) ? _chunkSize : _currentOffset;
                if (i == _currentChunkIndex) used = _currentOffset;
                if (used > 0) result.Add((i, used));
            }
            return result;
        }

        /// <summary>
        /// 移动到下一个分块，必要时创建新分块
        /// </summary>
        private void MoveToNextChunk()
        {
            _currentChunkIndex++;
            _currentOffset = 0;

            if (_currentChunkIndex >= _chunks.Count)
            {
                _chunks.Add(new Chunk(_chunkSize));
            }
        }

        /// <summary>
        /// 分配超过分块大小的大块数据，创建专用分块
        /// </summary>
        private Span<T> AllocateLarge<T>(int requiredBytes) where T : struct
        {
            int count = requiredBytes / Unsafe.SizeOf<T>();
            // 在当前分块位置插入大分块
            var largeChunk = new Chunk(requiredBytes);
            _chunks.Insert(_currentChunkIndex, largeChunk);

            // 原当前分块变成下一个
            _currentOffset = requiredBytes;
            return largeChunk.GetSpan<T>(0, count);
        }

        /// <summary>
        /// 内存分块，使用非托管内存避免 GC 压力
        /// </summary>
        private sealed class Chunk(int size) : IDisposable
        {
            private readonly IntPtr _memory = Marshal.AllocHGlobal(size);
            private readonly int _size = size;
            private bool _disposed;

            public int Used { get; private set; }

            /// <summary>
            /// 获取指定偏移处的 Span
            /// </summary>
            public Span<T> GetSpan<T>(int offset, int count) where T : struct
            {
                ObjectDisposedException.ThrowIf(_disposed, this);

                int elementSize = Unsafe.SizeOf<T>();
                int byteCount = elementSize * count;

                if (offset < 0 || offset + byteCount > _size)
                    throw new ArgumentOutOfRangeException(nameof(offset), "偏移超出分块范围");

                unsafe
                {
                    return new Span<T>((byte*)_memory + offset, count);
                }
            }

            /// <summary>
            /// 获取只读 Span
            /// </summary>
            public ReadOnlySpan<T> GetReadOnlySpan<T>(int offset, int count) where T : struct
            {
                return GetSpan<T>(offset, count);
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                Marshal.FreeHGlobal(_memory);
            }
        }
    }
}
