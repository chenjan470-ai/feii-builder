using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格面列表基类
    /// 管理网格面的集合，支持三角面、四边面和Ngon面的混合存储
    /// 派生类可提供类型安全的访问（TriFaceList、QuadFaceList）
    /// </summary>
    public class MeshFaceList : IList<MeshFace>, IReadOnlyList<MeshFace>
    {
        /// <summary>
        /// 内部面存储，protected 以便派生类访问
        /// </summary>
        protected readonly List<MeshFace> _faces;

        /// <summary>
        /// 修改回调，由Mesh类设置，用于在面修改时自动失效拓扑缓存
        /// </summary>
        internal Action? OnModified { get; set; }

        /// <summary>面数量</summary>
        public virtual int Count => _faces.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问面（带范围验证）
        /// </summary>
        /// <param name="index">面索引</param>
        /// <exception cref="ArgumentOutOfRangeException">索引超出范围时抛出</exception>
        public virtual MeshFace this[int index]
        {
            get
            {
                if (index < 0 || index >= _faces.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"面索引{index}超出范围[0, {_faces.Count})");
                return _faces[index];
            }
            set
            {
                if (index < 0 || index >= _faces.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"面索引{index}超出范围[0, {_faces.Count})");
                _faces[index] = value;
                OnModified?.Invoke();
            }
        }

        /// <summary>默认构造</summary>
        public MeshFaceList() { _faces = new List<MeshFace>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshFaceList(int capacity) { _faces = new List<MeshFace>(capacity); }

        /// <summary>
        /// 从面集合构造
        /// </summary>
        /// <param name="faces">面集合</param>
        public MeshFaceList(IEnumerable<MeshFace> faces) { _faces = new List<MeshFace>(faces); }

        /// <summary>
        /// 添加面，返回新面的索引
        /// </summary>
        /// <param name="face">网格面</param>
        /// <returns>新面的索引</returns>
        public virtual int AddFace(MeshFace face)
        {
            _faces.Add(face);
            OnModified?.Invoke();
            return _faces.Count - 1;
        }

        void ICollection<MeshFace>.Add(MeshFace item) { _faces.Add(item); OnModified?.Invoke(); }

        /// <summary>
        /// 添加三角面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <returns>新面的索引</returns>
        public virtual int AddTriFace(int v0, int v1, int v2)
        {
            _faces.Add(new TriFace(v0, v1, v2));
            OnModified?.Invoke();
            return _faces.Count - 1;
        }

        /// <summary>
        /// 添加三角面（简化方法名）
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <returns>新面的索引</returns>
        public virtual int AddFace(int v0, int v1, int v2)
        {
            return AddTriFace(v0, v1, v2);
        }

        /// <summary>
        /// 添加四边面
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <param name="v3">第3个顶点索引</param>
        /// <returns>新面的索引</returns>
        public virtual int AddQuadFace(int v0, int v1, int v2, int v3)
        {
            _faces.Add(new QuadFace(v0, v1, v2, v3));
            OnModified?.Invoke();
            return _faces.Count - 1;
        }

        /// <summary>
        /// 添加四边面（简化方法名）
        /// </summary>
        /// <param name="v0">第0个顶点索引</param>
        /// <param name="v1">第1个顶点索引</param>
        /// <param name="v2">第2个顶点索引</param>
        /// <param name="v3">第3个顶点索引</param>
        /// <returns>新面的索引</returns>
        public virtual int AddFace(int v0, int v1, int v2, int v3)
        {
            return AddQuadFace(v0, v1, v2, v3);
        }

        /// <summary>
        /// 批量添加面
        /// </summary>
        /// <param name="faces">面集合</param>
        public virtual void AddRange(IEnumerable<MeshFace> faces) { _faces.AddRange(faces); OnModified?.Invoke(); }

        /// <summary>
        /// 设置指定索引处的面
        /// </summary>
        /// <param name="index">面索引</param>
        /// <param name="face">新的面</param>
        public virtual void SetFace(int index, MeshFace face)
        {
            if (index >= 0 && index < _faces.Count)
            {
                _faces[index] = face;
                OnModified?.Invoke();
            }
        }

        /// <summary>三角形面数量</summary>
        public virtual int TriCount => _faces.Count(f => f.IsTriangle);

        /// <summary>四边形面数量</summary>
        public virtual int QuadCount => _faces.Count(f => f.IsQuad);

        /// <summary>Ngon面数量</summary>
        public virtual int NgonCount => _faces.Count(f => f.IsNgon);

        void IList<MeshFace>.Insert(int index, MeshFace item) { _faces.Insert(index, item); OnModified?.Invoke(); }

        public virtual void Clear() { _faces.Clear(); OnModified?.Invoke(); }
        public bool Contains(MeshFace item) => _faces.Contains(item);
        public void CopyTo(MeshFace[] array, int arrayIndex) => _faces.CopyTo(array, arrayIndex);
        public int IndexOf(MeshFace item) => _faces.IndexOf(item);
        public bool Remove(MeshFace item) { var removed = _faces.Remove(item); if (removed) OnModified?.Invoke(); return removed; }
        public virtual void RemoveAt(int index) { if (index >= 0 && index < _faces.Count) { _faces.RemoveAt(index); OnModified?.Invoke(); } }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public virtual void TrimExcess() => _faces.TrimExcess();

        public virtual IEnumerator<MeshFace> GetEnumerator() => _faces.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _faces.GetEnumerator();
    }
}
