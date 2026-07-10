using System;
using System.Collections;
using System.Collections.Generic;

namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 曲线相交结果集
    /// 对标 Rhino.Geometry.Intersect.CurveIntersections
    /// 包含 IntersectionEvent 列表，支持索引访问和枚举
    /// </summary>
    public class CurveIntersections : IEnumerable<IntersectionEvent>
    {
        private readonly List<IntersectionEvent> _events = new();

        /// <summary>相交事件数量</summary>
        public int Count => _events.Count;

        /// <summary>
        /// 按索引访问相交事件
        /// </summary>
        /// <param name="index">索引</param>
        /// <returns>相交事件</returns>
        public IntersectionEvent this[int index] => _events[index];

        /// <summary>
        /// 添加相交事件
        /// </summary>
        /// <param name="evt">相交事件</param>
        internal void Add(IntersectionEvent evt) => _events.Add(evt);

        public IEnumerator<IntersectionEvent> GetEnumerator() => _events.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }
}
