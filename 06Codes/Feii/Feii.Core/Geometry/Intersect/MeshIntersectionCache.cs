using System;
using System.Collections.Generic;

namespace Feii.Core.Geometry.Intersect
{
    using Curves;

    /// <summary>
    /// 网格相交缓存
    /// 对标 Rhino.Geometry.Intersect.MeshIntersectionCache
    /// 缓存网格相交计算结果，避免重复计算
    /// </summary>
    public class MeshIntersectionCache : IDisposable
    {
        private readonly Dictionary<(int, int), List<Curve>> _cache = new();
        private bool _disposed;

        /// <summary>
        /// 获取缓存的相交曲线
        /// </summary>
        /// <param name="meshIdA">第一个网格ID</param>
        /// <param name="meshIdB">第二个网格ID</param>
        /// <param name="intersectionCurves">相交曲线列表</param>
        /// <returns>是否命中缓存</returns>
        public bool Get(int meshIdA, int meshIdB, out List<Curve>? intersectionCurves)
        {
            return _cache.TryGetValue((meshIdA, meshIdB), out intersectionCurves);
        }

        /// <summary>
        /// 设置缓存
        /// </summary>
        /// <param name="meshIdA">第一个网格ID</param>
        /// <param name="meshIdB">第二个网格ID</param>
        /// <param name="intersectionCurves">相交曲线列表</param>
        public void Set(int meshIdA, int meshIdB, List<Curve> intersectionCurves)
        {
            _cache[(meshIdA, meshIdB)] = intersectionCurves;
        }

        /// <summary>
        /// 清空缓存
        /// </summary>
        public void Clear() => _cache.Clear();

        /// <summary>
        /// 使指定网格的缓存失效
        /// </summary>
        /// <param name="meshId">网格ID</param>
        public void Invalidate(int meshId)
        {
            var keysToRemove = new List<(int, int)>();
            foreach (var key in _cache.Keys)
            {
                if (key.Item1 == meshId || key.Item2 == meshId)
                    keysToRemove.Add(key);
            }
            foreach (var key in keysToRemove)
                _cache.Remove(key);
        }

        /// <summary>缓存条目数量</summary>
        public int Count => _cache.Count;

        public void Dispose()
        {
            if (!_disposed)
            {
                _cache.Clear();
                _disposed = true;
            }
            GC.SuppressFinalize(this);
        }
    }
}
