using Feii.Core.Geometry.SubDs;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// SubD边列表
    /// 管理SubDEdge对象的集合，提供标准列表操作
    /// 对标 Rhino.Geometry.Collections.SubDEdgeList
    /// </summary>
    public class SubDEdgeList : IList<SubDEdge>, IReadOnlyList<SubDEdge>
    {
        private readonly List<SubDEdge> _items;

        /// <summary>边数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问边
        /// </summary>
        /// <param name="index">边索引</param>
        public SubDEdge this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public SubDEdgeList() { _items = new List<SubDEdge>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public SubDEdgeList(int capacity) { _items = new List<SubDEdge>(capacity); }

        /// <summary>
        /// 添加边，返回新边
        /// </summary>
        /// <param name="startVertex">起始顶点索引</param>
        /// <param name="endVertex">终止顶点索引</param>
        /// <returns>新添加的边</returns>
        public SubDEdge AddEdge(int startVertex, int endVertex)
        {
            var edge = new SubDEdge(startVertex, endVertex) { EdgeIndex = _items.Count };
            _items.Add(edge);
            return edge;
        }

        void ICollection<SubDEdge>.Add(SubDEdge item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(SubDEdge item) => _items.Contains(item);
        public void CopyTo(SubDEdge[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(SubDEdge item) => _items.IndexOf(item);
        public void Insert(int index, SubDEdge item) => _items.Insert(index, item);
        public bool Remove(SubDEdge item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<SubDEdge> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
