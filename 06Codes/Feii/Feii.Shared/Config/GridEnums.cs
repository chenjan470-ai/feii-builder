namespace Feii.Shared.Config
{
    /// <summary>
    /// 格栅渲染模式枚举
    /// </summary>
    public enum GridRenderMode
    {
        /// <summary>自动选择（GPU 可用→3D，否则→2D/点阵）</summary>
        Auto = 0,

        /// <summary>强制 3D GPU 路径</summary>
        Gpu3D = 1,

        /// <summary>强制 2D CPU 路径</summary>
        Cpu2D = 2,

        /// <summary>强制点阵降级</summary>
        Points = 3
    }

    /// <summary>
    /// 格栅抗锯齿模式枚举
    /// </summary>
    public enum GridAntialiasingMode
    {
        /// <summary>无抗锯齿</summary>
        None = 0,

        /// <summary>SDF 软边缘（2D CPU 路径）</summary>
        Sdf = 1,

        /// <summary>Shader-based fade（3D GPU 路径）</summary>
        ShaderFade = 2,

        /// <summary>MSAA（依赖 GPU 支持）</summary>
        Msaa = 3
    }

    /// <summary>
    /// 格栅平面可见性标志（位标志枚举，支持多平面组合）
    /// </summary>
    [Flags]
    public enum GridPlaneVisibility
    {
        /// <summary>无平面</summary>
        None = 0,

        /// <summary>XY 平面（地板）</summary>
        XY = 1,

        /// <summary>XZ 平面（前墙）</summary>
        XZ = 2,

        /// <summary>YZ 平面（侧墙）</summary>
        YZ = 4,

        /// <summary>全部三平面</summary>
        All = XY | XZ | YZ
    }

    /// <summary>
    /// 负方向坐标轴样式枚举
    /// </summary>
    public enum NegativeAxisStyle
    {
        /// <summary>淡出（半透明，默认）</summary>
        Faded = 0,

        /// <summary>虚线</summary>
        Dashed = 1,

        /// <summary>隐藏</summary>
        Hidden = 2
    }

    /// <summary>
    /// 导航指示器位置枚举
    /// </summary>
    public enum NavGizmoPosition
    {
        /// <summary>左下角（Blender 风格）</summary>
        BottomLeft = 0,

        /// <summary>右下角（默认，兼顾Blender/Rhino习惯）</summary>
        BottomRight = 1,

        /// <summary>左上角</summary>
        TopLeft = 2,

        /// <summary>右上角</summary>
        TopRight = 3
    }

    /// <summary>
    /// 导航指示器风格枚举
    /// </summary>
    public enum NavGizmoStyle
    {
        /// <summary>Blender 风格（三轴 + 球体）</summary>
        Blender = 0,

        /// <summary>Godot 风格（三轴 + 圆环）</summary>
        Godot = 1,

        /// <summary>简洁风格（仅三轴）</summary>
        Simple = 2
    }

    /// <summary>
    /// 导航指示器质量级别枚举
    /// </summary>
    public enum NavGizmoQuality
    {
        /// <summary>自动（根据 GPU 能力选择）</summary>
        Auto = 0,

        /// <summary>低质量（减少几何细节）</summary>
        Low = 1,

        /// <summary>高质量（完整几何细节）</summary>
        High = 2
    }

    // ★ [F6-5整合] NavGizmoAxis 已在 Feii.Render.Workspaces.Navigation 中定义，
    // 此处删除重复枚举，统一使用 Feii.Render 版本（含 NavGizmoHitType/NavGizmoFace 完整配套）

    /// <summary>
    /// 格栅渲染级别（降级链）
    /// </summary>
    public enum GridRenderLevel
    {
        /// <summary>Level 1: GPU 3D 路径</summary>
        Gpu3D = 0,

        /// <summary>Level 2: 2D CPU 路径</summary>
        Cpu2D = 1,

        /// <summary>Level 3: 点阵格栅</summary>
        Points = 2,

        /// <summary>Level 4: 无格栅（仅坐标轴）</summary>
        None = 3
    }
}
