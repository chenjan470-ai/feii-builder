namespace Feii.Shared.Types;

/// <summary>
/// 网格着色方式
/// <para>控制着色/渲染模式下曲面的视觉表现。</para>
/// <para>对标 Rhino DisplayMode 中的 ShadingMode 设置。</para>
/// </summary>
public enum ShadingMode
{
    /// <summary>
    /// 平滑着色（推荐默认）
    /// <para>使用顶点法线 + Gouraud/Phong 插值，曲面呈现光滑连续的外观。</para>
    /// <para>同 Rhino/Blender 默认行为。</para>
    /// </summary>
    Smooth = 0,

    /// <summary>
    /// 平面着色
    /// <para>每个三角形使用统一的面法线，可看到单个三角面的边界。</para>
    /// <para>适合检查网格拓扑和调试。</para>
    /// </summary>
    Flat = 1,

    /// <summary>
    /// 着色 + 顶点颜色
    /// <para>在平滑着色基础上叠加顶点颜色/材质属性。</para>
    /// </summary>
    VertexColor = 2
}
