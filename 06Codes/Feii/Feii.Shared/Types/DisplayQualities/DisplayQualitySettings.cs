namespace Feii.Shared.Types.DisplayQualities
{
    /// <summary>
    /// 抗锯齿模式枚举（项目唯一权威定义）
    /// <para>参照 Godot MSAA/ScreenSpaceAA 与 Blender EEVEE 抗锯齿实现。</para>
    /// <para>持久化、UI、渲染层均使用此枚举，禁止重复定义。</para>
    /// <para>注：SMAA/TAA 经评估暂不纳入实现，避免枚举值与实际效果脱节。</para>
    /// </summary>
    public enum AntialiasingMode
    {
        /// <summary>无抗锯齿</summary>
        None = 0,
        /// <summary>2x 多重采样抗锯齿</summary>
        MSAA2x = 1,
        /// <summary>4x 多重采样抗锯齿</summary>
        MSAA4x = 2,
        /// <summary>8x 多重采样抗锯齿</summary>
        MSAA8x = 3,
        /// <summary>快速近似抗锯齿（后处理）</summary>
        FXAA = 4
    }

    /// <summary>
    /// 抗锯齿模式扩展工具
    /// <para>提供采样数转换、后处理模式判断等辅助功能。</para>
    /// </summary>
    public static class AntialiasingModeExtensions
    {
        /// <summary>
        /// 获取抗锯齿采样数
        /// </summary>
        /// <param name="mode">抗锯齿模式</param>
        /// <returns>采样数（1/2/4/8），后处理模式返回1</returns>
        public static int GetSampleCount(this AntialiasingMode mode) => mode switch
        {
            AntialiasingMode.None => 1,
            AntialiasingMode.MSAA2x => 2,
            AntialiasingMode.MSAA4x => 4,
            AntialiasingMode.MSAA8x => 8,
            AntialiasingMode.FXAA => 1,
            _ => 1
        };

        /// <summary>
        /// 判断是否为多重采样抗锯齿模式
        /// </summary>
        /// <param name="mode">抗锯齿模式</param>
        /// <returns>MSAA模式返回 true，否则返回 false</returns>
        public static bool IsMsaa(this AntialiasingMode mode) => mode switch
        {
            AntialiasingMode.MSAA2x => true,
            AntialiasingMode.MSAA4x => true,
            AntialiasingMode.MSAA8x => true,
            _ => false
        };

        /// <summary>
        /// 判断是否为后处理抗锯齿模式
        /// </summary>
        /// <param name="mode">抗锯齿模式</param>
        /// <returns>后处理模式（FXAA）返回 true，否则返回 false</returns>
        public static bool IsPostProcess(this AntialiasingMode mode) => mode switch
        {
            AntialiasingMode.FXAA => true,
            _ => false
        };
    }
}
