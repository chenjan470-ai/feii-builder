namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD边
    /// 对标 Rhino.Geometry.SubDEdge
    /// 支持边标签（Smooth/Crease）和半尖锐边权重
    /// </summary>
    public class SubDEdge : SubDComponent
    {
        private int _edgeIndex = -1;
        private int _startVertex;
        private int _endVertex;
        private readonly List<int> _faceIndices = new();
        private SubDEdgeTag _tag = SubDEdgeTag.Smooth;
        private double _sharpness;

        /// <summary>边索引</summary>
        public int EdgeIndex { get => _edgeIndex; internal set => _edgeIndex = value; }

        /// <summary>起始顶点索引</summary>
        public int StartVertex { get => _startVertex; set => _startVertex = value; }

        /// <summary>终止顶点索引</summary>
        public int EndVertex { get => _endVertex; set => _endVertex = value; }

        /// <summary>关联面索引列表</summary>
        public IReadOnlyList<int> FaceIndices => _faceIndices;

        /// <summary>
        /// 边标签类型，控制细分行为
        /// Smooth: 标准Catmull-Clark平滑
        /// Crease: 折痕边（无限尖锐），新顶点取中点
        /// </summary>
        public SubDEdgeTag Tag { get => _tag; set => _tag = value; }

        /// <summary>
        /// 半尖锐边锐度值 (0.0=完全光滑, 1.0=完全尖锐)
        /// 仅在Tag为Smooth时有效，用于半尖锐边效果
        /// 参考RhinoCommon的SubDEdge.Sharpness属性和OpenSubdiv的Semi-sharp Creases
        /// </summary>
        public double Sharpness { get => _sharpness; set => _sharpness = value; }

        /// <summary>是否有效</summary>
        public override bool IsValid => _edgeIndex >= 0 && _startVertex >= 0 && _endVertex >= 0;

        /// <summary>是否为折痕边</summary>
        public bool IsCrease => _tag == SubDEdgeTag.Crease;

        /// <summary>是否为边界边（仅属于一个面）</summary>
        public bool IsBoundary => _faceIndices.Count <= 1;

        public SubDEdge(int startVertex, int endVertex)
        {
            _startVertex = startVertex;
            _endVertex = endVertex;
        }

        /// <summary>设置该边为折痕边</summary>
        public void SetCrease()
        {
            _tag = SubDEdgeTag.Crease;
            _sharpness = 1.0;
        }

        /// <summary>
        /// 设置该边为半尖锐边
        /// 锐度值控制尖锐程度：0.0=光滑, 1.0=完全尖锐(等同于Crease)
        /// </summary>
        public void SetSharpness(double sharpness)
        {
            _sharpness = Math.Max(0.0, Math.Min(1.0, sharpness));
            if (_sharpness >= 1.0)
            {
                _tag = SubDEdgeTag.Crease;
                _sharpness = 1.0;
            }
            else if (_sharpness > 0.0)
            {
                _tag = SubDEdgeTag.Smooth;
            }
            else
            {
                _tag = SubDEdgeTag.Smooth;
                _sharpness = 0.0;
            }
        }

        /// <summary>清除边的特殊标签，恢复为光滑边</summary>
        public void ClearTag()
        {
            _tag = SubDEdgeTag.Smooth;
            _sharpness = 0.0;
        }

        /// <summary>获取另一个端点索引</summary>
        public int GetOtherVertex(int vertexIndex) =>
            _startVertex == vertexIndex ? _endVertex : _startVertex;

        /// <summary>添加关联面索引</summary>
        internal void AddFaceIndex(int faceIndex)
        {
            if (!_faceIndices.Contains(faceIndex))
                _faceIndices.Add(faceIndex);
        }

        /// <summary>清除关联面索引</summary>
        internal void ClearConnectivity()
        {
            _faceIndices.Clear();
        }
    }
}
