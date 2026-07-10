namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 多边形面（Ngon）
    /// 包含任意数量的顶点索引，用于Ngon网格
    /// </summary>
    public sealed class NgonFace : MeshFace, IEquatable<NgonFace>
    {
        private readonly List<int> _vertexIndices;

        /// <summary>顶点数量</summary>
        public override int VertexCount => _vertexIndices.Count;

        /// <summary>顶点索引列表</summary>
        public override IReadOnlyList<int> VertexIndices => _vertexIndices;

        /// <summary>面类型（恒为Ngon）</summary>
        public override MeshFaceType FaceType => MeshFaceType.Ngon;

        /// <summary>
        /// 从顶点索引集合构造多边形面
        /// </summary>
        /// <param name="vertexIndices">顶点索引集合</param>
        public NgonFace(IEnumerable<int> vertexIndices)
        {
            _vertexIndices = new List<int>(vertexIndices);
        }

        /// <summary>
        /// 指定顶点数量构造多边形面（索引初始为0）
        /// </summary>
        /// <param name="vertexCount">顶点数量</param>
        public NgonFace(int vertexCount)
        {
            _vertexIndices = new List<int>(vertexCount);
            for (int i = 0; i < vertexCount; i++)
                _vertexIndices.Add(0);
        }

        public override bool Equals(MeshFace? other)
        {
            return other is NgonFace ngon && Equals(ngon);
        }

        public bool Equals(NgonFace? other)
        {
            if (other is null) return false;
            if (_vertexIndices.Count != other._vertexIndices.Count) return false;
            for (int i = 0; i < _vertexIndices.Count; i++)
            {
                if (_vertexIndices[i] != other._vertexIndices[i]) return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as NgonFace);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (int idx in _vertexIndices)
                hash.Add(idx);
            return hash.ToHashCode();
        }

        public override string ToString() => $"NgonFace({VertexCount} vertices)";
    }
}
