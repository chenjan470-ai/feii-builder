using Feii.Shared.Types;

namespace Feii.Shared.Types.DisplayQualities
{
    /// <summary>
    /// 网格质量预设枚举
    /// <para>对标 Rhino MeshingParameters 的5种预设级别，是 Feii 中唯一的网格质量预设体系。</para>
    /// <para>替代原 TessellationQuality（3级）和 TessellationManager.TessellationQuality（4级）。</para>
    /// <para>由 UnifiedMeshParameters.FromPreset() 转换为具体网格化参数。</para>
    /// </summary>
    public enum MeshQualityPreset
    {
        /// <summary>最小细分：线框模式快速显示，仅生成必要边线</summary>
        Minimal = 0,
        /// <summary>默认细分：着色模式平衡性能和质量</summary>
        Default = 1,
        /// <summary>快速渲染细分：材质预览模式，优先交互性能</summary>
        FastRender = 2,
        /// <summary>高质量渲染细分：渲染模式，优先视觉效果</summary>
        QualityRender = 3,
        /// <summary>分析细分：分析模式精确计算，最高细分度</summary>
        Analysis = 4
    }

    /// <summary>
    /// 网格质量预设扩展工具
    /// <para>提供显示模式到推荐预设的映射。</para>
    /// <para>预设到 UnifiedMeshParameters 的转换由 UnifiedMeshParameters.FromPreset() 完成（Core层）。</para>
    /// </summary>
    public static class MeshQualityPresetExtensions
    {
        /// <summary>
        /// 根据视口显示模式获取推荐的网格质量预设
        /// <para>映射规则参考 Rhino 显示模式与网格质量的关系：</para>
        /// <para>线框模式 → Minimal（仅边线，低细分）</para>
        /// <para>着色模式 → Default（平衡性能和质量）</para>
        /// <para>材质预览 → FastRender（优先交互）</para>
        /// <para>渲染模式 → QualityRender（优先视觉）</para>
        /// <para>分析模式 → Analysis（最高精度）</para>
        /// </summary>
        /// <param name="displayMode">视口显示模式</param>
        /// <returns>推荐的网格质量预设</returns>
        public static MeshQualityPreset GetRecommendedPreset(this ViewportDisplayMode displayMode) => displayMode switch
        {
            ViewportDisplayMode.Wireframe => MeshQualityPreset.Minimal,
            ViewportDisplayMode.WireframeWithHiddenEdges => MeshQualityPreset.Minimal,
            ViewportDisplayMode.Shaded => MeshQualityPreset.Default,
            ViewportDisplayMode.ShadedWireframe => MeshQualityPreset.Default,
            ViewportDisplayMode.SolidWithVisibleEdges => MeshQualityPreset.Default,
            ViewportDisplayMode.SolidWithHiddenEdges => MeshQualityPreset.Default,
            ViewportDisplayMode.Ghosted => MeshQualityPreset.Default,
            ViewportDisplayMode.XRay => MeshQualityPreset.Default,
            ViewportDisplayMode.MaterialPreview => MeshQualityPreset.FastRender,
            ViewportDisplayMode.Rendered => MeshQualityPreset.QualityRender,
            ViewportDisplayMode.Technical => MeshQualityPreset.Default,
            ViewportDisplayMode.Artistic => MeshQualityPreset.FastRender,
            ViewportDisplayMode.SectionView => MeshQualityPreset.Default,
            ViewportDisplayMode.ZebraStripes => MeshQualityPreset.Analysis,
            ViewportDisplayMode.CurvatureAnalysis => MeshQualityPreset.Analysis,
            _ => MeshQualityPreset.Default
        };
    }
}
