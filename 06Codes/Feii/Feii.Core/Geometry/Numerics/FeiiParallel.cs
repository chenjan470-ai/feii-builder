namespace Feii.Core.Geometry.Numerics
{
    /// <summary>
    /// Feii 并行计算框架
    /// 参考 OCCT OSD_Parallel + geometry4Sharp gParallel
    /// 封装 Parallel.For + 块大小控制 + 线程本地状态 + SpinLock
    ///
    /// 特性：
    /// - BlockStartEnd：将索引范围分块并行处理
    /// - 线程本地上下文：预分配每线程独立状态数组，无锁访问
    /// - SpinLock：短临界区使用自旋锁替代 Monitor
    /// - 自动块大小计算：根据元素数量和处理器核心数自动选择
    /// </summary>
    public static class FeiiParallel
    {
        private static readonly int ProcessorCount = Environment.ProcessorCount;

        /// <summary>
        /// 计算合理的块大小
        /// 确保每个线程至少处理一个块，避免过小的块导致调度开销
        /// </summary>
        public static int ComputeBlockSize(int totalCount, int minItemsPerBlock = 64)
        {
            if (totalCount <= 0) return 1;
            int blockCount = ProcessorCount * 4; // 4倍核心数的块
            int blockSize = Math.Max(minItemsPerBlock, (totalCount + blockCount - 1) / blockCount);
            return blockSize;
        }

        /// <summary>
        /// 分块并行处理
        /// 参考 geometry4Sharp gParallel.BlockStartEnd
        /// 将 [0, totalCount) 范围分为多个块，每个块调用 action(start, end)
        /// </summary>
        /// <param name="totalCount">总元素数量</param>
        /// <param name="action">处理函数，参数为 [start, end) 范围</param>
        /// <param name="blockSize">块大小，0 表示自动计算</param>
        public static void BlockStartEnd(int totalCount, Action<int, int> action, int blockSize = 0)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (totalCount <= 0) return;

            if (blockSize <= 0)
                blockSize = ComputeBlockSize(totalCount);

            if (totalCount <= blockSize || ProcessorCount <= 1)
            {
                // 串行处理
                action(0, totalCount);
                return;
            }

            Parallel.For(0, (totalCount + blockSize - 1) / blockSize, i =>
            {
                int start = i * blockSize;
                int end = Math.Min(start + blockSize, totalCount);
                action(start, end);
            });
        }

        /// <summary>
        /// 带线程本地状态的分块并行处理
        /// 参考 OCCT ContextFunctor2 模式
        /// 预分配每线程独立上下文数组，按线程索引分配，无锁
        /// </summary>
        /// <typeparam name="TLocal">线程本地状态类型</typeparam>
        /// <param name="totalCount">总元素数量</param>
        /// <param name="localInit">线程本地状态初始化函数</param>
        /// <param name="body">处理函数，参数为 (start, end, localState)</param>
        /// <param name="localFinally">线程本地状态清理函数</param>
        /// <param name="blockSize">块大小，0 表示自动计算</param>
        public static void BlockStartEndWithLocal<TLocal>(
            int totalCount,
            Func<TLocal> localInit,
            Action<int, int, TLocal> body,
            Action<TLocal>? localFinally = null,
            int blockSize = 0)
        {
            ArgumentNullException.ThrowIfNull(localInit);
            ArgumentNullException.ThrowIfNull(body);
            if (totalCount <= 0) return;

            if (blockSize <= 0)
                blockSize = ComputeBlockSize(totalCount);

            if (totalCount <= blockSize || ProcessorCount <= 1)
            {
                var local = localInit();
                body(0, totalCount, local);
                localFinally?.Invoke(local);
                return;
            }

            int blockCount = (totalCount + blockSize - 1) / blockSize;

            Parallel.For(0, blockCount,
                () => localInit(),
                (i, loopState, local) =>
                {
                    int start = i * blockSize;
                    int end = Math.Min(start + blockSize, totalCount);
                    body(start, end, local);
                    return local;
                },
                local =>
                {
                    localFinally?.Invoke(local);
                });
        }

        /// <summary>
        /// 逐元素并行处理
        /// 对每个元素调用 action(index)
        /// </summary>
        public static void ForEach(int totalCount, Action<int> action, int blockSize = 0)
        {
            ArgumentNullException.ThrowIfNull(action);
            if (totalCount <= 0) return;

            if (blockSize <= 0)
                blockSize = ComputeBlockSize(totalCount);

            if (totalCount <= blockSize || ProcessorCount <= 1)
            {
                for (int i = 0; i < totalCount; i++)
                    action(i);
                return;
            }

            Parallel.For(0, totalCount, new ParallelOptions { MaxDegreeOfParallelism = ProcessorCount }, action);
        }

        /// <summary>
        /// 逐元素并行处理（带线程本地状态）
        /// </summary>
        public static void ForEachWithLocal<TLocal>(
            int totalCount,
            Func<TLocal> localInit,
            Action<int, TLocal> body,
            Action<TLocal>? localFinally = null)
        {
            ArgumentNullException.ThrowIfNull(localInit);
            ArgumentNullException.ThrowIfNull(body);
            if (totalCount <= 0) return;

            if (ProcessorCount <= 1)
            {
                var local = localInit();
                for (int i = 0; i < totalCount; i++)
                    body(i, local);
                localFinally?.Invoke(local);
                return;
            }

            Parallel.For(0, totalCount,
                () => localInit(),
                (i, loopState, local) =>
                {
                    body(i, local);
                    return local;
                },
                local =>
                {
                    localFinally?.Invoke(local);
                });
        }

        /// <summary>
        /// 生产者-消费者模式
        /// 参考 geometry4Sharp ParallelStream
        /// 生产者生成数据，消费者并行处理
        /// </summary>
        /// <typeparam name="T">数据项类型</typeparam>
        /// <param name="producer">生产者函数，通过 yield return 产生数据</param>
        /// <param name="consumer">消费者函数，处理每个数据项</param>
        /// <param name="maxDegreeOfParallelism">最大并行度</param>
        public static void ProducerConsumer<T>(
            Func<IEnumerable<T>> producer,
            Action<T> consumer,
            int maxDegreeOfParallelism = 0)
        {
            ArgumentNullException.ThrowIfNull(producer);
            ArgumentNullException.ThrowIfNull(consumer);

            if (maxDegreeOfParallelism <= 0)
                maxDegreeOfParallelism = ProcessorCount;

            var items = producer();
            Parallel.ForEach(items,
                new ParallelOptions { MaxDegreeOfParallelism = maxDegreeOfParallelism },
                consumer);
        }

        /// <summary>
        /// 使用 SpinLock 保护短临界区
        /// 替代 lock/Monitor，适用于持有时间极短的锁
        /// </summary>
        public static void WithSpinLock(ref SpinLock spinLock, Action action)
        {
            ArgumentNullException.ThrowIfNull(action);
            bool lockTaken = false;
            try
            {
                spinLock.Enter(ref lockTaken);
                action();
            }
            finally
            {
                if (lockTaken)
                    spinLock.Exit();
            }
        }
    }
}
