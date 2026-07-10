namespace Feii.Shared.Config
{
    public static class AppConfig
    {
        public const string FileName = "app.json";
        public const string SectionName = "App";
        public const string AppName = "AppName";
        public const string Version = "Version";
        public const string Language = "Language";
        public const string Theme = "Theme";
    }

    public static class GeometryConfig
    {
        public const string FileName = "geometry.json";
        public const string SectionName = "Geometry";
        public const string Precision = "Precision";
        public const string Tolerance = "Tolerance";
        public const string AngleTolerance = "AngleTolerance";
    }

    public static class GpuConfig
    {
        public const string FileName = "gpu.json";
        public const string SectionName = "Gpu";
        public const string PreferredBackend = "PreferredBackend";
        public const string EnableValidation = "EnableValidation";
        public const string VSync = "VSync";
    }

    public static class InterfaceConfig
    {
        public const string FileName = "interface.json";
        public const string SectionName = "Interface";
        public const string UiScale = "UiScale";
        public const string FontSize = "FontSize";
        public const string ShowTooltips = "ShowTooltips";
    }

    public static class ViewportConfig
    {
        public const string FileName = "viewport.json";
        public const string SectionName = "Viewport";
        public const string DefaultView = "DefaultView";
    }

    public static class LoggingConfig
    {
        public const string FileName = "logging.json";
        public const string SectionName = "Logging";
        public const string MinLevel = "MinLevel";
        public const string FileEnabled = "FileEnabled";
        public const string ConsoleEnabled = "ConsoleEnabled";
        public const string MaxFileSize = "MaxFileSize";

        /// <summary>调试日志输出目录路径</summary>
        public const string DebugLogDirectory = "DebugLogDirectory";

        /// <summary>调试日志文件名（不含扩展名，默认"02调试日志"）</summary>
        public const string DebugLogFileName = "DebugLogFileName";

        /// <summary>是否启用调试日志输出</summary>
        public const string DebugLogEnabled = "DebugLogEnabled";

        /// <summary>★ [2026-07-10新增] 控制台文档输出目录路径</summary>
        public const string ConsoleDocDirectory = "ConsoleDocDirectory";

        /// <summary>★ [2026-07-10新增] 控制台文档文件名（不含扩展名，默认"01调试控制台信息"）</summary>
        public const string ConsoleDocFileName = "ConsoleDocFileName";

        /// <summary>★ [2026-07-10新增] 是否启用控制台文档输出</summary>
        public const string ConsoleDocEnabled = "ConsoleDocEnabled";
    }

    public static class PerformanceConfig
    {
        public const string FileName = "performance.json";
        public const string SectionName = "Performance";
        public const string MaxThreads = "MaxThreads";
        public const string GpuAcceleration = "GpuAcceleration";
        public const string CacheSize = "CacheSize";
    }

    public static class PluginConfig
    {
        public const string FileName = "plugin.json";
        public const string SectionName = "Plugin";
        public const string AutoLoad = "AutoLoad";
        public const string PluginDirectories = "PluginDirectories";
    }

    public static class DocumentConfig
    {
        public const string FileName = "document.json";
        public const string SectionName = "Document";
        public const string AutoSave = "AutoSave";
        public const string AutoSaveInterval = "AutoSaveInterval";
        public const string BackupCount = "BackupCount";
    }
}
