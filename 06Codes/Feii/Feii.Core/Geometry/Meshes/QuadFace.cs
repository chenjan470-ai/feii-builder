namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 四边形面
    /// 包含4个顶点索引，用于四边形网格和混合网格
    /// </summary>
    public sealed class QuadFace : MeshFace, IEquatable<QuadFace>
    {
        /// <summary>四边形面的顶点索引元组</summary>
        public (int V0, int V1, int V2, int V3) Indices { get; set; }

        /// <summary>顶点数量（恒为4）</summary>
        public override int VertexCount => 4;

        /// <summary>顶点索引列表</summary>
        public override IReadOnlyList<int> VertexIndices => new[] { Indices.V0, Indices.V1, Indices.V2, Indices.V3 };

        /// <summary>面类型（恒为四边形）</summary>
        public override MeshFaceType FaceType => MeshFaceType.Quad;

        /// <summary>
        /// 从4个顶点索引构造四边形面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <param name="v3">第3个顶点索引</param>
        public QuadFace(int v0, int v1, int v2, int v3)
        {
            Indices = (v0, v1, v2, v3);
        }

        public override bool Equals(MeshFace? other)
        {
            return other is QuadFace quad && Equals(quad);
        }

        public bool Equals(QuadFace? other)
        {
            if (other is null) return false;
            return Indices.V0 == other.Indices.V0
                && Indices.V1 == other.Indices.V1
                && Indices.V2 == other.Indices.V2
                && Indices.V3 == other.Indices.V3;
        }

        public override bool Equals(object? obj) => Equals(obj as QuadFace);

        public override int GetHashCode() => HashCode.Combine(Indices.V0, Indices.V1, Indices.V2, Indices.V3);

        public override string ToString() => $"QuadFace({Indices.V0}, {Indices.V1}, {Indices.V2}, {Indices.V3})";
    }
}
