using System.Diagnostics;

namespace Feii.Shared.Performance
{
    /// <summary>
    /// 性能计数器，记录操作的调用次数和累计耗时
    /// 参考 .NET PerformanceCounter 和 Blender 性能分析器的设计思想
    /// </summary>
    public sealed class PerformanceCounter
    {
        private readonly string _name;
        private long _callCount;
        private double _totalMilliseconds;
        private double _minMilliseconds = double.MaxValue;
        private double _maxMilliseconds;
        private readonly object _lock = new();

        /// <summary>计数器名称</summary>
        public string Name => _name;

        /// <summary>调用次数</summary>
        public long CallCount => Volatile.Read(ref _callCount);

        /// <summary>累计耗时（毫秒）</summary>
        public double TotalMilliseconds => Volatile.Read(ref _totalMilliseconds);

        /// <summary>最小单次耗时（毫秒）</summary>
        public double MinMilliseconds => Volatile.Read(ref _minMilliseconds);

        /// <summary>最大单次耗时（毫秒）</summary>
        public double MaxMilliseconds => Volatile.Read(ref _maxMilliseconds);

        /// <summary>平均耗时（毫秒）</summary>
        public double AverageMilliseconds
        {
            get
            {
                var count = Volatile.Read(ref _callCount);
                return count > 0 ? Volatile.Read(ref _totalMilliseconds) / count : 0;
            }
        }

        public PerformanceCounter(string name)
        {
            ArgumentNullException.ThrowIfNull(name);
            _name = name;
        }

        /// <summary>
        /// 记录一次操作耗时
        /// </summary>
        /// <param name="elapsedMilliseconds">耗时（毫秒）</param>
        public void Record(double elapsedMilliseconds)
        {
            lock (_lock)
            {
                _callCount++;
                _totalMilliseconds += elapsedMilliseconds;
                if (elapsedMilliseconds < _minMilliseconds) _minMilliseconds = elapsedMilliseconds;
                if (elapsedMilliseconds > _maxMilliseconds) _maxMilliseconds = elapsedMilliseconds;
            }
        }

        /// <summary>
        /// 重置计数器
        /// </summary>
        public void Reset()
        {
            lock (_lock)
            {
                _callCount = 0;
                _totalMilliseconds = 0;
                _minMilliseconds = double.MaxValue;
                _maxMilliseconds = 0;
            }
        }

        public override string ToString()
        {
            return $"[{_name}] Calls={CallCount}, Avg={AverageMilliseconds:F3}ms, Total={TotalMilliseconds:F1}ms, Min={MinMilliseconds:F3}ms, Max={MaxMilliseconds:F3}ms";
        }
    }

    /// <summary>
    /// 性能采样器，使用 Stopwatch 精确测量代码块耗时
    /// 配合 using 模式使用：using (sampler.Measure()) { ... }
    /// </summary>
    public sealed class PerformanceSampler
    {
        private readonly PerformanceCounter _counter;
        private readonly Stopwatch _stopwatch = new();

        public PerformanceSampler(PerformanceCounter counter)
        {
            ArgumentNullException.ThrowIfNull(counter);
            _counter = counter;
        }

        /// <summary>
        /// 开始计时，返回测量令牌（Dispose 时自动记录耗时）
        /// </summary>
        public MeasurementToken Measure()
        {
            _stopwatch.Restart();
            return new MeasurementToken(this);
        }

        internal void StopAndRecord()
        {
            _stopwatch.Stop();
            _counter.Record(_stopwatch.Elapsed.TotalMilliseconds);
        }

        /// <summary>
        /// 测量令牌，Dispose 时自动停止计时并记录
        /// </summary>
        public readonly struct MeasurementToken(PerformanceSampler sampler) : IDisposable
        {
            private readonly PerformanceSampler _sampler = sampler;

            public void Dispose()
            {
                _sampler?.StopAndRecord();
            }
        }
    }

    /// <summary>
    /// 性能分析器，管理多个命名计数器，提供全局性能监控入口
    /// </summary>
    public sealed class PerformanceProfiler
    {
        private readonly ConcurrentDictionary<string, PerformanceCounter> _counters = new();

        /// <summary>获取或创建指定名称的计数器</summary>
        public PerformanceCounter GetCounter(string name)
        {
            return _counters.GetOrAdd(name, n => new PerformanceCounter(n));
        }

        /// <summary>获取所有计数器</summary>
        public IReadOnlyDictionary<string, PerformanceCounter> GetAllCounters()
        {
            return new Dictionary<string, PerformanceCounter>(_counters);
        }

        /// <summary>
        /// 为指定计数器创建采样器
        /// </summary>
        public PerformanceSampler CreateSampler(string counterName)
        {
            return new PerformanceSampler(GetCounter(counterName));
        }

        /// <summary>
        /// 重置所有计数器
        /// </summary>
        public void ResetAll()
        {
            foreach (var counter in _counters.Values)
            {
                counter.Reset();
            }
        }

        /// <summary>
        /// 生成性能报告摘要
        /// </summary>
        public string GenerateReport()
        {
            var counters = _counters.Values
                .OrderByDescending(c => c.TotalMilliseconds)
                .ToList();

            if (counters.Count == 0)
                return "无性能数据";

            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== 性能分析报告 ===");
            foreach (var counter in counters)
            {
                sb.AppendLine(counter.ToString());
            }
            return sb.ToString();
        }
    }
}
