namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格拓扑顶点列表
    /// 管理网格的拓扑顶点（合并重复顶点后的唯一顶点）
    /// 拓扑顶点与几何顶点不同：共享位置的多个几何顶点对应一个拓扑顶点
    /// </summary>
    public class MeshTopologyVertexList : IList<Point3d>, IReadOnlyList<Point3d>
    {
        private readonly List<Point3d> _topologyVertices;
        private readonly List<List<int>> _meshVertexIndices;

        /// <summary>拓扑顶点数量</summary>
        public int Count => _topologyVertices.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问拓扑顶点
        /// </summary>
        /// <param name="index">拓扑顶点索引</param>
        public Point3d this[int index]
        {
            get => _topologyVertices[index];
            set => _topologyVertices[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshTopologyVertexList()
        {
            _topologyVertices = new List<Point3d>();
            _meshVertexIndices = new List<List<int>>();
        }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshTopologyVertexList(int capacity)
        {
            _topologyVertices = new List<Point3d>(capacity);
            _meshVertexIndices = new List<List<int>>(capacity);
        }

        /// <summary>
        /// 获取拓扑顶点对应的几何顶点索引列表
        /// </summary>
        /// <param name="topologyVertexIndex">拓扑顶点索引</param>
        /// <returns>对应的几何顶点索引列表</returns>
        public IReadOnlyList<int> GetMeshVertexIndices(int topologyVertexIndex)
        {
            if (topologyVertexIndex < 0 || topologyVertexIndex >= _meshVertexIndices.Count)
                return Array.Empty<int>();
            return _meshVertexIndices[topologyVertexIndex];
        }

        /// <summary>
        /// 添加拓扑顶点，返回新拓扑顶点的索引
        /// </summary>
        /// <param name="vertex">拓扑顶点坐标</param>
        /// <param name="meshVertexIndex">对应的几何顶点索引</param>
        /// <returns>新拓扑顶点的索引</returns>
        public int AddTopologyVertex(Point3d vertex, int meshVertexIndex)
        {
            _topologyVertices.Add(vertex);
            _meshVertexIndices.Add(new List<int> { meshVertexIndex });
            return _topologyVertices.Count - 1;
        }

        void ICollection<Point3d>.Add(Point3d item)
        {
            _topologyVertices.Add(item);
            _meshVertexIndices.Add(new List<int>());
        }

        void IList<Point3d>.Insert(int index, Point3d item) => _topologyVertices.Insert(index, item);

        public void Clear() { _topologyVertices.Clear(); _meshVertexIndices.Clear(); }
        public bool Contains(Point3d item) => _topologyVertices.Contains(item);
        public void CopyTo(Point3d[] array, int arrayIndex) => _topologyVertices.CopyTo(array, arrayIndex);
        public int IndexOf(Point3d item) => _topologyVertices.IndexOf(item);
        public bool Remove(Point3d item) => _topologyVertices.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _topologyVertices.Count) { _topologyVertices.RemoveAt(index); _meshVertexIndices.RemoveAt(index); } }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() { _topologyVertices.TrimExcess(); _meshVertexIndices.TrimExcess(); }

        public IEnumerator<Point3d> GetEnumerator() => _topologyVertices.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _topologyVertices.GetEnumerator();
    }
}
