using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 三角形面列表
    /// 继承 MeshFaceList，管理纯三角网格的面集合
    /// 仅包含 TriFace，提供类型安全的访问
    /// </summary>
    public class TriFaceList : MeshFaceList, IList<TriFace>, IReadOnlyList<TriFace>
    {
        /// <summary>是否只读</summary>
        public new bool IsReadOnly => false;

        /// <summary>
        /// 索引访问三角面（类型安全）
        /// </summary>
        /// <param name="index">面索引</param>
        public new TriFace this[int index]
        {
            get => (TriFace)_faces[index];
            set => _faces[index] = value;
        }

        /// <summary>默认构造</summary>
        public TriFaceList() : base() { }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public TriFaceList(int capacity) : base(capacity) { }

        /// <summary>
        /// 从三角面集合构造
        /// </summary>
        /// <param name="faces">三角面集合</param>
        public TriFaceList(IEnumerable<TriFace> faces) : base(faces) { }

        /// <summary>
        /// 添加三角面，返回新面的索引
        /// </summary>
        /// <param name="face">三角面</param>
        /// <returns>新面的索引</returns>
        public int AddFace(TriFace face)
        {
            _faces.Add(face);
            return _faces.Count - 1;
        }

        void ICollection<TriFace>.Add(TriFace item) => _faces.Add(item);

        /// <summary>
        /// 从3个顶点索引添加三角面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <returns>新面的索引</returns>
        public override int AddFace(int v0, int v1, int v2)
        {
            _faces.Add(new TriFace(v0, v1, v2));
            return _faces.Count - 1;
        }

        /// <summary>
        /// 批量添加三角面
        /// </summary>
        /// <param name="faces">三角面集合</param>
        public void AddRange(IEnumerable<TriFace> faces) => _faces.AddRange(faces);

        void IList<TriFace>.Insert(int index, TriFace item) => _faces.Insert(index, item);

        public new void Clear() => _faces.Clear();
        public bool Contains(TriFace item) => _faces.Contains(item);
        public void CopyTo(TriFace[] array, int arrayIndex) => _faces.CopyTo(array, arrayIndex);
        public int IndexOf(TriFace item) => _faces.IndexOf(item);
        public bool Remove(TriFace item) => _faces.Remove(item);
        public new void RemoveAt(int index) { if (index >= 0 && index < _faces.Count) _faces.RemoveAt(index); }
        
        /// <summary>
        /// 三角形面数量（全部为三角形）
        /// </summary>
        public new int TriCount => _faces.Count;

        /// <summary>
        /// 四边形面数量（始终为0）
        /// </summary>
        public new int QuadCount => 0;

        /// <summary>
        /// Ngon面数量（始终为0）
        /// </summary>
        public new int NgonCount => 0;

        public new IEnumerator<TriFace> GetEnumerator()
        {
            foreach (var face in _faces)
                yield return (TriFace)face;
        }
    }
}