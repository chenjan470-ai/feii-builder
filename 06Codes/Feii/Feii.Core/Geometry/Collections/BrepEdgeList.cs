using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep边列表
    /// 管理BrepEdge对象的集合，提供标准列表操作
    /// </summary>
    public class BrepEdgeList : IList<BrepEdge>, IReadOnlyList<BrepEdge>
    {
        private readonly List<BrepEdge> _items;

        /// <summary>边数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问边
        /// </summary>
        /// <param name="index">边索引</param>
        public BrepEdge this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepEdgeList() { _items = new List<BrepEdge>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepEdgeList(int capacity) { _items = new List<BrepEdge>(capacity); }

        public void Add(BrepEdge item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(BrepEdge item) => _items.Contains(item);
        public void CopyTo(BrepEdge[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(BrepEdge item) => _items.IndexOf(item);
        public void Insert(int index, BrepEdge item) => _items.Insert(index, item);
        public bool Remove(BrepEdge item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<BrepEdge> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
