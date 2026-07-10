namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 收缩包裹参数
    /// 对标 Rhino.Geometry.ShrinkWrapParameters
    /// </summary>
    public class ShrinkWrapParameters
    {
        public double VoxelSize { get; set; } = 1.0;
        public int SubDLevel { get; set; } = 2;
        public bool PreserveSharpEdges { get; set; } = true;
    }
}
