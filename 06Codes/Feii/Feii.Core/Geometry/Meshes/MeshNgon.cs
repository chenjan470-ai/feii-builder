namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格Ngon
    /// 对标 Rhino.Geometry.MeshNgon
    /// 表示由多个面组成的复合多边形区域
    /// </summary>
    public class MeshNgon : IEquatable<MeshNgon>
    {
        private readonly List<int> _boundaryVertexIndices;
        private readonly List<int> _faceIndices;

        /// <summary>边界顶点索引列表</summary>
        public IReadOnlyList<int> BoundaryVertexIndices => _boundaryVertexIndices;

        /// <summary>包含的面索引列表</summary>
        public IReadOnlyList<int> FaceIndices => _faceIndices;

        /// <summary>边界顶点数量</summary>
        public int BoundaryVertexCount => _boundaryVertexIndices.Count;

        /// <summary>包含的面数量</summary>
        public int FaceCount => _faceIndices.Count;

        /// <summary>
        /// 从边界顶点和面索引构造Ngon
        /// </summary>
        /// <param name="boundaryVertexIndices">边界顶点索引</param>
        /// <param name="faceIndices">包含的面索引</param>
        public MeshNgon(IEnumerable<int> boundaryVertexIndices, IEnumerable<int> faceIndices)
        {
            _boundaryVertexIndices = new List<int>(boundaryVertexIndices);
            _faceIndices = new List<int>(faceIndices);
        }

        public bool Equals(MeshNgon? other)
        {
            if (other is null) return false;
            if (_boundaryVertexIndices.Count != other._boundaryVertexIndices.Count) return false;
            if (_faceIndices.Count != other._faceIndices.Count) return false;
            for (int i = 0; i < _boundaryVertexIndices.Count; i++)
            {
                if (_boundaryVertexIndices[i] != other._boundaryVertexIndices[i]) return false;
            }
            for (int i = 0; i < _faceIndices.Count; i++)
            {
                if (_faceIndices[i] != other._faceIndices[i]) return false;
            }
            return true;
        }

        public override bool Equals(object? obj) => Equals(obj as MeshNgon);

        public override int GetHashCode()
        {
            var hash = new HashCode();
            foreach (int idx in _boundaryVertexIndices)
                hash.Add(idx);
            foreach (int idx in _faceIndices)
                hash.Add(idx);
            return hash.ToHashCode();
        }
    }
}
