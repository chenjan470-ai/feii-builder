namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 三角形面
    /// 包含3个顶点索引，用于三角网格和混合网格
    /// </summary>
    public sealed class TriFace : MeshFace, IEquatable<TriFace>
    {
        private static readonly int[] _emptyIndices = new int[3];

        /// <summary>三角形面的顶点索引元组</summary>
        public (int V0, int V1, int V2) Indices { get; set; }

        /// <summary>顶点数量（恒为3）</summary>
        public override int VertexCount => 3;

        /// <summary>顶点索引列表</summary>
        public override IReadOnlyList<int> VertexIndices => new[] { Indices.V0, Indices.V1, Indices.V2 };

        /// <summary>面类型（恒为三角形）</summary>
        public override MeshFaceType FaceType => MeshFaceType.Triangle;

        /// <summary>
        /// 从3个顶点索引构造三角形面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        public TriFace(int v0, int v1, int v2)
        {
            Indices = (v0, v1, v2);
        }

        public override bool Equals(MeshFace? other)
        {
            return other is TriFace tri && Equals(tri);
        }

        public bool Equals(TriFace? other)
        {
            if (other is null) return false;
            return Indices.V0 == other.Indices.V0
                && Indices.V1 == other.Indices.V1
                && Indices.V2 == other.Indices.V2;
        }

        public override bool Equals(object? obj) => Equals(obj as TriFace);

        public override int GetHashCode() => HashCode.Combine(Indices.V0, Indices.V1, Indices.V2);

        public override string ToString() => $"TriFace({Indices.V0}, {Indices.V1}, {Indices.V2})";
    }
}
