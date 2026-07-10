namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格纹理坐标列表
    /// 管理网格纹理坐标的集合，每个顶点对应一个UV坐标
    /// </summary>
    public class MeshTextureCoordinateList : IList<Point2d>, IReadOnlyList<Point2d>
    {
        private readonly List<Point2d> _coordinates;

        /// <summary>纹理坐标数量</summary>
        public int Count => _coordinates.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问纹理坐标
        /// </summary>
        /// <param name="index">纹理坐标索引</param>
        public Point2d this[int index]
        {
            get => _coordinates[index];
            set => _coordinates[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshTextureCoordinateList() { _coordinates = new List<Point2d>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshTextureCoordinateList(int capacity) { _coordinates = new List<Point2d>(capacity); }

        /// <summary>
        /// 从纹理坐标集合构造
        /// </summary>
        /// <param name="coordinates">纹理坐标集合</param>
        public MeshTextureCoordinateList(IEnumerable<Point2d> coordinates) { _coordinates = new List<Point2d>(coordinates); }

        /// <summary>
        /// 添加纹理坐标，返回新纹理坐标的索引
        /// </summary>
        /// <param name="tc">纹理坐标</param>
        /// <returns>新纹理坐标的索引</returns>
        public int AddTextureCoordinate(Point2d tc)
        {
            _coordinates.Add(tc);
            return _coordinates.Count - 1;
        }

        void ICollection<Point2d>.Add(Point2d item) => _coordinates.Add(item);

        /// <summary>
        /// 批量添加纹理坐标
        /// </summary>
        /// <param name="coordinates">纹理坐标集合</param>
        public void AddRange(IEnumerable<Point2d> coordinates) => _coordinates.AddRange(coordinates);

        /// <summary>
        /// 设置指定索引处的纹理坐标
        /// </summary>
        /// <param name="index">纹理坐标索引</param>
        /// <param name="tc">新的纹理坐标</param>
        public void SetTextureCoordinate(int index, Point2d tc)
        {
            if (index >= 0 && index < _coordinates.Count)
                _coordinates[index] = tc;
        }

        void IList<Point2d>.Insert(int index, Point2d item) => _coordinates.Insert(index, item);

        public void Clear() => _coordinates.Clear();
        public bool Contains(Point2d item) => _coordinates.Contains(item);
        public void CopyTo(Point2d[] array, int arrayIndex) => _coordinates.CopyTo(array, arrayIndex);
        public int IndexOf(Point2d item) => _coordinates.IndexOf(item);
        public bool Remove(Point2d item) => _coordinates.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _coordinates.Count) _coordinates.RemoveAt(index); }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() => _coordinates.TrimExcess();

        /// <summary>
        /// 按旧索引到新索引的映射重新排列纹理坐标，并移除映射为-1的项
        /// </summary>
        /// <param name="remap">旧索引到新索引的映射数组（-1表示移除）</param>
        public void RemapAndCompact(int[] remap)
        {
            if (_coordinates.Count == 0) return;
            if (remap.Length != _coordinates.Count) return;
            var newCoords = new List<Point2d>(_coordinates.Count);
            for (int i = 0; i < remap.Length; i++)
            {
                if (remap[i] >= 0)
                {
                    int newIdx = remap[i];
                    while (newCoords.Count <= newIdx)
                        newCoords.Add(default);
                    newCoords[newIdx] = _coordinates[i];
                }
            }
            _coordinates.Clear();
            _coordinates.AddRange(newCoords);
        }

        public IEnumerator<Point2d> GetEnumerator() => _coordinates.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _coordinates.GetEnumerator();
    }
}
