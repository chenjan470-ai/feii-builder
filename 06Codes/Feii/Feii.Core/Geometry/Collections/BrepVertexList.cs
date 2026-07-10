using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep顶点列表
    /// 管理BrepVertex对象的集合，提供标准列表操作
    /// </summary>
    public class BrepVertexList : IList<BrepVertex>, IReadOnlyList<BrepVertex>
    {
        private readonly List<BrepVertex> _items;

        /// <summary>顶点数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问顶点
        /// </summary>
        /// <param name="index">顶点索引</param>
        public BrepVertex this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepVertexList() { _items = new List<BrepVertex>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepVertexList(int capacity) { _items = new List<BrepVertex>(capacity); }

        public void Add(BrepVertex item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(BrepVertex item) => _items.Contains(item);
        public void CopyTo(BrepVertex[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(BrepVertex item) => _items.IndexOf(item);
        public void Insert(int index, BrepVertex item) => _items.Insert(index, item);
        public bool Remove(BrepVertex item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<BrepVertex> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
