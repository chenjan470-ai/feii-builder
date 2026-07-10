namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD面
    /// 对标 Rhino.Geometry.SubDFace
    /// 支持任意边数的多边形面
    /// </summary>
    public class SubDFace : SubDComponent
    {
        private int _faceIndex = -1;
        private readonly List<int> _edgeIndices;
        private readonly List<int> _vertexIndices;

        /// <summary>面索引</summary>
        public int FaceIndex { get => _faceIndex; internal set => _faceIndex = value; }

        /// <summary>关联边索引列表</summary>
        public IReadOnlyList<int> EdgeIndices => _edgeIndices;

        /// <summary>关联顶点索引列表</summary>
        public IReadOnlyList<int> VertexIndices => _vertexIndices;

        /// <summary>是否有效</summary>
        public override bool IsValid => _faceIndex >= 0 && _edgeIndices.Count >= 3;

        /// <summary>边的数量</summary>
        public int EdgeCount => _edgeIndices.Count;

        public SubDFace(IEnumerable<int> edgeIndices)
        {
            _edgeIndices = new List<int>(edgeIndices);
            _vertexIndices = new List<int>();
        }

        /// <summary>设置顶点索引列表</summary>
        internal void SetVertexIndices(IEnumerable<int> vertexIndices)
        {
            _vertexIndices.Clear();
            _vertexIndices.AddRange(vertexIndices);
        }
    }
}
