using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep底层曲面列表
    /// 管理Surface对象的集合，提供标准列表操作
    /// </summary>
    public class BrepSurfaceList : IList<Surface>, IReadOnlyList<Surface>
    {
        private readonly List<Surface> _items;

        /// <summary>曲面数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问曲面
        /// </summary>
        /// <param name="index">曲面索引</param>
        public Surface this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepSurfaceList() { _items = new List<Surface>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepSurfaceList(int capacity) { _items = new List<Surface>(capacity); }

        public void Add(Surface item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(Surface item) => _items.Contains(item);
        public void CopyTo(Surface[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(Surface item) => _items.IndexOf(item);
        public void Insert(int index, Surface item) => _items.Insert(index, item);
        public bool Remove(Surface item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<Surface> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
