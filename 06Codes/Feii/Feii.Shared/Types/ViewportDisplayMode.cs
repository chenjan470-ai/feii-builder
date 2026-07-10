namespace Feii.Shared.Types
{
    /// <summary>
    /// 视口显示模式枚举
    /// <para>参照 Blender View Shading + SolidWorks Display Style + Fusion 360 Visual Style。</para>
    /// <para>包含基础模式、组合模式和分析模式三大类。</para>
    /// </summary>
    public enum ViewportDisplayMode
    {
        /// <summary>线框模式 — 仅显示边线，参照 Blender Wireframe</summary>
        Wireframe,
        /// <summary>实体/着色模式 — 表面着色，参照 Blender Solid / SolidWorks Shaded</summary>
        Shaded,
        /// <summary>着色+线框模式 — 表面着色+边线叠加，参照 SolidWorks Shaded With Edges</summary>
        ShadedWireframe,
        /// <summary>渲染模式 — 完整PBR渲染，参照 Blender Rendered</summary>
        Rendered,
        /// <summary>技术制图模式 — 工程图风格渲染</summary>
        Technical,
        /// <summary>艺术风格模式 — 非真实感渲染</summary>
        Artistic,
        /// <summary>半透明模式 — 透明显示所有对象</summary>
        Ghosted,
        /// <summary>X-Ray透视模式 — 透明显示内部结构，参照 Fusion 360 X-Ray</summary>
        XRay,
        /// <summary>材质预览模式 — 预览材质效果，参照 Blender Material Preview</summary>
        MaterialPreview,
        /// <summary>线框+隐藏边模式 — 显示所有边线包括隐藏线，参照 SolidWorks Hidden Lines Visible</summary>
        WireframeWithHiddenEdges,
        /// <summary>实体+可见边模式 — 着色+仅可见边线高亮，参照 SolidWorks Shaded With Visible Edges</summary>
        SolidWithVisibleEdges,
        /// <summary>实体+隐藏边模式 — 着色+显示所有边线，参照 SolidWorks Shaded With Hidden Edges</summary>
        SolidWithHiddenEdges,
        /// <summary>剖面视图模式 — 动态/固定/半剖/局部剖，参照 SolidWorks Section View</summary>
        SectionView,
        /// <summary>斑马条纹模式 — 评估曲面连续性，参照 SolidWorks Zebra Stripes（远期实现，当前IsSupported返回false）</summary>
        ZebraStripes,
        /// <summary>曲率分析模式 — 显示曲面曲率分布，参照 SolidWorks Curvature Analysis（远期实现，当前IsSupported返回false）</summary>
        CurvatureAnalysis
    }
}
