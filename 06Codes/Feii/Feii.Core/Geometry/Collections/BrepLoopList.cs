using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep环列表
    /// 管理BrepLoop对象的集合，提供标准列表操作
    /// </summary>
    public class BrepLoopList : IList<BrepLoop>, IReadOnlyList<BrepLoop>
    {
        private readonly List<BrepLoop> _items;

        /// <summary>环数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问环
        /// </summary>
        /// <param name="index">环索引</param>
        public BrepLoop this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepLoopList() { _items = new List<BrepLoop>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepLoopList(int capacity) { _items = new List<BrepLoop>(capacity); }

        public void Add(BrepLoop item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(BrepLoop item) => _items.Contains(item);
        public void CopyTo(BrepLoop[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(BrepLoop item) => _items.IndexOf(item);
        public void Insert(int index, BrepLoop item) => _items.Insert(index, item);
        public bool Remove(BrepLoop item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<BrepLoop> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
