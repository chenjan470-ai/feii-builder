using Feii.Shared.Types;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格顶点颜色列表
    /// 管理网格顶点颜色的集合，颜色数量应与顶点数量一致
    /// </summary>
    public class MeshVertexColorList : IList<Color>, IReadOnlyList<Color>
    {
        private readonly List<Color> _colors;

        /// <summary>颜色数量</summary>
        public int Count => _colors.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问颜色
        /// </summary>
        /// <param name="index">颜色索引</param>
        public Color this[int index]
        {
            get => _colors[index];
            set => _colors[index] = value;
        }

        /// <summary>默认构造</summary>
        public MeshVertexColorList() { _colors = new List<Color>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshVertexColorList(int capacity) { _colors = new List<Color>(capacity); }

        /// <summary>
        /// 从颜色集合构造
        /// </summary>
        /// <param name="colors">颜色集合</param>
        public MeshVertexColorList(IEnumerable<Color> colors) { _colors = new List<Color>(colors); }

        /// <summary>
        /// 添加颜色，返回新颜色的索引
        /// </summary>
        /// <param name="color">顶点颜色</param>
        /// <returns>新颜色的索引</returns>
        public int AddColor(Color color)
        {
            _colors.Add(color);
            return _colors.Count - 1;
        }

        void ICollection<Color>.Add(Color item) => _colors.Add(item);

        /// <summary>
        /// 批量添加颜色
        /// </summary>
        /// <param name="colors">颜色集合</param>
        public void AddRange(IEnumerable<Color> colors) => _colors.AddRange(colors);

        void IList<Color>.Insert(int index, Color item) => _colors.Insert(index, item);

        public void Clear() => _colors.Clear();
        public bool Contains(Color item) => _colors.Contains(item);
        public void CopyTo(Color[] array, int arrayIndex) => _colors.CopyTo(array, arrayIndex);
        public int IndexOf(Color item) => _colors.IndexOf(item);
        public bool Remove(Color item) => _colors.Remove(item);
        public void RemoveAt(int index) { if (index >= 0 && index < _colors.Count) _colors.RemoveAt(index); }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() => _colors.TrimExcess();

        /// <summary>
        /// 按旧索引到新索引的映射重新排列颜色，并移除映射为-1的项
        /// </summary>
        /// <param name="remap">旧索引到新索引的映射数组（-1表示移除）</param>
        public void RemapAndCompact(int[] remap)
        {
            if (_colors.Count == 0) return;
            if (remap.Length != _colors.Count) return;
            var newColors = new List<Color>(_colors.Count);
            for (int i = 0; i < remap.Length; i++)
            {
                if (remap[i] >= 0)
                {
                    int newIdx = remap[i];
                    while (newColors.Count <= newIdx)
                        newColors.Add(default);
                    newColors[newIdx] = _colors[i];
                }
            }
            _colors.Clear();
            _colors.AddRange(newColors);
        }

        public IEnumerator<Color> GetEnumerator() => _colors.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _colors.GetEnumerator();
    }
}
