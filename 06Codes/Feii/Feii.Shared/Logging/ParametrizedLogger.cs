using System.Runtime.CompilerServices;

namespace Feii.Shared.Logging
{
    /// <summary>
    /// 日志区域定义，用于结构化分类日志
    /// 参考 Avalonia LogArea 设计，比 categoryName 字符串更结构化
    /// </summary>
    public static class LogAreas
    {
        /// <summary>核心几何模块</summary>
        public const string Geometry = "Geometry";
        /// <summary>渲染管线</summary>
        public const string Render = "Render";
        /// <summary>UI 框架</summary>
        public const string UI = "UI";
        /// <summary>文件交换</summary>
        public const string Exchange = "Exchange";
        /// <summary>项目管理</summary>
        public const string Project = "Project";
        /// <summary>GPU 计算</summary>
        public const string GPU = "GPU";
        /// <summary>命令系统</summary>
        public const string Command = "Command";
        /// <summary>事件总线</summary>
        public const string EventBus = "EventBus";
        /// <summary>插件系统</summary>
        public const string Plugin = "Plugin";
        /// <summary>AI 桥接</summary>
        public const string AI = "AI";
        /// <summary>配置系统</summary>
        public const string Config = "Config";
        /// <summary>缓存系统</summary>
        public const string Cache = "Cache";
        /// <summary>平台抽象</summary>
        public const string Platform = "Platform";
        /// <summary>性能监控</summary>
        public const string Performance = "Performance";
    }

    /// <summary>
    /// 日志接收器接口，参考 Avalonia ILogSink
    /// 实现此接口以自定义日志输出目标
    /// </summary>
    public interface ILogSink
    {
        /// <summary>
        /// 检查指定级别和区域的日志是否启用
        /// </summary>
        bool IsEnabled(LogLevel level, string area);

        /// <summary>
        /// 输出日志
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="area">日志区域</param>
        /// <param name="message">日志消息</param>
        /// <param name="args">格式化参数</param>
        void Log(LogLevel level, string area, string message, params object[] args);
    }

    /// <summary>
    /// 参数化日志器，参考 Avalonia ParametrizedLogger 设计
    /// readonly record struct 确保零堆分配，TryGet 模式实现零开销日志
    /// 
    /// 使用方式：
    ///   if (ParametrizedLogger.TryGet(LogLevel.Debug, LogAreas.Geometry, out var logger))
    ///       logger.Log("计算顶点数量: {0}", vertexCount);
    /// 
    /// 当日志级别未启用时，TryGet 返回 false，连参数都不会被求值
    /// </summary>
    public readonly record struct ParametrizedLogger
    {
        private readonly ILogSink? _sink;
        private readonly LogLevel _level;
        private readonly string _area;

        /// <summary>
        /// 创建参数化日志器
        /// </summary>
        public ParametrizedLogger(ILogSink sink, LogLevel level, string area)
        {
            _sink = sink;
            _level = level;
            _area = area;
        }

        /// <summary>
        /// 记录日志（0个参数，避免 params 数组分配）
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log(string message)
        {
            _sink?.Log(_level, _area, message);
        }

        /// <summary>
        /// 记录日志（1个参数，避免 object 装箱）
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log<T0>(string message, T0 arg0)
            where T0 : notnull
        {
            _sink?.Log(_level, _area, message, arg0);
        }

        /// <summary>
        /// 记录日志（2个参数）
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log<T0, T1>(string message, T0 arg0, T1 arg1)
            where T0 : notnull
            where T1 : notnull
        {
            _sink?.Log(_level, _area, message, arg0, arg1);
        }

        /// <summary>
        /// 记录日志（3个参数）
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log<T0, T1, T2>(string message, T0 arg0, T1 arg1, T2 arg2)
            where T0 : notnull
            where T1 : notnull
            where T2 : notnull
        {
            _sink?.Log(_level, _area, message, arg0, arg1, arg2);
        }

        /// <summary>
        /// 记录日志（任意数量参数，回退到 params object[]）
        /// </summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Log(string message, params object[] args)
        {
            _sink?.Log(_level, _area, message, args);
        }
    }

    /// <summary>
    /// 参数化日志器静态入口，提供 TryGet 模式
    /// 参考 Avalonia Logger.TryGet 设计
    /// </summary>
    public static class ParametrizedLog
    {
        private static ILogSink? _sink;
        private static LogLevel _minimumLevel = LogLevel.Debug;

        /// <summary>
        /// 全局日志接收器，设置后所有 ParametrizedLogger 实例将写入此接收器
        /// </summary>
        public static ILogSink? Sink
        {
            get => _sink;
            set => _sink = value;
        }

        /// <summary>
        /// 全局最低日志级别
        /// </summary>
        public static LogLevel MinimumLevel
        {
            get => _minimumLevel;
            set => _minimumLevel = value;
        }

        /// <summary>
        /// 检查指定级别和区域的日志是否启用
        /// </summary>
        public static bool IsEnabled(LogLevel level, string area)
        {
            if (level < _minimumLevel) return false;
            return _sink?.IsEnabled(level, area) == true;
        }

        /// <summary>
        /// TryGet 模式：如果日志级别启用，返回 ParametrizedLogger；否则返回 false
        /// 这是零开销日志的核心——当级别未启用时，调用方的参数不会被求值
        /// </summary>
        /// <param name="level">日志级别</param>
        /// <param name="area">日志区域</param>
        /// <param name="logger">输出的参数化日志器</param>
        /// <returns>是否启用</returns>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool TryGet(LogLevel level, string area, out ParametrizedLogger logger)
        {
            if (IsEnabled(level, area))
            {
                logger = new ParametrizedLogger(_sink!, level, area);
                return true;
            }

            logger = default;
            return false;
        }
    }
}
