namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格部分
    /// 对标 Rhino.Geometry.MeshPart
    /// 描述网格中一段连续的顶点和面的范围
    /// </summary>
    public struct MeshPart : IEquatable<MeshPart>
    {
        /// <summary>顶点起始索引</summary>
        public int VertexStart { get; set; }

        /// <summary>顶点数量</summary>
        public int VertexCount { get; set; }

        /// <summary>面起始索引</summary>
        public int FaceStart { get; set; }

        /// <summary>面数量</summary>
        public int FaceCount { get; set; }

        /// <summary>
        /// 构造网格部分
        /// </summary>
        /// <param name="vertexStart">顶点起始索引</param>
        /// <param name="vertexCount">顶点数量</param>
        /// <param name="faceStart">面起始索引</param>
        /// <param name="faceCount">面数量</param>
        public MeshPart(int vertexStart, int vertexCount, int faceStart, int faceCount)
        {
            VertexStart = vertexStart;
            VertexCount = vertexCount;
            FaceStart = faceStart;
            FaceCount = faceCount;
        }

        public bool Equals(MeshPart other)
        {
            return VertexStart == other.VertexStart
                && VertexCount == other.VertexCount
                && FaceStart == other.FaceStart
                && FaceCount == other.FaceCount;
        }

        public override bool Equals(object? obj) => obj is MeshPart part && Equals(part);

        public override int GetHashCode() => HashCode.Combine(VertexStart, VertexCount, FaceStart, FaceCount);

        public static bool operator ==(MeshPart left, MeshPart right) => left.Equals(right);

        public static bool operator !=(MeshPart left, MeshPart right) => !left.Equals(right);
    }
}
