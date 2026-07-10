namespace Feii.Shared.Config
{

    /// <summary>
    /// 终端类型枚举
    /// </summary>
    public enum TerminalType
    {
        /// <summary>CPU计算终端</summary>
        CpuCompute,

        /// <summary>GPU计算终端</summary>
        GpuCompute,

        /// <summary>渲染显示终端</summary>
        RenderDisplay,

        /// <summary>文件存储终端</summary>
        FileStorage,

        /// <summary>网格导出终端</summary>
        MeshExport
    }

}
