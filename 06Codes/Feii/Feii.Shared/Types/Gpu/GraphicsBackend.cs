namespace Feii.Shared.Types
{
    /// <summary>
    /// 图形后端类型枚举
    /// 定义所有支持的GPU渲染后端
    /// </summary>
    public enum GraphicsBackend : byte
    {
        /// <summary>无后端（未初始化或无可用后端）</summary>
        None = 0,

        /// <summary>Vulkan</summary>
        Vulkan = 1,

        /// <summary>Direct3D 11</summary>
        Direct3D11 = 2,

        /// <summary>OpenGL</summary>
        OpenGL = 3,

        /// <summary>OpenGL ES</summary>
        OpenGLES = 4,

        /// <summary>Metal</summary>
        Metal = 5,

        /// <summary>WebGPU</summary>
        WebGPU = 6,

        /// <summary>软件渲染回退</summary>
        Software = 7,

        /// <summary>
        /// 安全栅格模式——受限的D3D11后端
        /// ★ [2026-07-05修复] R2-4: 关闭RT/compute后处理/高阶格式，单RT/单样本，最保守swapchain/depth格式
        /// </summary>
        SafeRaster = 8
    }
}
