using Feii.Core.Geometry.SubDs;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// SubD面列表
    /// 管理SubDFace对象的集合，提供标准列表操作
    /// 对标 Rhino.Geometry.Collections.SubDFaceList
    /// </summary>
    public class SubDFaceList : IList<SubDFace>, IReadOnlyList<SubDFace>
    {
        private readonly List<SubDFace> _items;

        /// <summary>面数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问面
        /// </summary>
        /// <param name="index">面索引</param>
        public SubDFace this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public SubDFaceList() { _items = new List<SubDFace>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public SubDFaceList(int capacity) { _items = new List<SubDFace>(capacity); }

        /// <summary>
        /// 添加面，返回新面
        /// </summary>
        /// <param name="edgeIndices">边索引集合</param>
        /// <returns>新添加的面</returns>
        public SubDFace AddFace(IEnumerable<int> edgeIndices)
        {
            var face = new SubDFace(edgeIndices) { FaceIndex = _items.Count };
            _items.Add(face);
            return face;
        }

        void ICollection<SubDFace>.Add(SubDFace item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(SubDFace item) => _items.Contains(item);
        public void CopyTo(SubDFace[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(SubDFace item) => _items.IndexOf(item);
        public void Insert(int index, SubDFace item) => _items.Insert(index, item);
        public bool Remove(SubDFace item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<SubDFace> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
