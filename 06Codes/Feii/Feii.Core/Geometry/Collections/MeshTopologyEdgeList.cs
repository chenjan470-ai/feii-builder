namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格拓扑边列表
    /// 管理网格的拓扑边信息，每条边由两个拓扑顶点索引定义
    /// </summary>
    public class MeshTopologyEdgeList : IList<(int V0, int V1)>, IReadOnlyList<(int V0, int V1)>
    {
        private readonly List<(int V0, int V1)> _edges;
        private readonly List<List<int>> _adjacentFaces;

        /// <summary>拓扑边数量</summary>
        public int Count => _edges.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问拓扑边
        /// </summary>
        /// <param name="index">边索引</param>
        public (int V0, int V1) this[int index]
        {
            get => _edges[index];
            set => _edges[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshTopologyEdgeList()
        {
            _edges = new List<(int V0, int V1)>();
            _adjacentFaces = new List<List<int>>();
        }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshTopologyEdgeList(int capacity)
        {
            _edges = new List<(int V0, int V1)>(capacity);
            _adjacentFaces = new List<List<int>>(capacity);
        }

        /// <summary>
        /// 获取边相邻的面索引列表
        /// </summary>
        /// <param name="edgeIndex">边索引</param>
        /// <returns>相邻面索引列表</returns>
        public IReadOnlyList<int> GetAdjacentFaces(int edgeIndex)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count)
                return Array.Empty<int>();
            return _adjacentFaces[edgeIndex];
        }

        /// <summary>
        /// 添加边相邻的面
        /// </summary>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="faceIndex">面索引</param>
        public void AddAdjacentFace(int edgeIndex, int faceIndex)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count) return;
            if (!_adjacentFaces[edgeIndex].Contains(faceIndex))
                _adjacentFaces[edgeIndex].Add(faceIndex);
        }

        /// <summary>
        /// 设置边相邻的面列表
        /// </summary>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="faceIndices">面索引列表</param>
        public void SetAdjacentFaces(int edgeIndex, IEnumerable<int> faceIndices)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count) return;
            _adjacentFaces[edgeIndex].Clear();
            _adjacentFaces[edgeIndex].AddRange(faceIndices);
        }

        /// <summary>判断边是否为裸露边（仅属于一个面）</summary>
        /// <param name="edgeIndex">边索引</param>
        public bool IsNakedEdge(int edgeIndex)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count) return false;
            return _adjacentFaces[edgeIndex].Count < 2;
        }

        /// <summary>判断边是否为内部边（属于两个面）</summary>
        /// <param name="edgeIndex">边索引</param>
        public bool IsInteriorEdge(int edgeIndex)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count) return false;
            return _adjacentFaces[edgeIndex].Count == 2;
        }

        /// <summary>判断边是否为非流形边（属于3个及以上面）</summary>
        /// <param name="edgeIndex">边索引</param>
        public bool IsNonManifoldEdge(int edgeIndex)
        {
            if (edgeIndex < 0 || edgeIndex >= _adjacentFaces.Count) return false;
            return _adjacentFaces[edgeIndex].Count > 2;
        }

        /// <summary>
        /// 添加拓扑边，返回新边的索引
        /// </summary>
        /// <param name="item">边（顶点索引对）</param>
        /// <returns>新边的索引</returns>
        public int AddEdge((int V0, int V1) item)
        {
            _edges.Add(item);
            _adjacentFaces.Add(new List<int>());
            return _edges.Count - 1;
        }

        void ICollection<(int V0, int V1)>.Add((int V0, int V1) item)
        {
            _edges.Add(item);
            _adjacentFaces.Add(new List<int>());
        }

        void IList<(int V0, int V1)>.Insert(int index, (int V0, int V1) item) => _edges.Insert(index, item);

        public void Clear() { _edges.Clear(); _adjacentFaces.Clear(); }
        public bool Contains((int V0, int V1) item) => _edges.Contains(item);
        public void CopyTo((int V0, int V1)[] array, int arrayIndex) => _edges.CopyTo(array, arrayIndex);
        public int IndexOf((int V0, int V1) item) => _edges.IndexOf(item);
        public bool Remove((int V0, int V1) item) => _edges.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _edges.Count) { _edges.RemoveAt(index); _adjacentFaces.RemoveAt(index); } }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() { _edges.TrimExcess(); _adjacentFaces.TrimExcess(); }

        public IEnumerator<(int V0, int V1)> GetEnumerator() => _edges.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _edges.GetEnumerator();
    }
}
