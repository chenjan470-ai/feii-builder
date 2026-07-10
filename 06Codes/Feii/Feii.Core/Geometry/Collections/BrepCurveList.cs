using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// Brep曲线列表
    /// 管理Curve对象的集合（用于2D和3D曲线），提供标准列表操作
    /// </summary>
    public class BrepCurveList : IList<Curve>, IReadOnlyList<Curve>
    {
        private readonly List<Curve> _items;

        /// <summary>曲线数量</summary>
        public int Count => _items.Count;

        /// <summary>是否只读</summary>
        public bool IsReadOnly => false;

        /// <summary>
        /// 索引访问曲线
        /// </summary>
        /// <param name="index">曲线索引</param>
        public Curve this[int index]
        {
            get => _items[index];
            set => _items[index] = value;
        }

        /// <summary>默认构造</summary>
        public BrepCurveList() { _items = new List<Curve>(); }

        /// <summary>
        /// 指定容量构造
        /// </summary>
        /// <param name="capacity">初始容量</param>
        public BrepCurveList(int capacity) { _items = new List<Curve>(capacity); }

        public void Add(Curve item) => _items.Add(item);
        public void Clear() => _items.Clear();
        public bool Contains(Curve item) => _items.Contains(item);
        public void CopyTo(Curve[] array, int arrayIndex) => _items.CopyTo(array, arrayIndex);
        public int IndexOf(Curve item) => _items.IndexOf(item);
        public void Insert(int index, Curve item) => _items.Insert(index, item);
        public bool Remove(Curve item) => _items.Remove(item);
        public void RemoveAt(int index) => _items.RemoveAt(index);
        public IEnumerator<Curve> GetEnumerator() => _items.GetEnumerator();
        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
