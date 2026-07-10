using Feii.Shared.Types.DisplayQualities;

namespace Feii.Shared.Types
{

    /// <summary>GPU 渲染设置</summary>
    public class GpuSettings
    {
        /// <summary>首选GPU后端类型</summary>
        public GraphicsBackend PreferredBackend { get; set; } = GraphicsBackend.Vulkan;

        /// <summary>是否启用垂直同步</summary>
        public bool EnableVSync { get; set; } = true;

        /// <summary>目标帧率</summary>
        public int TargetFrameRate { get; set; } = 60;

        /// <summary>
        /// 抗锯齿模式（项目唯一抗锯齿配置）
        /// <para>统一替代原 EnableMultiSampling + MultiSampleCount 两字段。</para>
        /// </summary>
        public AntialiasingMode Antialiasing { get; set; } = AntialiasingMode.MSAA4x;

        /// <summary>是否启用各向异性过滤</summary>
        public bool EnableAnisotropicFiltering { get; set; } = true;

        /// <summary>最大各向异性级别（项目唯一权威配置，默认8）</summary>
        public int MaxAnisotropyLevel { get; set; } = 8;

        /// <summary>是否启用调试层</summary>
        public bool EnableDebugLayer { get; set; }
    }

}
