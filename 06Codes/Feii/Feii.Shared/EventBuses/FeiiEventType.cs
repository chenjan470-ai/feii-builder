namespace Feii.Shared.EventBuses
{
    /// <summary>
    /// Feii 事件类型枚举，按模块分区定义事件类型
    /// 参考 Bamboo EventSystem 的 EEventType 枚举驱动路由设计
    /// </summary>
    public enum FeiiEventType
    {
        /// <summary>未知事件</summary>
        Unknown = 0,

        // ---- 应用层事件 (100-199) ----
        /// <summary>应用启动完成</summary>
        AppStarted = 100,
        /// <summary>应用正在关闭</summary>
        AppClosing = 101,
        /// <summary>活动命令变更</summary>
        ActiveCommandChanged = 110,

        // ---- 项目层事件 (200-299) ----
        /// <summary>项目已打开</summary>
        ProjectOpened = 200,
        /// <summary>项目已关闭</summary>
        ProjectClosed = 201,
        /// <summary>场景已变更</summary>
        SceneChanged = 210,
        /// <summary>Part 已添加</summary>
        PartAdded = 220,
        /// <summary>Part 已删除</summary>
        PartRemoved = 221,
        /// <summary>Part 属性已修改</summary>
        PartModified = 222,

        // ---- 核心层事件 (300-399) ----
        /// <summary>几何对象已变更</summary>
        GeometryChanged = 300,
        /// <summary>选集已变更</summary>
        SelectionChanged = 310,

        // ---- 渲染层事件 (400-499) ----
        /// <summary>视口需要重绘</summary>
        ViewportRedrawRequested = 400,
        /// <summary>渲染设置已变更</summary>
        RenderSettingsChanged = 410,

        // ---- UI 层事件 (500-599) ----
        /// <summary>主题已变更</summary>
        ThemeChanged = 500,
        /// <summary>DPI 缩放已变更</summary>
        DpiChanged = 510,

        // ---- 交换层事件 (600-699) ----
        /// <summary>文件导入完成</summary>
        FileImportCompleted = 600,
        /// <summary>文件导出完成</summary>
        FileExportCompleted = 601,

        // ---- 支撑层事件 (700-799) ----
        /// <summary>插件已加载</summary>
        PluginLoaded = 700,
        /// <summary>撤销重做栈已变更</summary>
        UndoRedoStackChanged = 710,

        // ---- AI 层事件 (800-899) ----
        /// <summary>AI 推理完成</summary>
        AiInferenceCompleted = 800,
    }
}
