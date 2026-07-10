using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格Ngon列表
    /// 管理网格Ngon的集合，Ngon是由多个面组成的复合多边形区域
    /// </summary>
    public class MeshNgonList : IList<MeshNgon>, IReadOnlyList<MeshNgon>
    {
        private readonly List<MeshNgon> _ngons;

        /// <summary>Ngon数量</summary>
        public int Count => _ngons.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问Ngon
        /// </summary>
        /// <param name="index">Ngon索引</param>
        public MeshNgon this[int index]
        {
            get => _ngons[index];
            set => _ngons[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshNgonList() { _ngons = new List<MeshNgon>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshNgonList(int capacity) { _ngons = new List<MeshNgon>(capacity); }

        /// <summary>
        /// 从Ngon集合构造
        /// </summary>
        /// <param name="ngons">Ngon集合</param>
        public MeshNgonList(IEnumerable<MeshNgon> ngons) { _ngons = new List<MeshNgon>(ngons); }

        /// <summary>
        /// 添加Ngon，返回新Ngon的索引
        /// </summary>
        /// <param name="ngon">网格Ngon</param>
        /// <returns>新Ngon的索引</returns>
        public int AddNgon(MeshNgon ngon)
        {
            _ngons.Add(ngon);
            return _ngons.Count - 1;
        }

        void ICollection<MeshNgon>.Add(MeshNgon item) => _ngons.Add(item);

        /// <summary>
        /// 从边界顶点和面索引创建并添加Ngon
        /// </summary>
        /// <param name="boundaryVertexIndices">边界顶点索引</param>
        /// <param name="faceIndices">包含的面索引</param>
        /// <returns>新Ngon的索引</returns>
        public int AddNgonFromIndices(IEnumerable<int> boundaryVertexIndices, IEnumerable<int> faceIndices)
        {
            var ngon = new MeshNgon(boundaryVertexIndices, faceIndices);
            _ngons.Add(ngon);
            return _ngons.Count - 1;
        }

        /// <summary>
        /// 批量添加Ngon
        /// </summary>
        /// <param name="ngons">Ngon集合</param>
        public void AddRange(IEnumerable<MeshNgon> ngons) => _ngons.AddRange(ngons);

        void IList<MeshNgon>.Insert(int index, MeshNgon item) => _ngons.Insert(index, item);

        public void Clear() => _ngons.Clear();
        public bool Contains(MeshNgon item) => _ngons.Contains(item);
        public void CopyTo(MeshNgon[] array, int arrayIndex) => _ngons.CopyTo(array, arrayIndex);
        public int IndexOf(MeshNgon item) => _ngons.IndexOf(item);
        public bool Remove(MeshNgon item) => _ngons.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _ngons.Count) _ngons.RemoveAt(index); }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() => _ngons.TrimExcess();

        public IEnumerator<MeshNgon> GetEnumerator() => _ngons.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _ngons.GetEnumerator();
    }
}
