namespace Feii.Shared.Logging
{
    /// <summary>
    /// ILogger 扩展方法，提供采样式调试日志、事件日志等高级日志能力
    /// 
    /// ★ [2026-07-04增强] 双轨制日志系统：
    /// - LogEvent：关键事件日志，始终输出，不受采样限制（如创建物体、执行命令）
    /// - LogDebugSampled：周期状态日志，分级采样输出（如FPS统计、渲染状态）
    /// </summary>
    public static class LoggerExtensions
    {
        /// <summary>
        /// 事件日志：关键事件始终输出，不受采样限制
        /// 用于记录用户操作、对象生命周期、重要状态变化等关键信息
        /// 
        /// ★ [2026-07-04新增] 解决分级采样可能错过关键信息的问题
        /// 适用场景：
        /// - 对象创建/删除（如 Part/Geometry 创建）
        /// - 命令执行（如 TransformCommand/AreaSplitCommand）
        /// - 窗口/视图切换（如 最大化/最小化/视口切换）
        /// - 服务启动/停止（如 渲染器初始化/GPU降级）
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="message">事件消息</param>
        public static void LogEvent(this ILogger logger, string message)
        {
#if !RELEASE
            logger.LogDebug($"[Event] {message}");
#endif
        }

        /// <summary>
        /// 操作事件日志：记录用户操作，始终输出
        /// 在LogEvent基础上添加[Operation]标签，便于过滤
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="operationName">操作名称（如"创建物体"、"切换视图"）</param>
        /// <param name="details">操作详情</param>
        public static void LogEventOperation(this ILogger logger, string operationName, string? details = null)
        {
#if !RELEASE
            var message = details is null
                ? $"[Operation] {operationName}"
                : $"[Operation] {operationName} - {details}";
            logger.LogDebug(message);
#endif
        }

        /// <summary>
        /// 状态变化事件日志：记录重要状态切换，始终输出
        /// 在LogEvent基础上添加[StateChange]标签，便于过滤
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="stateName">状态名称（如"窗口最大化"、"GPU降级"）</param>
        /// <param name="oldState">旧状态</param>
        /// <param name="newState">新状态</param>
        public static void LogEventStateChange(this ILogger logger, string stateName, string oldState, string newState)
        {
#if !RELEASE
            logger.LogDebug($"[StateChange] {stateName}: {oldState} → {newState}");
#endif
        }

        /// <summary>
        /// 采样式调试日志：仅当 DebugLogSampler.ShouldLog() 返回 true 时才输出
        /// 适用于渲染循环等高频场景的周期性状态，避免日志洪泛
        /// 
        /// ★ [2026-07-04增强] 三级分级采样（前10帧每帧，10-100每10帧，100+每50帧）
        /// ★ [2026-06-28新增] 支持类别独立采样计数
        /// </summary>
        /// <param name="logger">日志记录器</param>
        /// <param name="message">日志消息</param>
        /// <param name="category">可选的日志类别，用于独立采样计数</param>
        public static void LogDebugSampled(this ILogger logger, string message, string? category = null)
        {
#if !RELEASE
            if (DebugLogSampler.ShouldLog(category))
            {
                logger.LogDebug(message);
            }
#endif
        }
    }
}
