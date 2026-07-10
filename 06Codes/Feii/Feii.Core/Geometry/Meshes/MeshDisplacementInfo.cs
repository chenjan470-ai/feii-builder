namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格置换信息
    /// 对标 Rhino.Geometry.MeshDisplacementInfo
    /// 描述网格的置换贴图参数
    /// </summary>
    public class MeshDisplacementInfo
    {
        /// <summary>纹理通道</summary>
        public int TextureChannel { get; set; } = 1;

        /// <summary>置换量</summary>
        public double Amount { get; set; } = 1.0;

        /// <summary>黑点阈值（0-1），低于此值不产生置换</summary>
        public double BlackPoint { get; set; }

        /// <summary>白点阈值（0-1），高于此值置换达到最大</summary>
        public double WhitePoint { get; set; } = 1.0;

        /// <summary>映射通道</summary>
        public int MapChannel { get; set; } = 1;

        /// <summary>
        /// 默认构造
        /// </summary>
        public MeshDisplacementInfo() { }

        /// <summary>
        /// 指定置换量构造
        /// </summary>
        /// <param name="amount">置换量</param>
        public MeshDisplacementInfo(double amount)
        {
            Amount = amount;
        }
    }
}
