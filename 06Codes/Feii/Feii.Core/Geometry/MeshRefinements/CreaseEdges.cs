using System;
using System.Collections.Generic;

namespace Feii.Core.Geometry.MeshRefinements
{
    /// <summary>
    /// 折痕边和顶点折痕集合
    /// 对标 OpenSubdiv 的 CreaseEdges/VertexCreases 和 Blender 的 Edge Crease/Vertex Crease
    /// 管理网格细分中的折痕边（crease edges）和顶点折痕（vertex creases）
    /// 
    /// 折痕边在细分过程中保持锐利（不完全平滑），
    /// 通过CreaseWeight控制锐利程度：
    /// - 0.0 = 完全光滑（普通边）
    /// - 1.0 = 完全锐利（折痕边）
    /// - 0~1之间 = 半锐利折痕
    /// 
    /// 顶点折痕（参考Blender的Vertex Crease）：
    /// - 控制顶点在细分中的锐利程度，独立于边折痕
    /// - 当顶点折痕=1时，顶点位置在细分中不变（类似角点）
    /// - 当顶点折痕在0~1之间时，在光滑和锐利之间插值
    /// 
    /// 参考OpenSubdiv的Far::TopologyRefiner和HbrCrease
    /// </summary>
    public sealed class CreaseEdges
    {
        private readonly Dictionary<long, double> _creaseWeights = [];
        private readonly Dictionary<int, double> _vertexCreaseWeights = [];

        /// <summary>折痕边数量</summary>
        public int Count => _creaseWeights.Count;

        /// <summary>顶点折痕数量</summary>
        public int VertexCreaseCount => _vertexCreaseWeights.Count;

        /// <summary>
        /// 获取或设置折痕边的权重
        /// 设置0权重等同于移除折痕
        /// </summary>
        /// <param name="vertex0">边端点0索引</param>
        /// <param name="vertex1">边端点1索引</param>
        /// <returns>折痕权重（0=无折痕）</returns>
        public double this[int vertex0, int vertex1]
        {
            get
            {
                long key = MakeEdgeKey(vertex0, vertex1);
                return _creaseWeights.TryGetValue(key, out double weight) ? weight : 0.0;
            }
            set
            {
                long key = MakeEdgeKey(vertex0, vertex1);
                if (value <= 0.0)
                    _creaseWeights.Remove(key);
                else
                    _creaseWeights[key] = Math.Min(value, 1.0);
            }
        }

        /// <summary>
        /// 获取指定边的折痕权重
        /// </summary>
        /// <param name="vertex0">边端点0索引</param>
        /// <param name="vertex1">边端点1索引</param>
        /// <returns>折痕权重（0=无折痕，1=完全锐利）</returns>
        public double CreaseWeight(int vertex0, int vertex1)
        {
            long key = MakeEdgeKey(vertex0, vertex1);
            return _creaseWeights.TryGetValue(key, out double weight) ? weight : 0.0;
        }

        /// <summary>
        /// 添加折痕边
        /// </summary>
        /// <param name="vertex0">边端点0索引</param>
        /// <param name="vertex1">边端点1索引</param>
        /// <param name="creaseWeight">折痕权重（0~1，默认1=完全锐利）</param>
        public void AddCreaseEdge(int vertex0, int vertex1, double creaseWeight = 1.0)
        {
            if (vertex0 == vertex1) return;
            long key = MakeEdgeKey(vertex0, vertex1);
            _creaseWeights[key] = Math.Clamp(creaseWeight, 0.0, 1.0);
        }

        /// <summary>
        /// 移除折痕边
        /// </summary>
        /// <param name="vertex0">边端点0索引</param>
        /// <param name="vertex1">边端点1索引</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveCreaseEdge(int vertex0, int vertex1)
        {
            long key = MakeEdgeKey(vertex0, vertex1);
            return _creaseWeights.Remove(key);
        }

        /// <summary>
        /// 判断指定边是否为折痕边
        /// </summary>
        /// <param name="vertex0">边端点0索引</param>
        /// <param name="vertex1">边端点1索引</param>
        /// <returns>是否为折痕边</returns>
        public bool IsCreaseEdge(int vertex0, int vertex1)
        {
            long key = MakeEdgeKey(vertex0, vertex1);
            return _creaseWeights.ContainsKey(key);
        }

        /// <summary>
        /// 清除所有折痕边和顶点折痕
        /// </summary>
        public void Clear()
        {
            _creaseWeights.Clear();
            _vertexCreaseWeights.Clear();
        }

        #region 顶点折痕（Vertex Crease）

        /// <summary>
        /// 获取或设置顶点折痕权重
        /// 设置0权重等同于移除顶点折痕
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>顶点折痕权重（0=无折痕，1=完全锐利）</returns>
        public double VertexCreaseWeight(int vertexIndex)
        {
            return _vertexCreaseWeights.TryGetValue(vertexIndex, out double weight) ? weight : 0.0;
        }

        /// <summary>
        /// 设置顶点折痕权重
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <param name="weight">折痕权重（0~1，0=移除，1=完全锐利）</param>
        public void SetVertexCrease(int vertexIndex, double weight)
        {
            if (weight <= 0.0)
                _vertexCreaseWeights.Remove(vertexIndex);
            else
                _vertexCreaseWeights[vertexIndex] = Math.Min(weight, 1.0);
        }

        /// <summary>
        /// 移除顶点折痕
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>是否成功移除</returns>
        public bool RemoveVertexCrease(int vertexIndex)
        {
            return _vertexCreaseWeights.Remove(vertexIndex);
        }

        /// <summary>
        /// 判断指定顶点是否有折痕
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>是否有顶点折痕</returns>
        public bool HasVertexCrease(int vertexIndex)
        {
            return _vertexCreaseWeights.ContainsKey(vertexIndex);
        }

        /// <summary>
        /// 获取所有顶点折痕
        /// </summary>
        /// <returns>顶点折痕枚举（顶点索引+权重）</returns>
        public IEnumerable<(int vertexIndex, double weight)> GetAllVertexCreases()
        {
            foreach (var kvp in _vertexCreaseWeights)
                yield return (kvp.Key, kvp.Value);
        }

        /// <summary>
        /// 计算顶点的综合折痕权重
        /// 综合考虑顶点自身折痕和相连边的折痕
        /// 规则（参考Blender/OpenSubdiv）：
        /// - 如果顶点自身折痕 > 0，使用顶点折痕
        /// - 否则，取相连折痕边中的最大权重
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>综合折痕权重</returns>
        public double EffectiveVertexCreaseWeight(int vertexIndex)
        {
            // 顶点自身折痕优先
            if (_vertexCreaseWeights.TryGetValue(vertexIndex, out double vertexWeight) && vertexWeight > 0)
                return vertexWeight;

            // 否则取相连折痕边中的最大权重
            var connected = GetConnectedCreaseEdges(vertexIndex);
            if (connected.Count == 0)
                return 0.0;

            double maxEdgeWeight = 0.0;
            foreach (var (_, weight) in connected)
            {
                if (weight > maxEdgeWeight)
                    maxEdgeWeight = weight;
            }
            return maxEdgeWeight;
        }

        #endregion

        /// <summary>
        /// 获取所有折痕边及其权重
        /// </summary>
        /// <returns>折痕边枚举（顶点对+权重）</returns>
        public IEnumerable<(int vertex0, int vertex1, double weight)> GetAllCreaseEdges()
        {
            foreach (var kvp in _creaseWeights)
            {
                long key = kvp.Key;
                int v0 = (int)(key >> 32);
                int v1 = (int)(key & 0xFFFFFFFF);
                yield return (v0, v1, kvp.Value);
            }
        }

        /// <summary>
        /// 获取与指定顶点相连的所有折痕边
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>相连的折痕边列表（对端顶点+权重）</returns>
        public List<(int otherVertex, double weight)> GetConnectedCreaseEdges(int vertexIndex)
        {
            var result = new List<(int, double)>();

            foreach (var kvp in _creaseWeights)
            {
                long key = kvp.Key;
                int v0 = (int)(key >> 32);
                int v1 = (int)(key & 0xFFFFFFFF);

                if (v0 == vertexIndex)
                    result.Add((v1, kvp.Value));
                else if (v1 == vertexIndex)
                    result.Add((v0, kvp.Value));
            }

            return result;
        }

        /// <summary>
        /// 计算指定顶点的折痕价（连接的折痕边数量）
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>折痕价</returns>
        public int CreaseValence(int vertexIndex)
        {
            int count = 0;
            foreach (var kvp in _creaseWeights)
            {
                long key = kvp.Key;
                int v0 = (int)(key >> 32);
                int v1 = (int)(key & 0xFFFFFFFF);
                if (v0 == vertexIndex || v1 == vertexIndex)
                    count++;
            }
            return count;
        }

        /// <summary>
        /// 合并另一组折痕边
        /// 如果同一条边在两组中都存在，取较大的权重
        /// </summary>
        /// <param name="other">另一组折痕边</param>
        public void Merge(CreaseEdges other)
        {
            if (other is null) return;

            foreach (var (v0, v1, weight) in other.GetAllCreaseEdges())
            {
                long key = MakeEdgeKey(v0, v1);
                if (_creaseWeights.TryGetValue(key, out double existingWeight))
                    _creaseWeights[key] = Math.Max(existingWeight, weight);
                else
                    _creaseWeights[key] = weight;
            }
        }

        /// <summary>
        /// 构造边的唯一键
        /// 使用较小索引作为高32位，较大索引作为低32位
        /// 确保无向边的键唯一
        /// </summary>
        private static long MakeEdgeKey(int v0, int v1)
        {
            int lo = Math.Min(v0, v1);
            int hi = Math.Max(v0, v1);
            return ((long)hi << 32) | (uint)lo;
        }
    }
}
