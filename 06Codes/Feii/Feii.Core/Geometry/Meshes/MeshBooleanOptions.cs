namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格布尔选项
    /// 对标 Rhino.Geometry.MeshBooleanOptions
    /// 控制网格布尔运算的行为
    /// </summary>
    public class MeshBooleanOptions
    {
        /// <summary>是否移除重复面</summary>
        public bool RemoveDuplicates { get; set; } = true;

        /// <summary>是否移除所有输入网格</summary>
        public bool RemoveAll { get; set; }

        /// <summary>运算容差</summary>
        public double Tolerance { get; set; } = 1e-6;

        /// <summary>
        /// 默认构造
        /// </summary>
        public MeshBooleanOptions() { }

        /// <summary>
        /// 指定容差构造
        /// </summary>
        /// <param name="tolerance">运算容差</param>
        public MeshBooleanOptions(double tolerance)
        {
            Tolerance = tolerance;
        }
    }
}
