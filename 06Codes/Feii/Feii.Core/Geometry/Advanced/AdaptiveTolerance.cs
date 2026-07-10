using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 自适应容差系统
    /// 参考 OCCT BRepAlgoAPI 的自适应容差机制
    /// 提供容差传播、收敛检测和自适应调整功能
    /// </summary>
    public class AdaptiveTolerance
    {
        private double _baseTolerance;
        private double _currentTolerance;
        private double _maxTolerance;
        private double _minTolerance;
        private int _maxIterations;
        private double _convergenceThreshold;
        // 边容差按规范化边键（long）索引，与 Mesh.MakeEdgeKey 一致：((long)max<<32)|(uint)min
        private Dictionary<long, double> _edgeTolerances;
        private Dictionary<int, double> _faceTolerances;
        private List<double> _toleranceHistory;
        private bool _converged;

        /// <summary>
        /// 基础容差（初始值）
        /// </summary>
        public double BaseTolerance => _baseTolerance;

        /// <summary>
        /// 当前容差（自适应调整后的值）
        /// </summary>
        public double CurrentTolerance => _currentTolerance;

        /// <summary>
        /// 最大容差（上限）
        /// </summary>
        public double MaxTolerance => _maxTolerance;

        /// <summary>
        /// 最小容差（下限）
        /// </summary>
        public double MinTolerance => _minTolerance;

        /// <summary>
        /// 是否已收敛
        /// </summary>
        public bool IsConverged => _converged;

        /// <summary>
        /// 容差历史记录（用于收敛检测）
        /// </summary>
        public IReadOnlyList<double> ToleranceHistory => _toleranceHistory;

        /// <summary>
        /// 构造自适应容差系统
        /// </summary>
        /// <param name="baseTolerance">基础容差，默认使用Precision.Confusion</param>
        /// <param name="maxTolerance">最大容差，默认为基础容差的100倍</param>
        /// <param name="minTolerance">最小容差，默认使用Precision.Intersection</param>
        /// <param name="maxIterations">最大迭代次数，默认10</param>
        /// <param name="convergenceThreshold">收敛阈值，默认0.01（1%变化）</param>
        public AdaptiveTolerance(
            double baseTolerance = 1e-7,
            double maxTolerance = 1e-5,
            double minTolerance = 1e-9,
            int maxIterations = 10,
            double convergenceThreshold = 0.01)
        {
            _baseTolerance = Math.Max(minTolerance, Math.Min(maxTolerance, baseTolerance));
            _currentTolerance = _baseTolerance;
            _maxTolerance = maxTolerance;
            _minTolerance = minTolerance;
            _maxIterations = maxIterations;
            _convergenceThreshold = convergenceThreshold;
            _edgeTolerances = new Dictionary<long, double>();
            _faceTolerances = new Dictionary<int, double>();
            _toleranceHistory = new List<double>();
            _converged = false;

            _toleranceHistory.Add(_currentTolerance);
        }

        /// <summary>
        /// 根据几何体尺寸自动计算初始容差
        /// 参考 OCCT BRepAlgoAPI的自适应容差初始化
        /// 公式：tolerance = max(bounds.Diagonal * 1e-10, Precision.Confusion)
        /// </summary>
        public static AdaptiveTolerance FromGeometrySize(Mesh meshA, Mesh meshB)
        {
            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);
            var combined = bboxA.Union(bboxB);

            double diagonal = combined.Diagonal.Length;
            double baseTolerance = Math.Max(diagonal * 1e-10, Precision.Confusion);

            // 最大容差为基础容差的100倍，但不超过几何体尺寸的1e-6
            double maxTolerance = Math.Min(baseTolerance * 100, diagonal * 1e-6);

            return new AdaptiveTolerance(baseTolerance, maxTolerance, Precision.Intersection);
        }

        /// <summary>
        /// 传播容差到边
        /// 参考 OCCT BRepAlgoAPI的容差传播机制
        /// 边的容差 = max(相邻面的容差, 边的几何容差)
        /// </summary>
        /// <param name="edgeKey">规范化边键（由 MakeEdgeKey 生成）</param>
        /// <param name="edgeGeometryTolerance">边的几何容差</param>
        public void PropagateToEdge(long edgeKey, double edgeGeometryTolerance)
        {
            double propagatedTolerance = edgeGeometryTolerance;

            // 如果边有相邻面，取最大面容差
            if (_faceTolerances.Count > 0)
            {
                double maxFaceTolerance = 0;
                foreach (var faceTolerance in _faceTolerances.Values)
                {
                    if (faceTolerance > maxFaceTolerance)
                        maxFaceTolerance = faceTolerance;
                }
                propagatedTolerance = Math.Max(propagatedTolerance, maxFaceTolerance);
            }

            // 限制在[minTolerance, maxTolerance]范围内
            propagatedTolerance = Math.Max(_minTolerance, Math.Min(_maxTolerance, propagatedTolerance));

            // 更新边的容差
            if (!_edgeTolerances.TryGetValue(edgeKey, out double existingEdgeTol) || existingEdgeTol < propagatedTolerance)
            {
                _edgeTolerances[edgeKey] = propagatedTolerance;
            }
        }

        /// <summary>
        /// 传播容差到面
        /// 参考 OCCT BRepAlgoAPI的容差传播机制
        /// 面的容差 = max(相邻边的容差, 面的几何容差)
        /// </summary>
        public void PropagateToFace(int faceIndex, double faceGeometryTolerance)
        {
            double propagatedTolerance = faceGeometryTolerance;

            // 如果面有相邻边，取最大边容差
            if (_edgeTolerances.Count > 0)
            {
                double maxEdgeTolerance = 0;
                foreach (var edgeTolerance in _edgeTolerances.Values)
                {
                    if (edgeTolerance > maxEdgeTolerance)
                        maxEdgeTolerance = edgeTolerance;
                }
                propagatedTolerance = Math.Max(propagatedTolerance, maxEdgeTolerance);
            }

            // 限制在[minTolerance, maxTolerance]范围内
            propagatedTolerance = Math.Max(_minTolerance, Math.Min(_maxTolerance, propagatedTolerance));

            // 更新面的容差
            if (!_faceTolerances.TryGetValue(faceIndex, out double existingFaceTol) || existingFaceTol < propagatedTolerance)
            {
                _faceTolerances[faceIndex] = propagatedTolerance;
            }
        }

        /// <summary>
        /// 自适应调整容差
        /// 根据布尔运算的复杂度和失败情况自动调整
        /// 参考 OCCT BRepAlgoAPI的自适应调整机制
        /// </summary>
        /// <param name="complexity">几何复杂度（0-1，越大越复杂）</param>
        /// <param name="failedAttempts">失败的尝试次数</param>
        public void AdjustAdaptive(double complexity, int failedAttempts)
        {
            if (_converged)
                return;

            // 根据复杂度调整容差增长速度
            double growthFactor = 1.0 + complexity * 0.5 + failedAttempts * 0.1;

            // 计算新的容差
            double newTolerance = _currentTolerance * growthFactor;

            // 限制在[minTolerance, maxTolerance]范围内
            newTolerance = Math.Max(_minTolerance, Math.Min(_maxTolerance, newTolerance));

            // 检查收敛
            double relativeChange = Math.Abs(newTolerance - _currentTolerance) / _currentTolerance;
            if (relativeChange < _convergenceThreshold || _toleranceHistory.Count >= _maxIterations)
            {
                _converged = true;
            }

            // 更新容差
            _currentTolerance = newTolerance;
            _toleranceHistory.Add(_currentTolerance);
        }

        /// <summary>
        /// 执行容差传播迭代
        /// 参考 OCCT BRepAlgoAPI的容差传播算法
        /// 迭代传播边和面的容差，直到收敛
        /// </summary>
        /// <param name="mesh">网格对象</param>
        public void PropagateIteratively(Mesh mesh)
        {
            if (_converged)
                return;

            // 构建 edgeKey → (v0, v1) 映射，便于后续拓扑查询
            var edgeKeyToVertices = new Dictionary<long, (int v0, int v1)>();
            // 构建 faceIndex → list of edgeKey 映射（面-边拓扑）
            var faceToEdges = new Dictionary<int, List<long>>();

            var edges = mesh.GetEdges();
            foreach (var (v0, v1) in edges)
            {
                long edgeKey = MakeEdgeKey(v0, v1);
                edgeKeyToVertices[edgeKey] = (v0, v1);

                // 初始化边的几何容差
                double edgeLength = mesh.Vertices[v0].DistanceTo(mesh.Vertices[v1]);
                double edgeGeometryTolerance = Math.Max(edgeLength * 1e-10, _minTolerance);
                PropagateToEdge(edgeKey, edgeGeometryTolerance);
            }

            // 构建 faceIndex → edgeKeys 映射，并初始化面的几何容差
            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;
                var faceEdgeKeys = new List<long>(indices.Count);

                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long ek = MakeEdgeKey(a, b);
                    if (!faceEdgeKeys.Contains(ek))
                        faceEdgeKeys.Add(ek);
                }

                faceToEdges[i] = faceEdgeKeys;

                double faceArea = ComputeFaceArea(mesh, face);
                double faceGeometryTolerance = Math.Max(Math.Sqrt(faceArea) * 1e-10, _minTolerance);
                PropagateToFace(i, faceGeometryTolerance);
            }

            // 迭代传播，直到收敛
            for (int iteration = 0; iteration < _maxIterations && !_converged; iteration++)
            {
                double previousMaxEdgeTolerance = GetMaxEdgeTolerance();
                double previousMaxFaceTolerance = GetMaxFaceTolerance();

                // 边→面传播：每条边将其容差传播到所有相邻面
                // 使用 Mesh.GetEdgeAdjacentFaces 进行真实拓扑查询
                foreach (var (edgeKey, edgeTolerance) in _edgeTolerances)
                {
                    if (!edgeKeyToVertices.TryGetValue(edgeKey, out var verts))
                        continue;

                    var adjacentFaces = mesh.GetEdgeAdjacentFaces(verts.v0, verts.v1);
                    foreach (int faceIndex in adjacentFaces)
                    {
                        PropagateToFace(faceIndex, edgeTolerance);
                    }
                }

                // 面→边传播：每个面将其容差传播到所有相邻边
                foreach (var (faceIndex, faceTolerance) in _faceTolerances)
                {
                    if (faceToEdges.TryGetValue(faceIndex, out var edgeKeys))
                    {
                        foreach (long ek in edgeKeys)
                        {
                            PropagateToEdge(ek, faceTolerance);
                        }
                    }
                }

                // 检查收敛
                double currentMaxEdgeTolerance = GetMaxEdgeTolerance();
                double currentMaxFaceTolerance = GetMaxFaceTolerance();

                double edgeChange = previousMaxEdgeTolerance > 0
                    ? Math.Abs(currentMaxEdgeTolerance - previousMaxEdgeTolerance) / previousMaxEdgeTolerance
                    : 0;
                double faceChange = previousMaxFaceTolerance > 0
                    ? Math.Abs(currentMaxFaceTolerance - previousMaxFaceTolerance) / previousMaxFaceTolerance
                    : 0;

                if (edgeChange < _convergenceThreshold && faceChange < _convergenceThreshold)
                {
                    _converged = true;
                    break;
                }

                // 更新全局容差为最大边/面容差
                _currentTolerance = Math.Max(currentMaxEdgeTolerance, currentMaxFaceTolerance);
                _toleranceHistory.Add(_currentTolerance);
            }
        }

        /// <summary>
        /// 生成规范化边键（与 Mesh.MakeEdgeKey 一致）
        /// 将两个顶点索引编码为唯一的 long 键，无方向性
        /// </summary>
        /// <param name="a">顶点索引A</param>
        /// <param name="b">顶点索引B</param>
        /// <returns>规范化边键</returns>
        private static long MakeEdgeKey(int a, int b)
        {
            int lo = Math.Min(a, b);
            int hi = Math.Max(a, b);
            return ((long)hi << 32) | (uint)lo;
        }

        /// <summary>
        /// 获取最大边容差
        /// </summary>
        public double GetMaxEdgeTolerance()
        {
            if (_edgeTolerances.Count == 0)
                return _baseTolerance;

            double max = 0;
            foreach (var tolerance in _edgeTolerances.Values)
            {
                if (tolerance > max)
                    max = tolerance;
            }
            return max;
        }

        /// <summary>
        /// 获取最大面容差
        /// </summary>
        public double GetMaxFaceTolerance()
        {
            if (_faceTolerances.Count == 0)
                return _baseTolerance;

            double max = 0;
            foreach (var tolerance in _faceTolerances.Values)
            {
                if (tolerance > max)
                    max = tolerance;
            }
            return max;
        }

        /// <summary>
        /// 计算面的面积
        /// </summary>
        private static double ComputeFaceArea(Mesh mesh, MeshFace face)
        {
            var indices = face.VertexIndices;
            if (indices.Count < 3)
                return 0;

            double totalArea = 0;

            // 三角化面并计算面积
            for (int i = 1; i < indices.Count - 1; i++)
            {
                var v0 = mesh.Vertices[indices[0]];
                var v1 = mesh.Vertices[indices[i]];
                var v2 = mesh.Vertices[indices[i + 1]];

                var edge1 = v1 - v0;
                var edge2 = v2 - v0;
                var cross = Vector3d.CrossProduct(edge1, edge2);
                totalArea += cross.Length * 0.5;
            }

            return totalArea;
        }

        /// <summary>
        /// 重置容差系统
        /// </summary>
        public void Reset()
        {
            _currentTolerance = _baseTolerance;
            _edgeTolerances.Clear();
            _faceTolerances.Clear();
            _toleranceHistory.Clear();
            _toleranceHistory.Add(_currentTolerance);
            _converged = false;
        }

        /// <summary>
        /// 获取容差调整建议
        /// 根据布尔运算失败原因提供调整建议
        /// </summary>
        public ToleranceAdjustmentSuggestion GetAdjustmentSuggestion(BooleanFailureReason failureReason)
        {
            return failureReason switch
            {
                BooleanFailureReason.TooStrict => new ToleranceAdjustmentSuggestion(
                    "容差过严，建议放宽",
                    _currentTolerance * 2.0,
                    Math.Min(_currentTolerance * 10.0, _maxTolerance)),
                BooleanFailureReason.TooLoose => new ToleranceAdjustmentSuggestion(
                    "容差过宽，建议收紧",
                    _currentTolerance * 0.5,
                    Math.Max(_currentTolerance * 0.1, _minTolerance)),
                BooleanFailureReason.GeometryDegenerate => new ToleranceAdjustmentSuggestion(
                    "几何退化，建议使用自适应容差",
                    Precision.Confusion,
                    Precision.Approximation),
                BooleanFailureReason.Unknown => new ToleranceAdjustmentSuggestion(
                    "未知错误，建议使用默认容差",
                    Precision.Confusion,
                    Precision.Approximation),
                _ => new ToleranceAdjustmentSuggestion(
                    "默认建议",
                    _baseTolerance,
                    _maxTolerance)
            };
        }
    }

    /// <summary>
    /// 布尔运算失败原因
    /// </summary>
    public enum BooleanFailureReason
    {
        TooStrict,
        TooLoose,
        GeometryDegenerate,
        Unknown
    }

    /// <summary>
    /// 容差调整建议
    /// </summary>
    public class ToleranceAdjustmentSuggestion
    {
        public string Description { get; }
        public double RecommendedTolerance { get; }
        public double MaxRecommendedTolerance { get; }

        public ToleranceAdjustmentSuggestion(string description, double recommendedTolerance, double maxRecommendedTolerance)
        {
            Description = description;
            RecommendedTolerance = recommendedTolerance;
            MaxRecommendedTolerance = maxRecommendedTolerance;
        }
    }
}