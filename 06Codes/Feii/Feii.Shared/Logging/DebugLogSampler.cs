using System.Collections.Concurrent;

namespace Feii.Shared.Logging
{
    /// <summary>
    /// 调试日志采样器，控制高频调试日志的输出频率
    /// 采用三级分级采样策略（仅在200帧内生效）：
    /// - 前10帧：每帧输出（密集记录初始化阶段）
    /// - 10-100帧：每10帧输出（过渡阶段）
    /// - 100-200帧：每50帧输出（稳定运行阶段）
    /// - 200帧后：停止输出（防止日志洪泛导致死机）
    /// 
    /// ★ [2026-07-06修复] 添加200帧硬上限，防止日志输出过长导致死机
    /// ★ [2026-07-04增强] 支持分级采样策略，解决用户担心的关键信息跳过问题
    /// ★ [2026-06-28修复] 线程安全：Dictionary→ConcurrentDictionary，int→Interlocked操作
    /// Release版本下所有方法被条件编译移除
    /// </summary>
    public static
#if RELEASE
        class DebugLogSampler  // Release版本保留类定义但内部全部空实现
#else
        class DebugLogSampler
#endif
    {
        /// <summary>分级采样阈值：前N帧密集输出</summary>
        private const int DenseFrameThreshold = 10;

        /// <summary>分级采样阈值：过渡阶段结束帧</summary>
        private const int TransitionFrameThreshold = 100;

        /// <summary>★ [2026-07-06新增] 日志输出硬上限帧数</summary>
        private const int MaxFrameLimit = 200;

        /// <summary>密集阶段采样间隔（每帧）</summary>
        private const int DenseInterval = 1;

        /// <summary>过渡阶段采样间隔（每10帧）</summary>
        private const int TransitionInterval = 10;

        /// <summary>稳定阶段采样间隔（每50帧）</summary>
        private const int StableInterval = 50;

        /// <summary>类别到采样间隔的映射（线程安全）</summary>
        private static readonly ConcurrentDictionary<string, int> _categoryIntervals = [];

        /// <summary>类别到帧计数器的映射（线程安全）</summary>
        private static readonly ConcurrentDictionary<string, int> _categoryCounters = [];

        /// <summary>全局帧计数器（无类别时使用，原子操作）</summary>
        private static int _globalCounter;

        /// <summary>
        /// 设置特定类别的采样间隔
        /// </summary>
        /// <param name="category">日志类别名称，如 LogAreas.Render、LogAreas.GPU</param>
        /// <param name="interval">采样间隔（帧数），必须大于0</param>
#if RELEASE
        public static void SetCategoryInterval(string category, int interval) { }
#else
        public static void SetCategoryInterval(string category, int interval)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(interval, 1);
            _categoryIntervals[category] = interval;
        }
#endif

        /// <summary>
        /// 判断当前帧是否应该输出日志
        /// 无类别时使用全局计数器和分级采样策略
        /// 有类别时使用类别独立计数器和对应间隔
        /// 
        /// ★ [2026-07-06修复] 200帧硬上限：超过200帧后停止输出
        /// ★ [2026-07-04增强] 三级分级采样策略：
        /// - 前10帧（初始化阶段）：每帧输出，捕获启动异常
        /// - 10-100帧（过渡阶段）：每10帧输出，平衡信息量
        /// - 100-200帧（稳定阶段）：每50帧输出，减少日志洪泛
        /// - 200帧后：停止输出
        /// </summary>
        /// <param name="category">可选的日志类别，null时使用全局计数器</param>
        /// <returns>是否应该输出日志</returns>
#if RELEASE
        public static bool ShouldLog(string? category = null) => false;
#else
        public static bool ShouldLog(string? category = null)
        {
            if (category is null)
            {
                // 原子递增并获取当前帧号
                var frameCount = Interlocked.Increment(ref _globalCounter);
                
                // ★ [2026-07-06新增] 200帧硬上限检查
                if (frameCount > MaxFrameLimit)
                {
                    return false; // 超过200帧后停止输出
                }
                
                // 三级分级采样策略
                var interval = frameCount <= DenseFrameThreshold
                    ? DenseInterval          // 前10帧：每帧输出
                    : frameCount <= TransitionFrameThreshold
                        ? TransitionInterval  // 10-100帧：每10帧输出
                        : StableInterval;     // 100-200帧：每50帧输出

                // 检查是否达到采样间隔
                if (frameCount % interval == 0)
                {
                    return true;
                }
                return false;
            }

            // ★ [2026-07-06新增] 类别计数器也受200帧硬上限限制
            // 类别独立计数逻辑
            var customInterval = _categoryIntervals.TryGetValue(category, out var custom)
                ? custom
                : StableInterval; // 类别默认使用稳定阶段间隔

            // 原子AddOrUpdate：递增计数器，达到间隔时重置
            var currentCount = _categoryCounters.AddOrUpdate(
                category,
                _ => 1,                           // 新类别从1开始
                (_, existing) => existing + 1);   // 已有类别递增

            // ★ [2026-07-06新增] 类别计数器超过200也停止输出
            if (currentCount > MaxFrameLimit)
            {
                return false;
            }

            if (currentCount >= customInterval)
            {
                // 重置计数器（设为0）
                _categoryCounters[category] = 0;
                return true;
            }
            return false;
        }
#endif

        /// <summary>
        /// 重置所有计数器（类别计数器和全局计数器）
        /// </summary>
#if RELEASE
        public static void Reset() { }
#else
        public static void Reset()
        {
            _categoryCounters.Clear();
            Interlocked.Exchange(ref _globalCounter, 0);
        }
#endif
    }
}
