namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD顶点
    /// 对标 Rhino.Geometry.SubDVertex
    /// 支持顶点标签（Smooth/Crease/Corner/Dart）用于Catmull-Clark细分规则选择
    /// </summary>
    public class SubDVertex : SubDComponent
    {
        private int _vertexIndex = -1;
        private Point3d _location;
        private Vector3d _normal;
        private readonly List<int> _edgeIndices = new();
        private readonly List<int> _faceIndices = new();
        private SubDVertexTag _tag = SubDVertexTag.Smooth;

        /// <summary>顶点索引</summary>
        public int VertexIndex { get => _vertexIndex; internal set => _vertexIndex = value; }

        /// <summary>顶点位置</summary>
        public Point3d Location { get => _location; set => _location = value; }

        /// <summary>顶点法线</summary>
        public Vector3d Normal { get => _normal; set => _normal = value; }

        /// <summary>关联边索引列表</summary>
        public IReadOnlyList<int> EdgeIndices => _edgeIndices;

        /// <summary>关联面索引列表</summary>
        public IReadOnlyList<int> FaceIndices => _faceIndices;

        /// <summary>
        /// 顶点标签类型，控制细分时该顶点的位置计算规则
        /// Smooth: 内部平滑顶点，使用标准Catmull-Clark内部规则
        /// Crease: 位于折痕边上的非角点，使用边界规则
        /// Corner: 两条或多条折痕边的交点，保持不动
        /// Dart: 两条折痕边交汇的特殊顶点
        /// </summary>
        public SubDVertexTag Tag { get => _tag; set => _tag = value; }

        /// <summary>是否有效</summary>
        public override bool IsValid => _location.IsValid && _vertexIndex >= 0;

        /// <summary>顶点价（关联边数量）</summary>
        public int Valence => _edgeIndices.Count;

        /// <summary>是否为折痕顶点</summary>
        public bool IsCrease => _tag == SubDVertexTag.Crease;

        /// <summary>是否为角点（细分时保持不动）</summary>
        public bool IsCorner => _tag == SubDVertexTag.Corner;

        /// <summary>是否为边界顶点</summary>
        public bool IsBoundary => _tag == SubDVertexTag.Crease || _tag == SubDVertexTag.Corner;

        public SubDVertex(Point3d location)
        {
            _location = location;
            _normal = Vector3d.Zero;
        }

        /// <summary>设置该顶点为角点（细分时保持不动）</summary>
        public void SetCorner() => _tag = SubDVertexTag.Corner;

        /// <summary>设置该顶点为折痕顶点</summary>
        public void SetCrease() => _tag = SubDVertexTag.Crease;

        /// <summary>设置该顶点为飞镖点</summary>
        public void SetDart() => _tag = SubDVertexTag.Dart;

        /// <summary>清除特殊标签，恢复为平滑顶点</summary>
        public void ClearTag() => _tag = SubDVertexTag.Smooth;

        /// <summary>添加关联边索引</summary>
        internal void AddEdgeIndex(int edgeIndex)
        {
            if (!_edgeIndices.Contains(edgeIndex))
                _edgeIndices.Add(edgeIndex);
        }

        /// <summary>添加关联面索引</summary>
        internal void AddFaceIndex(int faceIndex)
        {
            if (!_faceIndices.Contains(faceIndex))
                _faceIndices.Add(faceIndex);
        }

        /// <summary>清除所有关联索引</summary>
        internal void ClearConnectivity()
        {
            _edgeIndices.Clear();
            _faceIndices.Clear();
        }
    }
}
