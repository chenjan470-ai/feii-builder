using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep面列表
    /// 管理BrepFace对象的集合，提供标准列表操作
    /// </summary>
    public class BrepFaceList : IList<BrepFace>, IReadOnlyList<BrepFace>
    {
        private readonly List<BrepFace> _items;

        /// <summary>面数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问面
        /// </summary>
        /// <param name="index">面索引</param>
        public BrepFace this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepFaceList() { _items = new List<BrepFace>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepFaceList(int capacity) { _items = new List<BrepFace>(capacity); }

        public void Add(BrepFace item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(BrepFace item) => _items.Contains(item);
        public void CopyTo(BrepFace[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(BrepFace item) => _items.IndexOf(item);
        public void Insert(int index, BrepFace item) => _items.Insert(index, item);
        public bool Remove(BrepFace item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<BrepFace> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
