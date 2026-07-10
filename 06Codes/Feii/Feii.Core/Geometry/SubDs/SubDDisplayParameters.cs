using System.Collections.Generic;

namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD密度级别
    /// <para>对标 Rhino.Display.SubDDensity，7级密度控制</para>
    /// <para>每个SubD Quad生成的网格面数 = (2^density) × (2^density)</para>
    /// </summary>
    public enum SubDDensity
    {
        /// <summary>最低密度：1×1=1个quad/每SubD面</summary>
        Minimum = 0,
        /// <summary>极粗：2×2=4个quads/每SubD面</summary>
        ExtraCoarse = 1,
        /// <summary>粗：4×4=16个quads/每SubD面</summary>
        Coarse = 2,
        /// <summary>中等：8×8=64个quads/每SubD面</summary>
        Medium = 3,
        /// <summary>精细（默认）：16×16=256个quads/每SubD面</summary>
        Fine = 4,
        /// <summary>极细：32×32=1024个quads/每SubD面</summary>
        ExtraFine = 5,
        /// <summary>最高密度：64×64=4096个quads/每SubD面</summary>
        Maximum = 6
    }

    /// <summary>
    /// SubD显示参数
    /// <para>对标 Rhino.Display.SubDDisplayParameters</para>
    /// <para>7级密度控制 + 自适应降级（基于面数自动降低密度）</para>
    /// <para>视口/渲染独立密度设置（对标 Blender/Maya）</para>
    /// </summary>
    public class SubDDisplayParameters
    {
        private SubDDensity _viewportDensity = SubDDensity.Fine;
        private SubDDensity _renderDensity = SubDDensity.Fine;

        /// <summary>
        /// 视口显示密度
        /// <para>控制SubD在交互视口中的显示精度</para>
        /// <para>默认 Fine(4)，对标 Rhino 默认密度</para>
        /// </summary>
        public SubDDensity ViewportDensity
        {
            get => _viewportDensity;
            set => _viewportDensity = value;
        }

        /// <summary>
        /// 渲染密度
        /// <para>控制SubD在最终渲染时的精度</para>
        /// <para>默认 Fine(4)，对标 Blender/Maya 视口/渲染分离</para>
        /// </summary>
        public SubDDensity RenderDensity
        {
            get => _renderDensity;
            set => _renderDensity = value;
        }

        /// <summary>
        /// 是否显示控制网格线框
        /// </summary>
        public bool ShowControlNet { get; set; }

        /// <summary>
        /// 是否启用自适应降级
        /// <para>启用后当面数超过阈值时自动降低密度，防止GPU过载</para>
        /// <para>对标 Rhino SubDDisplayParameters 自适应降级</para>
        /// </summary>
        public bool AdaptiveDegradation { get; set; } = true;

        /// <summary>
        /// 自适应降级面数阈值
        /// <para>密度5(ExtraFine)：面数 &gt; 500 → 降级到密度4</para>
        /// <para>密度4(Fine/默认)：面数 &gt; 2000 → 降级到密度3</para>
        /// <para>密度3(Medium)：面数 &gt; 8000 → 降级到密度2</para>
        /// <para>密度≤2：永不降级</para>
        /// </summary>
        public static readonly Dictionary<SubDDensity, int> AdaptiveDegradationThresholds = new()
        {
            { SubDDensity.Maximum, 200 },      // 极高密度，200面即降级
            { SubDDensity.ExtraFine, 500 },    // 极细密度，500面降级
            { SubDDensity.Fine, 2000 },         // 精细密度，2000面降级
            { SubDDensity.Medium, 8000 },       // 中等密度，8000面降级
            { SubDDensity.Coarse, -1 },         // 粗密度，永不降级
            { SubDDensity.ExtraCoarse, -1 },    // 极粗密度，永不降级
            { SubDDensity.Minimum, -1 }         // 最低密度，永不降级
        };

        public SubDDisplayParameters() { }

        public SubDDisplayParameters(SubDDensity viewportDensity, SubDDensity renderDensity, bool showControlNet = false)
        {
            _viewportDensity = viewportDensity;
            _renderDensity = renderDensity;
            ShowControlNet = showControlNet;
        }

        /// <summary>默认显示参数（视口/渲染均为Fine密度，启用自适应降级）</summary>
        public static SubDDisplayParameters Default => new(SubDDensity.Fine, SubDDensity.Fine);

        /// <summary>控制网格显示参数</summary>
        public static SubDDisplayParameters ControlNet => new(SubDDensity.Minimum, SubDDensity.Minimum, true);

        /// <summary>
        /// 计算自适应降级后的有效视口密度
        /// <para>根据SubD面数自动降低密度，防止GPU过载</para>
        /// <para>对标 Rhino SubDDisplayParameters 自适应降级规则</para>
        /// </summary>
        /// <param name="subdFaceCount">SubD面数（细分前）</param>
        /// <returns>降级后的有效视口密度</returns>
        public SubDDensity GetEffectiveViewportDensity(int subdFaceCount)
        {
            if (!AdaptiveDegradation || subdFaceCount <= 0)
                return _viewportDensity;

            var density = _viewportDensity;
            while (density > SubDDensity.Coarse)
            {
                if (AdaptiveDegradationThresholds.TryGetValue(density, out int threshold) && threshold > 0)
                {
                    // 计算当前密度下的网格面数
                    int meshFaceCount = subdFaceCount * GetQuadsPerFace(density);
                    if (meshFaceCount > threshold)
                        density--;
                    else
                        break;
                }
                else
                    break;
            }

            return density;
        }

        /// <summary>
        /// 获取指定密度下每个SubD Quad生成的网格面数
        /// <para>面数 = (2^density) × (2^density)</para>
        /// </summary>
        /// <param name="density">密度级别</param>
        /// <returns>每个SubD面的网格面数</returns>
        public static int GetQuadsPerFace(SubDDensity density)
        {
            int level = (int)density;
            int subdivisions = 1 << level; // 2^level
            return subdivisions * subdivisions;
        }

        /// <summary>
        /// 将密度级别转换为细分级别（用于SubD.ToMesh调用）
        /// <para>细分级别 = 密度值 + 1（因为密度0对应1次细分）</para>
        /// </summary>
        /// <param name="density">密度级别</param>
        /// <returns>细分级别</returns>
        public static int DensityToSubdivisionLevel(SubDDensity density)
        {
            return (int)density + 1;
        }
    }
}
