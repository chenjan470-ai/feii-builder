namespace Feii.Shared.Config
{
    /// <summary>
    /// 线宽模式
    /// <para>区分屏幕空间线宽（像素单位）和世界空间线宽（毫米单位）。</para>
    /// <para>屏幕空间线宽：随距离变化（透视投影），恒定像素大小。</para>
    /// <para>世界空间线宽：恒定世界单位，不随距离变化（如 CAD 标注线）。</para>
    /// <para>★ [2026-07-03迁移] 从 Feii.Render.Contexts 迁移至 Feii.Shared.Config，</para>
    /// <para>避免 Feii.Project → Feii.Render 反向依赖，使 Linetype 可引用此枚举。</para>
    /// </summary>
    public enum ThicknessMode
    {
        /// <summary>屏幕空间线宽（像素单位，默认）</summary>
        ScreenSpace = 0,

        /// <summary>世界空间线宽（毫米单位，恒定世界单位）</summary>
        WorldSpace = 1
    }

    /// <summary>
    /// 线端点样式
    /// <para>参照 Rhino LineCapStyle 和 AutoCAD 线型端点样式。</para>
    /// <para>Butt（平头）：无延伸，端点截断。</para>
    /// <para>Round（圆头）：端点添加半圆扇形。</para>
    /// <para>Square（方头）：端点延伸半个线宽的矩形。</para>
    /// <para>★ [2026-07-03迁移] 从 Feii.Render.Contexts 迁移至 Feii.Shared.Config。</para>
    /// </summary>
    public enum LineCapStyle
    {
        /// <summary>平头（默认）：端点截断，无额外几何</summary>
        Butt = 0,

        /// <summary>圆头：端点添加半圆扇形（需要额外顶点）</summary>
        Round = 1,

        /// <summary>方头：端点延伸半个线宽（需要额外顶点）</summary>
        Square = 2
    }

    /// <summary>
    /// 线连接样式
    /// <para>参照 Rhino LineJoinStyle 和 AutoCAD 线型连接样式。</para>
    /// <para>Miter（尖角）：延伸尖角，可能产生尖刺（MiterLimit 限制）。</para>
    /// <para>Round（圆角）：连接点添加扇形填充。</para>
    /// <para>Bevel（斜角）：连接点添加三角形填充。</para>
    /// <para>注：Join 样式需要处理连续线段（Polyline），当前架构假设独立线段。</para>
    /// <para>★ [2026-07-03迁移] 从 Feii.Render.Contexts 迁移至 Feii.Shared.Config。</para>
    /// </summary>
    public enum LineJoinStyle
    {
        /// <summary>尖角（默认）：延伸尖角</summary>
        Miter = 0,

        /// <summary>圆角：连接点添加扇形填充</summary>
        Round = 1,

        /// <summary>斜角：连接点添加三角形填充</summary>
        Bevel = 2
    }

    /// <summary>
    /// 线宽单位
    /// <para>★ [2026-07-03新增] 参照 AutoCAD Lineweight 单位和 Rhino LineWidthUnit。</para>
    /// <para>用于 Linetype.Width 字段，标识线宽的度量单位。</para>
    /// <para>Millimeter（毫米）：CAD 标准单位，世界空间恒定。</para>
    /// <para>Inch（英寸）：英制单位，1英寸=25.4毫米。</para>
    /// <para>Pixel（像素）：屏幕空间单位，随屏幕 DPI 变化。</para>
    /// <para>World（世界）：三维世界单位，随相机距离变化（透视投影下近大远小）。</para>
    /// </summary>
    public enum LinewidthUnit
    {
        /// <summary>毫米单位（默认，CAD 标准）</summary>
        Millimeter = 0,

        /// <summary>英寸单位（1英寸=25.4毫米）</summary>
        Inch = 1,

        /// <summary>像素单位（屏幕空间，随 DPI 变化）</summary>
        Pixel = 2,

        /// <summary>世界单位（三维空间，随相机距离变化）</summary>
        World = 3
    }
}
