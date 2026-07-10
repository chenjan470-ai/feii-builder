using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep修剪列表
    /// 管理BrepTrim对象的集合，提供标准列表操作
    /// </summary>
    public class BrepTrimList : IList<BrepTrim>, IReadOnlyList<BrepTrim>
    {
        private readonly List<BrepTrim> _items;

        /// <summary>修剪数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问修剪
        /// </summary>
        /// <param name="index">修剪索引</param>
        public BrepTrim this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepTrimList() { _items = new List<BrepTrim>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepTrimList(int capacity) { _items = new List<BrepTrim>(capacity); }

        public void Add(BrepTrim item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(BrepTrim item) => _items.Contains(item);
        public void CopyTo(BrepTrim[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(BrepTrim item) => _items.IndexOf(item);
        public void Insert(int index, BrepTrim item) => _items.Insert(index, item);
        public bool Remove(BrepTrim item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<BrepTrim> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
