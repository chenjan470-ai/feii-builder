using System.Text.Json.Serialization;

namespace Feii.Shared.Serialization
{
    /// <summary>
    /// 视口状态快照，用于视口状态的持久化序列化
    /// <para>捕获单个视口的完整可序列化状态，包括相机参数、布局配置、显示选项等。</para>
    /// <para>作为 ViewportLayoutManager 与 FeiiDockSerializer 之间的数据传输对象。</para>
    /// </summary>
    public sealed class ViewportStateSnapshot
    {
        /// <summary>视口唯一标识符</summary>
        [JsonPropertyName("viewportId")]
        public Guid ViewportId { get; set; }

        /// <summary>视口视图类型名称（对应 ViewType 枚举的字符串值）</summary>
        [JsonPropertyName("viewType")]
        public string ViewType { get; set; } = "Perspective";

        /// <summary>视口名称</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        // ─── 相机参数 ───

        /// <summary>相机位置 X 坐标</summary>
        [JsonPropertyName("cameraPosX")]
        public double CameraPosX { get; set; }

        /// <summary>相机位置 Y 坐标</summary>
        [JsonPropertyName("cameraPosY")]
        public double CameraPosY { get; set; }

        /// <summary>相机位置 Z 坐标</summary>
        [JsonPropertyName("cameraPosZ")]
        public double CameraPosZ { get; set; }

        /// <summary>相机目标点 X 坐标</summary>
        [JsonPropertyName("cameraTargetX")]
        public double CameraTargetX { get; set; }

        /// <summary>相机目标点 Y 坐标</summary>
        [JsonPropertyName("cameraTargetY")]
        public double CameraTargetY { get; set; }

        /// <summary>相机目标点 Z 坐标</summary>
        [JsonPropertyName("cameraTargetZ")]
        public double CameraTargetZ { get; set; }

        /// <summary>相机上方向 X 分量</summary>
        [JsonPropertyName("cameraUpX")]
        public double CameraUpX { get; set; }

        /// <summary>相机上方向 Y 分量</summary>
        [JsonPropertyName("cameraUpY")]
        public double CameraUpY { get; set; }

        /// <summary>相机上方向 Z 分量</summary>
        [JsonPropertyName("cameraUpZ")]
        public double CameraUpZ { get; set; } = 1.0;

        /// <summary>投影类型名称（Perspective 或 Orthographic）</summary>
        [JsonPropertyName("projection")]
        public string Projection { get; set; } = "Perspective";

        /// <summary>透视投影视场角（度）</summary>
        [JsonPropertyName("fov")]
        public double FieldOfView { get; set; } = 50.0;

        /// <summary>正交投影视口高度</summary>
        [JsonPropertyName("orthoSize")]
        public double OrthoSize { get; set; } = 10.0;

        // ─── 布局参数 ───

        /// <summary>布局模式名称（对应 ViewportLayoutType 枚举的字符串值）</summary>
        [JsonPropertyName("layoutMode")]
        public string LayoutMode { get; set; } = "Single";

        /// <summary>活动视口索引</summary>
        [JsonPropertyName("activeViewportIndex")]
        public int ActiveViewportIndex { get; set; }

        /// <summary>视口在布局中的边界 X</summary>
        [JsonPropertyName("boundsX")]
        public double BoundsX { get; set; }

        /// <summary>视口在布局中的边界 Y</summary>
        [JsonPropertyName("boundsY")]
        public double BoundsY { get; set; }

        /// <summary>视口在布局中的边界宽度</summary>
        [JsonPropertyName("boundsWidth")]
        public double BoundsWidth { get; set; } = 1.0;

        /// <summary>视口在布局中的边界高度</summary>
        [JsonPropertyName("boundsHeight")]
        public double BoundsHeight { get; set; } = 1.0;

        // ─── 显示选项 ───

        /// <summary>是否显示栅格</summary>
        [JsonPropertyName("showGrid")]
        public bool ShowGrid { get; set; } = true;

        /// <summary>是否显示坐标轴</summary>
        [JsonPropertyName("showAxes")]
        public bool ShowAxes { get; set; } = true;

        /// <summary>是否显示世界坐标轴</summary>
        [JsonPropertyName("showWorldAxes")]
        public bool ShowWorldAxes { get; set; } = true;

        /// <summary>背景颜色 ARGB 值</summary>
        [JsonPropertyName("backgroundColorArgb")]
        public uint BackgroundColorArgb { get; set; } = 0xFF2D2D2D;

        // ─── CPlane 设置 ───

        /// <summary>构造平面原点 X</summary>
        [JsonPropertyName("cplaneOriginX")]
        public double CPlaneOriginX { get; set; }

        /// <summary>构造平面原点 Y</summary>
        [JsonPropertyName("cplaneOriginY")]
        public double CPlaneOriginY { get; set; }

        /// <summary>构造平面原点 Z</summary>
        [JsonPropertyName("cplaneOriginZ")]
        public double CPlaneOriginZ { get; set; }

        /// <summary>构造平面法线 X</summary>
        [JsonPropertyName("cplaneNormalX")]
        public double CPlaneNormalX { get; set; }

        /// <summary>构造平面法线 Y</summary>
        [JsonPropertyName("cplaneNormalY")]
        public double CPlaneNormalY { get; set; }

        /// <summary>构造平面法线 Z</summary>
        [JsonPropertyName("cplaneNormalZ")]
        public double CPlaneNormalZ { get; set; } = 1.0;

        /// <summary>是否使用自定义构造平面</summary>
        [JsonPropertyName("useCustomCPlane")]
        public bool UseCustomCPlane { get; set; }

        /// <summary>显示模式名称（对应 ViewportDisplayMode 枚举的字符串值）</summary>
        [JsonPropertyName("displayMode")]
        public string DisplayMode { get; set; } = "Shaded";
    }

    /// <summary>
    /// 视口布局持久化数据
    /// <para>包含布局级别状态和各视口的完整快照。</para>
    /// <para>作为 FeiiDockSerializer 中停靠布局数据的视口状态扩展。</para>
    /// </summary>
    public sealed class ViewportLayoutSnapshot
    {
        /// <summary>布局类型名称（对应 ViewportLayoutType 枚举的字符串值）</summary>
        [JsonPropertyName("layoutType")]
        public string LayoutType { get; set; } = "Single";

        /// <summary>活动视口索引</summary>
        [JsonPropertyName("activeViewportIndex")]
        public int ActiveViewportIndex { get; set; }

        /// <summary>是否启用底部标签栏</summary>
        [JsonPropertyName("bottomBarEnabled")]
        public bool BottomBarEnabled { get; set; }

        /// <summary>各视口的状态快照列表</summary>
        [JsonPropertyName("viewports")]
        public List<ViewportStateSnapshot> Viewports { get; set; } = [];
    }
}
