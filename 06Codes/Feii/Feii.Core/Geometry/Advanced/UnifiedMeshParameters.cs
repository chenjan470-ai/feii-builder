using System;
using Feii.Shared.Config;
using Feii.Shared.Types.DisplayQualities;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 统一网格化参数
    /// <para>对标 OCCT IMeshTools_Parameters 和 Rhino Geometry.MeshingParameters。</para>
    /// <para>作为 Feii 中唯一的网格化参数体系，由 MeshQualityPreset.FromPreset() 转换生成。</para>
    /// <para>参数默认值对齐 OCCT 推荐范围（0.21~0.35rad）和 Rhino 默认值（20°/0.35rad，MinGridQuads=16）。</para>
    /// </summary>
    public sealed class UnifiedMeshParameters
    {
        /// <summary>每个面的最小细分段数（对齐 Rhino MinGridQuads=16 下限）</summary>
        public int MinimumDivisions { get; set; } = 12;

        /// <summary>每个面的最大细分段数（防止过度细分导致内存膨胀）</summary>
        public int MaximumDivisions { get; set; } = 64;

        /// <summary>线性偏转容差（网格边中点到曲面的最大距离，单位毫米）</summary>
        public double LinearTolerance { get; set; } = 0.01;

        /// <summary>角度偏转容差（相邻面片法线最大夹角，弧度；默认 0.35rad≈20°，对齐 Rhino 默认）</summary>
        public double AngularTolerance { get; set; } = 0.35;

        /// <summary>相对偏转容差（基于模型尺寸的比例容差；0 表示禁用，仅使用线性容差）</summary>
        public double RelativeTolerance { get; set; }

        /// <summary>
        /// 是否启用相对偏差模式
        /// <para>启用后，LinearTolerance 将乘以模型包围盒对角线长度，</para>
        /// <para>使大模型自动获得更大的绝对容差，避免过度细分。</para>
        /// <para>对标 OCCT BRepMesh_IncrementalMesh::Relative() 和 CATIA 相对偏差模式。</para>
        /// <para>典型值：RelativeTolerance=0.001 表示对角线长度的0.1%</para>
        /// </summary>
        public bool UseRelativeDeflection { get; set; }

        /// <summary>最小边长（防止退化三角形；0 表示不限制）</summary>
        public double MinimumEdgeLength { get; set; }

        /// <summary>最大边长（控制网格密度上限；0 表示不限制）</summary>
        public double MaximumEdgeLength { get; set; }

        /// <summary>是否对平面区域简化网格化（平面仅生成 2 个三角形）</summary>
        public bool SimplifyPlanes { get; set; } = true;

        /// <summary>是否启用自适应细分（基于曲率调整细分密度）</summary>
        public bool AdaptiveSubdivision { get; set; } = true;

        /// <summary>是否计算顶点曲率（用于后续法线平滑和曲率分析）</summary>
        public bool ComputeCurvature { get; set; }

        /// <summary>
        /// 视口网格化参数（交互显示用，优先性能）
        /// <para>对标 Blender/Maya 视口/渲染分离设置</para>
        /// <para>null 表示使用当前实例参数（不分离）</para>
        /// </summary>
        public UnifiedMeshParameters? ViewportParameters { get; set; }

        /// <summary>
        /// 渲染网格化参数（最终出图用，优先质量）
        /// <para>对标 Blender/Maya 视口/渲染分离设置</para>
        /// <para>null 表示使用当前实例参数（不分离）</para>
        /// </summary>
        public UnifiedMeshParameters? RenderParameters { get; set; }

        /// <summary>
        /// 获取视口有效参数（若ViewportParameters非null则使用，否则使用当前实例）
        /// </summary>
        public UnifiedMeshParameters EffectiveViewportParameters => ViewportParameters ?? this;

        /// <summary>
        /// 获取渲染有效参数（若RenderParameters非null则使用，否则使用当前实例）
        /// </summary>
        public UnifiedMeshParameters EffectiveRenderParameters => RenderParameters ?? this;

        /// <summary>
        /// 默认参数（平衡精度与性能）
        /// <para>AngularTolerance=0.35rad(20°) 对齐 Rhino 默认，在 OCCT 推荐范围内。</para>
        /// <para>MinimumDivisions=12 对齐 Rhino MinGridQuads=16 下限。</para>
        /// </summary>
        public static UnifiedMeshParameters Default => new();

        /// <summary>
        /// 最小细分参数（线框模式快速显示）
        /// <para>仅生成必要边线，优先性能。</para>
        /// <para>对应 MeshQualityPreset.Minimal。</para>
        /// </summary>
        public static UnifiedMeshParameters Minimal => new()
        {
            MinimumDivisions = 12,
            MaximumDivisions = 32,
            LinearTolerance = 0.05,
            AngularTolerance = 0.5,
            AdaptiveSubdivision = false
        };

        /// <summary>
        /// 快速渲染参数（优先性能，适合交互预览）
        /// <para>AngularTolerance=0.5rad(28.6°) 对齐 OCCT 默认，避免明显棱角。</para>
        /// <para>MinimumDivisions=8 保证最低细分质量。</para>
        /// </summary>
        public static UnifiedMeshParameters FastRender => new()
        {
            MinimumDivisions = 16,
            MaximumDivisions = 48,
            LinearTolerance = 0.1,
            AngularTolerance = 0.35,
            AdaptiveSubdivision = true
        };

        /// <summary>
        /// 高质量渲染参数（优先质量，适合最终出图和导出）
        /// <para>AngularTolerance=0.3rad(17.2°) 提供更精细的曲面表达。</para>
        /// <para>MinimumDivisions=16 对齐 Rhino MinGridQuads 默认值。</para>
        /// </summary>
        public static UnifiedMeshParameters QualityRender => new()
        {
            MinimumDivisions = 16,
            MaximumDivisions = 128,
            LinearTolerance = 0.001,
            AngularTolerance = 0.3
        };

        /// <summary>
        /// 分析级参数（最高精度，适合曲率分析、斑马条纹等分析模式）
        /// <para>启用曲率计算，使用最小容差确保分析精度。</para>
        /// </summary>
        public static UnifiedMeshParameters Analysis => new()
        {
            MinimumDivisions = 64,
            MaximumDivisions = 512,
            LinearTolerance = 0.0005,
            AngularTolerance = 0.05,
            ComputeCurvature = true
        };

        /// <summary>
        /// 从网格质量预设创建网格化参数
        /// <para>由 MeshQualityPresetExtensions.ToMeshParameters() 委托调用。</para>
        /// <para>预设到参数的映射在此方法中集中管理。</para>
        /// </summary>
        /// <param name="preset">网格质量预设</param>
        /// <returns>对应的网格化参数实例</returns>
        public static UnifiedMeshParameters FromPreset(MeshQualityPreset preset) => preset switch
        {
            MeshQualityPreset.Minimal => Minimal,
            MeshQualityPreset.Default => Default,
            MeshQualityPreset.FastRender => FastRender,
            MeshQualityPreset.QualityRender => QualityRender,
            MeshQualityPreset.Analysis => Analysis,
            _ => Default
        };

        /// <summary>
        /// 从精度上下文创建网格化参数
        /// <para>使用精度上下文的绝对公差和角度公差作为网格化容差，</para>
        /// <para>保证网格化精度与文档级精度设置一致。</para>
        /// </summary>
        /// <param name="precision">精度上下文，不可为 null</param>
        /// <returns>与精度上下文对齐的网格化参数实例</returns>
        /// <exception cref="ArgumentNullException">precision 为 null</exception>
        public static UnifiedMeshParameters FromPrecisionContext(IPrecisionContext precision)
        {
            ArgumentNullException.ThrowIfNull(precision);
            return new UnifiedMeshParameters
            {
                LinearTolerance = precision.AbsoluteTolerance,
                AngularTolerance = precision.AngleTolerance,
                RelativeTolerance = precision.RelativeTolerance
            };
        }

        /// <summary>
        /// 计算有效的线性容差（考虑相对偏差模式）
        /// <para>当 UseRelativeDeflection=true 且 modelDiagonal > 0 时，</para>
        /// <para>有效容差 = max(LinearTolerance, RelativeTolerance × modelDiagonal)</para>
        /// <para>对标 OCCT BRepMesh_IncrementalMesh 的相对偏差计算</para>
        /// </summary>
        /// <param name="modelDiagonal">模型包围盒对角线长度（模型单位）；≤0 时忽略相对偏差</param>
        /// <returns>有效的线性容差</returns>
        public double GetEffectiveLinearTolerance(double modelDiagonal)
        {
            if (UseRelativeDeflection && modelDiagonal > Precision.ZeroTolerance && RelativeTolerance > 0)
            {
                double relativeDeflection = RelativeTolerance * modelDiagonal;
                return Math.Max(LinearTolerance, relativeDeflection);
            }
            return LinearTolerance;
        }
    }
}
