using Feii.Core.Geometry.SubDs;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// SubD顶点列表
    /// 管理SubDVertex对象的集合，提供标准列表操作
    /// 对标 Rhino.Geometry.Collections.SubDVertexList
    /// </summary>
    public class SubDVertexList : IList<SubDVertex>, IReadOnlyList<SubDVertex>
    {
        private readonly List<SubDVertex> _items;

        /// <summary>顶点数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问顶点
        /// </summary>
        /// <param name="index">顶点索引</param>
        public SubDVertex this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public SubDVertexList() { _items = new List<SubDVertex>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public SubDVertexList(int capacity) { _items = new List<SubDVertex>(capacity); }

        /// <summary>
        /// 添加顶点，返回新顶点
        /// </summary>
        /// <param name="location">顶点位置</param>
        /// <returns>新添加的顶点</returns>
        public SubDVertex AddVertex(Point3d location)
        {
            var vertex = new SubDVertex(location) { VertexIndex = _items.Count };
            _items.Add(vertex);
            return vertex;
        }

        void ICollection<SubDVertex>.Add(SubDVertex item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(SubDVertex item) => _items.Contains(item);
        public void CopyTo(SubDVertex[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(SubDVertex item) => _items.IndexOf(item);
        public void Insert(int index, SubDVertex item) => _items.Insert(index, item);
        public bool Remove(SubDVertex item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<SubDVertex> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
