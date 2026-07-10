using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 四边形面列表
    /// 继承 MeshFaceList，管理纯四边形网格的面集合
    /// 仅包含 QuadFace，提供类型安全的访问
    /// </summary>
    public class QuadFaceList : MeshFaceList, IList<QuadFace>, IReadOnlyList<QuadFace>
    {
        /// <summary>是否只读</summary>
        public new bool IsReadOnly => false;

        /// <summary>
        /// 索引访问四边面（类型安全）
        /// </summary>
        /// <param name="index">面索引</param>
        public new QuadFace this[int index]
        {
            get => (QuadFace)_faces[index];
            set => _faces[index] = value;
        }

        /// <summary>默认构造</summary>
        public QuadFaceList() : base() { }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public QuadFaceList(int capacity) : base(capacity) { }

        /// <summary>
        /// 从四边面集合构造
        /// </summary>
        /// <param name="faces">四边面集合</param>
        public QuadFaceList(IEnumerable<QuadFace> faces) : base(faces) { }

        /// <summary>
        /// 添加四边面，返回新面的索引
        /// </summary>
        /// <param name="face">四边面</param>
        /// <returns>新面的索引</returns>
        public int AddFace(QuadFace face)
        {
            _faces.Add(face);
            return _faces.Count - 1;
        }

        void ICollection<QuadFace>.Add(QuadFace item) => _faces.Add(item);

        /// <summary>
        /// 从4个顶点索引添加四边面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <param name="v3">第3个顶点索引</param>
        /// <returns>新面的索引</returns>
        public override int AddFace(int v0, int v1, int v2, int v3)
        {
            _faces.Add(new QuadFace(v0, v1, v2, v3));
            return _faces.Count - 1;
        }

        /// <summary>
        /// 批量添加四边面
        /// </summary>
        /// <param name="faces">四边面集合</param>
        public void AddRange(IEnumerable<QuadFace> faces) => _faces.AddRange(faces);

        void IList<QuadFace>.Insert(int index, QuadFace item) => _faces.Insert(index, item);

        public new void Clear() => _faces.Clear();
        public bool Contains(QuadFace item) => _faces.Contains(item);
        public void CopyTo(QuadFace[] array, int arrayIndex) => _faces.CopyTo(array, arrayIndex);
        public int IndexOf(QuadFace item) => _faces.IndexOf(item);
        public bool Remove(QuadFace item) => _faces.Remove(item);
        public new void RemoveAt(int index) { if (index >= 0 && index < _faces.Count) _faces.RemoveAt(index); }

        /// <summary>
        /// 三角形面数量（始终为0）
        /// </summary>
        public new int TriCount => 0;

        /// <summary>
        /// 四边形面数量（全部为四边形）
        /// </summary>
        public new int QuadCount => _faces.Count;

        /// <summary>
        /// Ngon面数量（始终为0）
        /// </summary>
        public new int NgonCount => 0;

        public new IEnumerator<QuadFace> GetEnumerator()
        {
            foreach (var face in _faces)
                yield return (QuadFace)face;
        }
    }
}