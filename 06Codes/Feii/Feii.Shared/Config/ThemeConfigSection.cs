using Feii.Shared.Types.DisplayQualities;

namespace Feii.Shared.Config
{
    public static class ThemeConfigSection
    {
        public const string SectionName = "Theme";

        public const string CurrentThemeId = "CurrentThemeId";
        public const string CurrentVariant = "CurrentVariant";
        public const string FontScale = "FontScale";
        public const string FontScalePreset = "FontScalePreset";
        public const string AccentColor = "AccentColor";
        public const string CustomAccentColor = "CustomAccentColor";
        public const string UseSystemAccentColor = "UseSystemAccentColor";
        public const string AnimationEnabled = "AnimationEnabled";
        public const string AnimationDuration = "AnimationDuration";
        public const string TransparencyEnabled = "TransparencyEnabled";
        public const string TransparencyLevel = "TransparencyLevel";
        public const string CompactMode = "CompactMode";
        public const string HighContrastMode = "HighContrastMode";
        public const string ViewportRenderQuality = "ViewportRenderQuality";
        public const string ViewportAntiAliasing = "ViewportAntiAliasing";
        public const string ViewportShowDepthCue = "ViewportShowDepthCue";
        public const string ViewportShowAmbientOcclusion = "ViewportShowAmbientOcclusion";
        public const string ViewportGridStyle = "ViewportGridStyle";
        public const string ViewportBackgroundStyle = "ViewportBackgroundStyle";
        public const string CustomBackgroundGradientStart = "CustomBackgroundGradientStart";
        public const string CustomBackgroundGradientEnd = "CustomBackgroundGradientEnd";
        public const string TitleBarStyle = "TitleBarStyle";
        public const string SidebarStyle = "SidebarStyle";
        public const string ToolbarStyle = "ToolbarStyle";
        public const string StatusBarStyle = "StatusBarStyle";
        public const string CustomColors = "CustomColors";

        // === 显示模式配置 ===

        public const string ActiveDisplayModeName = "ActiveDisplayModeName";
        public const string DisplayShadingMode = "DisplayShadingMode";
        public const string DisplayShowCurveEdges = "DisplayShowCurveEdges";
        public const string DisplayShowMeshWires = "DisplayShowMeshWires";
        public const string DisplayShowLights = "DisplayShowLights";
        public const string DisplayShowClippingPlanes = "DisplayShowClippingPlanes";
        public const string DisplayShowPointClouds = "DisplayShowPointClouds";
        public const string DisplayShowAnnotations = "DisplayShowAnnotations";
        public const string DisplayShowShadowsOnly = "DisplayShowShadowsOnly";
        public const string DisplayShowGroundPlane = "DisplayShowGroundPlane";
        public const string DisplayGroundPlaneHeight = "DisplayGroundPlaneHeight";
        public const string DisplayUseAutoHeight = "DisplayUseAutoHeight";
        public const string DisplayBackgroundColorHex = "DisplayBackgroundColorHex";
        public const string DisplayVisibilityFlags = "DisplayVisibilityFlags";
        public const string DisplayLightingMode = "DisplayLightingMode";
        public const string DisplayAmbientLightHex = "DisplayAmbientLightHex";
        public const string DisplayUseAdvancedGpuLighting = "DisplayUseAdvancedGpuLighting";
        public const string DisplayColorMaterialDisplay = "DisplayColorMaterialDisplay";
        public const string DisplayBackfaceSetting = "DisplayBackfaceSetting";
    }

    public enum ThemeVariantConfig
    {
        Light = 0,
        Dark = 1,
        HighContrast = 2,
        Custom = 3
    }

    /// <summary>
    /// 字号缩放预设（项目唯一权威定义）
    /// 持久化、UI、主题层均使用此枚举，禁止重复定义。
    /// </summary>
    public enum FontScalePreset
    {
        /// <summary>小字号（80%）- 高密度信息显示</summary>
        Small = 0,
        /// <summary>正常字号（100%）- 默认设置</summary>
        Normal = 1,
        /// <summary>大字号（125%）- 视力辅助</summary>
        Large = 2,
        /// <summary>特大字号（150%）- 无障碍访问</summary>
        ExtraLarge = 3
    }

    /// <summary>
    /// 字号缩放预设值映射工具
    /// </summary>
    public static class FontScalePresetValues
    {
        public static double GetValue(FontScalePreset preset) => preset switch
        {
            FontScalePreset.Small => 0.8,
            FontScalePreset.Normal => 1.0,
            FontScalePreset.Large => 1.25,
            FontScalePreset.ExtraLarge => 1.5,
            _ => 1.0
        };

        public static FontScalePreset GetPreset(double scale)
        {
            if (scale <= 0.9) return FontScalePreset.Small;
            if (scale <= 1.1) return FontScalePreset.Normal;
            if (scale <= 1.35) return FontScalePreset.Large;
            return FontScalePreset.ExtraLarge;
        }

        public static string GetDisplayName(FontScalePreset preset) => preset switch
        {
            FontScalePreset.Small => "小",
            FontScalePreset.Normal => "正常",
            FontScalePreset.Large => "大",
            FontScalePreset.ExtraLarge => "特大",
            _ => "正常"
        };
    }

    public enum ViewportRenderQualityConfig
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Ultra = 3
    }

    public enum ViewportGridStyleConfig
    {
        Lines = 0,
        Dots = 1,
        Crosses = 2,
        None = 3
    }

    public enum ViewportBackgroundStyleConfig
    {
        Solid = 0,
        GradientVertical = 1,
        GradientRadial = 2,
        Custom = 3
    }

    public enum TitleBarStyleConfig
    {
        Default = 0,
        Compact = 1,
        Classic = 2,
        Modern = 3
    }

    public enum SidebarStyleConfig
    {
        Default = 0,
        Compact = 1,
        IconsOnly = 2,
        Expanded = 3
    }

    public enum ToolbarStyleConfig
    {
        Default = 0,
        Compact = 1,
        IconsOnly = 2,
        WithLabels = 3
    }

    public enum StatusBarStyleConfig
    {
        Default = 0,
        Compact = 1,
        Detailed = 2,
        Minimal = 3
    }

    public sealed class ThemeUserSettings
    {
        public string CurrentThemeId { get; set; } = "builtin.dark";
        public ThemeVariantConfig CurrentVariant { get; set; } = ThemeVariantConfig.Dark;
        public double FontScale { get; set; } = 1.0;
        public FontScalePreset FontScalePreset { get; set; } = FontScalePreset.Normal;
        public string? AccentColor { get; set; }
        public string? CustomAccentColor { get; set; }
        public bool UseSystemAccentColor { get; set; } = true;
        public bool AnimationEnabled { get; set; } = true;
        public double AnimationDuration { get; set; } = 200.0;
        public bool TransparencyEnabled { get; set; } = true;
        public double TransparencyLevel { get; set; } = 0.8;
#pragma warning disable CA1805 // 显式初始化为默认值，但保留以清晰表达意图
        public bool CompactMode { get; set; }
        public bool HighContrastMode { get; set; }
#pragma warning restore CA1805
        public ViewportRenderQualityConfig ViewportRenderQuality { get; set; } = ViewportRenderQualityConfig.High;
        public AntialiasingMode ViewportAntiAliasing { get; set; } = AntialiasingMode.MSAA4x;
        public bool ViewportShowDepthCue { get; set; } = true;
#pragma warning disable CA1805 // 显式初始化为默认值，但保留以清晰表达意图
        public bool ViewportShowAmbientOcclusion { get; set; }
#pragma warning restore CA1805
        public ViewportGridStyleConfig ViewportGridStyle { get; set; } = ViewportGridStyleConfig.Lines;
        public ViewportBackgroundStyleConfig ViewportBackgroundStyle { get; set; } = ViewportBackgroundStyleConfig.GradientVertical;
        public string? CustomBackgroundGradientStart { get; set; }
        public string? CustomBackgroundGradientEnd { get; set; }
        public TitleBarStyleConfig TitleBarStyle { get; set; } = TitleBarStyleConfig.Modern;
        public SidebarStyleConfig SidebarStyle { get; set; } = SidebarStyleConfig.Default;
        public ToolbarStyleConfig ToolbarStyle { get; set; } = ToolbarStyleConfig.Default;
        public StatusBarStyleConfig StatusBarStyle { get; set; } = StatusBarStyleConfig.Default;

        /// <summary>
        /// 自定义颜色覆盖，键为主题颜色键名（如"Background.Primary"），值为十六进制颜色字符串（如"#3C3C3E"）
        /// </summary>
        public Dictionary<string, string> CustomColors { get; set; } = [];

        public static ThemeUserSettings Default => new();
    }

    /// <summary>
    /// 显示模式着色方式配置
    /// <para>与 Feii.Shared.Types.ShadingMode 枚举值一一对应，用于 JSON 持久化。</para>
    /// </summary>
    public enum DisplayShadingModeConfig
    {
        /// <summary>平滑着色</summary>
        Smooth = 0,

        /// <summary>平面着色</summary>
        Flat = 1,

        /// <summary>着色 + 顶点颜色</summary>
        VertexColor = 2
    }

    /// <summary>
    /// 显示模式配置数据
    /// <para>每个显示模式（线框/着色/渲染/技术制图等）拥有一套独立配置。</para>
    /// <para>对标 Rhino DisplayMode 的参数化配置体系。</para>
    /// </summary>
    public sealed class DisplayModeSettings
    {
        /// <summary>模式名称</summary>
        public string ModeName { get; set; } = "着色模式";

        /// <summary>着色方式</summary>
        public DisplayShadingModeConfig ShadingMode { get; set; } = DisplayShadingModeConfig.Smooth;

        /// <summary>背景样式</summary>
        public ViewportBackgroundStyleConfig BackgroundStyle { get; set; } = ViewportBackgroundStyleConfig.Solid;

        /// <summary>自定义背景色（十六进制）</summary>
        public string? CustomBackgroundHex { get; set; }

        /// <summary>是否显示底平面</summary>
        public bool ShowGroundPlane { get; set; }

        /// <summary>底平面高度</summary>
        public double GroundPlaneHeight { get; set; }

        /// <summary>是否自动高度</summary>
        public bool UseAutoHeight { get; set; } = true;

        /// <summary>可见性位标志</summary>
        public ulong VisibilityFlags { get; set; } = 0x000FFFFFFFFFFFFF;

        /// <summary>是否显示曲面边缘</summary>
        public bool ShowCurveEdges { get; set; } = true;

        /// <summary>是否平坦着色</summary>
        public bool FlatShading { get; set; }

        /// <summary>是否着色顶点颜色</summary>
        public bool ShadeVertexColors { get; set; }

        /// <summary>颜色和材质显示方式（0=全部物件使用自定义材质, 1=使用物件颜色, 2=按图层颜色）</summary>
        public int ColorMaterialDisplay { get; set; }

        /// <summary>背面设置（0=使用正面设置, 1=单色, 2=按正面材质）</summary>
        public int BackfaceSetting { get; set; }

        /// <summary>照明方式（0=默认照明, 1=自定义照明, 2=无照明）</summary>
        public int LightingMode { get; set; }

        /// <summary>环境光颜色（十六进制）</summary>
        public string? AmbientLightHex { get; set; }

        /// <summary>是否使用高级 GPU 照明</summary>
        public bool UseAdvancedGpuLighting { get; set; }

        /// <summary>
        /// Ghosted模式透明度
        /// <para>取值范围 0.1~0.8，默认0.4。值越小越透明。</para>
        /// </summary>
        public double GhostedAlpha { get; set; } = 0.4;

        /// <summary>
        /// X-Ray模式透明度
        /// <para>取值范围 0.1~0.8，默认0.3。比Ghosted更透明以显示内部结构。</para>
        /// </summary>
        public double XRayAlpha { get; set; } = 0.3;

        /// <summary>
        /// 获取默认的显示模式配置集合
        /// <para>包含线框/着色/渲染/技术制图四种模式的默认配置。</para>
        /// </summary>
        /// <returns>模式名称到配置的字典</returns>
        public static Dictionary<string, DisplayModeSettings> CreateDefaults()
        {
            return new Dictionary<string, DisplayModeSettings>
            {
                ["线框模式"] = new()
                {
                    ModeName = "线框模式",
                    ShadingMode = DisplayShadingModeConfig.Smooth,
                    BackgroundStyle = ViewportBackgroundStyleConfig.Solid,
                    ShowCurveEdges = true,
                    ShowGroundPlane = false,
                    LightingMode = 0
                },
                ["着色模式"] = new()
                {
                    ModeName = "着色模式",
                    ShadingMode = DisplayShadingModeConfig.Smooth,
                    BackgroundStyle = ViewportBackgroundStyleConfig.GradientVertical,
                    ShowCurveEdges = true,
                    ShowGroundPlane = false,
                    LightingMode = 0
                },
                ["渲染模式"] = new()
                {
                    ModeName = "渲染模式",
                    ShadingMode = DisplayShadingModeConfig.Smooth,
                    BackgroundStyle = ViewportBackgroundStyleConfig.Solid,
                    ShowCurveEdges = false,
                    ShowGroundPlane = true,
                    UseAutoHeight = true,
                    LightingMode = 1,
                    UseAdvancedGpuLighting = true
                },
                ["技术制图模式"] = new()
                {
                    ModeName = "技术制图模式",
                    ShadingMode = DisplayShadingModeConfig.Smooth,
                    BackgroundStyle = ViewportBackgroundStyleConfig.Solid,
                    ShowCurveEdges = true,
                    ShowGroundPlane = false,
                    LightingMode = 0
                }
            };
        }
    }
}