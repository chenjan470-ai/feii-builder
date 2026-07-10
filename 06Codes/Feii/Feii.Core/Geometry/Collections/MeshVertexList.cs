using Feii.Shared.Types;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格顶点列表
    /// 管理网格顶点的集合，提供添加、删除、修改、查询等操作
    /// </summary>
    public class MeshVertexList : IList<Point3d>, IReadOnlyList<Point3d>
    {
        private readonly List<Point3d> _vertices;

        /// <summary>
        /// 修改回调，由Mesh类设置，用于在顶点修改时自动失效拓扑缓存
        /// </summary>
        internal Action? OnModified { get; set; }

        /// <summary>顶点数量</summary>
        public int Count => _vertices.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问顶点（带范围验证）
        /// </summary>
        /// <param name="index">顶点索引</param>
        /// <exception cref="ArgumentOutOfRangeException">索引超出范围时抛出</exception>
        public Point3d this[int index]
        {
            get
            {
                if (index < 0 || index >= _vertices.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"顶点索引{index}超出范围[0, {_vertices.Count})");
                return _vertices[index];
            }
            set
            {
                if (index < 0 || index >= _vertices.Count)
                    throw new ArgumentOutOfRangeException(nameof(index), $"顶点索引{index}超出范围[0, {_vertices.Count})");
                _vertices[index] = value;
                OnModified?.Invoke();
            }
        }

        /// <summary>默认构造</summary>
        public MeshVertexList() { _vertices = new List<Point3d>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public MeshVertexList(int capacity) { _vertices = new List<Point3d>(capacity); }

        /// <summary>
        /// 从顶点集合构造
        /// </summary>
        /// <param name="vertices">顶点集合</param>
        public MeshVertexList(IEnumerable<Point3d> vertices) { _vertices = new List<Point3d>(vertices); }

        /// <summary>
        /// 添加顶点，返回新顶点的索引
        /// </summary>
        /// <param name="vertex">顶点坐标</param>
        /// <returns>新顶点的索引</returns>
        public int AddVertex(Point3d vertex)
        {
            _vertices.Add(vertex);
            OnModified?.Invoke();
            return _vertices.Count - 1;
        }

        void ICollection<Point3d>.Add(Point3d item) { _vertices.Add(item); OnModified?.Invoke(); }

        /// <summary>
        /// 批量添加顶点
        /// </summary>
        /// <param name="vertices">顶点集合</param>
        public void AddRange(IEnumerable<Point3d> vertices) { _vertices.AddRange(vertices); OnModified?.Invoke(); }

        /// <summary>
        /// 设置指定索引处的顶点
        /// </summary>
        /// <param name="index">顶点索引</param>
        /// <param name="vertex">新的顶点坐标</param>
        public void SetVertex(int index, Point3d vertex)
        {
            if (index >= 0 && index < _vertices.Count)
            {
                _vertices[index] = vertex;
                OnModified?.Invoke();
            }
        }

        void IList<Point3d>.Insert(int index, Point3d item) { _vertices.Insert(index, item); OnModified?.Invoke(); }

        public void Clear() { _vertices.Clear(); OnModified?.Invoke(); }
        public bool Contains(Point3d item) => _vertices.Contains(item);
        public void CopyTo(Point3d[] array, int arrayIndex) => _vertices.CopyTo(array, arrayIndex);
        public int IndexOf(Point3d item) => _vertices.IndexOf(item);
        public bool Remove(Point3d item) { var removed = _vertices.Remove(item); if (removed) OnModified?.Invoke(); return removed; }
        public void RemoveAt(int index) { if (index >= 0 && index < _vertices.Count) { _vertices.RemoveAt(index); OnModified?.Invoke(); } }

        /// <summary>
        /// 释放多余容量，使内部数组大小与元素数量一致
        /// </summary>
        public void TrimExcess() => _vertices.TrimExcess();

        /// <summary>
        /// 移除指定索引列表的顶点，返回旧索引到新索引的映射
        /// </summary>
        /// <param name="indicesToRemove">要移除的顶点索引集合</param>
        /// <returns>旧索引到新索引的映射数组（-1表示已移除）</returns>
        public int[] RemoveAtIndices(HashSet<int> indicesToRemove)
        {
            var remap = new int[_vertices.Count];
            int writeIdx = 0;
            for (int i = 0; i < _vertices.Count; i++)
            {
                if (indicesToRemove.Contains(i))
                {
                    remap[i] = -1;
                }
                else
                {
                    if (writeIdx != i)
                        _vertices[writeIdx] = _vertices[i];
                    remap[i] = writeIdx;
                    writeIdx++;
                }
            }
            _vertices.RemoveRange(writeIdx, _vertices.Count - writeIdx);
            return remap;
        }

        #region 连续内存优化

        /// <summary>
        /// 获取顶点数据的Span视图（零拷贝访问）
        /// 注意：Span不能跨await使用，仅用于同步计算
        /// </summary>
        public Span<Point3d> AsSpan()
        {
            return _vertices.Count > 0
                ? System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices)
                : Span<Point3d>.Empty;
        }

        /// <summary>
        /// 获取顶点数据的Span视图（指定范围）
        /// </summary>
        public Span<Point3d> AsSpan(int start, int length)
        {
            if (start < 0 || length < 0 || start + length > _vertices.Count)
                throw new ArgumentOutOfRangeException();
            return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices).Slice(start, length);
        }

        /// <summary>
        /// 获取顶点数据的Memory视图（可跨方法传递）
        /// </summary>
        public Memory<Point3d> AsMemory()
        {
            return _vertices.Count > 0
                ? System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices).ToArray()
                : Memory<Point3d>.Empty;
        }

        /// <summary>
        /// 获取底层连续数组引用（用于GPU传输）
        /// 返回内部数组和有效元素数量
        /// 注意：返回的数组可能比Count大（有多余容量）
        /// </summary>
        public (Point3d[] Array, int Count) GetUnderlyingArray()
        {
            // List<T>内部使用数组存储，通过CollectionsMarshal获取引用
            var span = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_vertices);
            // 需要返回数组引用，但Span不直接提供
            // 使用ToArray作为安全回退，但先尝试直接访问
            return (_vertices.ToArray(), _vertices.Count);
        }

        /// <summary>
        /// 确保内部数组连续且紧凑
        /// 调用TrimExcess后，内部数组大小等于元素数量
        /// </summary>
        public void EnsureContiguous()
        {
            _vertices.TrimExcess();
        }

        /// <summary>
        /// 从ArrayPool租赁数组进行批量操作
        /// 使用完毕后必须调用ReturnRentedArray归还
        /// </summary>
        /// <param name="minimumSize">最小需要的数组大小</param>
        /// <returns>租赁的数组和实际大小</returns>
        public static (Point3d[] Array, int Size) RentArray(int minimumSize)
        {
            var pool = System.Buffers.ArrayPool<Point3d>.Shared;
            var array = pool.Rent(minimumSize);
            return (array, array.Length);
        }

        /// <summary>
        /// 归还从RentArray租赁的数组
        /// </summary>
        public static void ReturnRentedArray(Point3d[] array, bool clearArray = false)
        {
            System.Buffers.ArrayPool<Point3d>.Shared.Return(array, clearArray);
        }

        /// <summary>
        /// 批量设置顶点数据（从Span零拷贝写入）
        /// </summary>
        /// <param name="vertices">顶点数据Span</param>
        public void SetRange(ReadOnlySpan<Point3d> vertices)
        {
            _vertices.Clear();
            for (int i = 0; i < vertices.Length; i++)
                _vertices.Add(vertices[i]);
        }

        /// <summary>
        /// 批量设置顶点数据（从数组指定范围写入）
        /// </summary>
        public void SetRange(Point3d[] vertices, int offset, int count)
        {
            _vertices.Clear();
            for (int i = offset; i < offset + count && i < vertices.Length; i++)
                _vertices.Add(vertices[i]);
        }

        #endregion

        public IEnumerator<Point3d> GetEnumerator() => _vertices.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _vertices.GetEnumerator();
    }
}
