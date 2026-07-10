namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格顶点法线列表
    /// 管理网格顶点法线的集合，法线数量应与顶点数量一致
    /// </summary>
    public class MeshVertexNormalList : IList<Vector3d>, IReadOnlyList<Vector3d>
    {
        private readonly List<Vector3d> _normals;

        /// <summary>法线数量</summary>
        public int Count => _normals.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问法线
        /// </summary>
        /// <param name="index">法线索引</param>
        public Vector3d this[int index]
        {
            get => _normals[index];
            set => _normals[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshVertexNormalList() { _normals = new List<Vector3d>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshVertexNormalList(int capacity) { _normals = new List<Vector3d>(capacity); }

        /// <summary>
        /// 从法线集合构造
        /// </summary>
        /// <param name="normals">法线集合</param>
        public MeshVertexNormalList(IEnumerable<Vector3d> normals) { _normals = new List<Vector3d>(normals); }

        /// <summary>
        /// 添加法线，返回新法线的索引
        /// </summary>
        /// <param name="normal">法线向量</param>
        /// <returns>新法线的索引</returns>
        public int AddNormal(Vector3d normal)
        {
            _normals.Add(normal);
            return _normals.Count - 1;
        }

        void ICollection<Vector3d>.Add(Vector3d item) => _normals.Add(item);

        /// <summary>
        /// 批量添加法线
        /// </summary>
        /// <param name="normals">法线集合</param>
        public void AddRange(IEnumerable<Vector3d> normals) => _normals.AddRange(normals);

        /// <summary>
        /// 设置指定索引处的法线
        /// </summary>
        /// <param name="index">法线索引</param>
        /// <param name="normal">新的法线向量</param>
        public void SetNormal(int index, Vector3d normal)
        {
            if (index >= 0 && index < _normals.Count)
                _normals[index] = normal;
        }

        void IList<Vector3d>.Insert(int index, Vector3d item) => _normals.Insert(index, item);

        public void Clear() => _normals.Clear();
        public bool Contains(Vector3d item) => _normals.Contains(item);
        public void CopyTo(Vector3d[] array, int arrayIndex) => _normals.CopyTo(array, arrayIndex);
        public int IndexOf(Vector3d item) => _normals.IndexOf(item);
        public bool Remove(Vector3d item) => _normals.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _normals.Count) _normals.RemoveAt(index); }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() => _normals.TrimExcess();

        /// <summary>
        /// 按旧索引到新索引的映射重新排列法线，并移除映射为-1的项
        /// </summary>
        /// <param name="remap">旧索引到新索引的映射数组（-1表示移除）</param>
        public void RemapAndCompact(int[] remap)
        {
            if (_normals.Count == 0) return;
            if (remap.Length != _normals.Count) return;
            var newNormals = new List<Vector3d>(_normals.Count);
            for (int i = 0; i < remap.Length; i++)
            {
                if (remap[i] >= 0)
                {
                    int newIdx = remap[i];
                    while (newNormals.Count <= newIdx)
                        newNormals.Add(default);
                    newNormals[newIdx] = _normals[i];
                }
            }
            _normals.Clear();
            _normals.AddRange(newNormals);
        }

        public IEnumerator<Vector3d> GetEnumerator() => _normals.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _normals.GetEnumerator();
    }
}
