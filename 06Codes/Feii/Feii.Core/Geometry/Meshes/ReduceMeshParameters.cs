namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格简化参数
    /// 对标 Rhino.Geometry.ReduceMeshParameters
    /// 控制网格简化算法的行为
    /// </summary>
    public class ReduceMeshParameters
    {
        /// <summary>最小面数</summary>
        public int MinimumFaceCount { get; set; } = 4;

        /// <summary>最大面数（0表示不限制）</summary>
        public int MaximumFaceCount { get; set; }

        /// <summary>简化精度（0-1），越高保留越多细节</summary>
        public double Accuracy { get; set; } = 0.9;

        /// <summary>是否计算顶点法线</summary>
        public bool ComputeVertexNormals { get; set; } = true;

        /// <summary>是否保留边界</summary>
        public bool PreserveBoundary { get; set; } = true;

        /// <summary>是否保留锐边</summary>
        public bool PreserveSharpEdges { get; set; } = true;

        /// <summary>是否保留法线</summary>
        public bool PreserveNormals { get; set; } = true;

        /// <summary>
        /// 默认构造
        /// </summary>
        public ReduceMeshParameters() { }

        /// <summary>
        /// 指定目标面数构造
        /// </summary>
        /// <param name="maximumFaceCount">最大面数</param>
        public ReduceMeshParameters(int maximumFaceCount)
        {
            MaximumFaceCount = maximumFaceCount;
        }
    }
}
