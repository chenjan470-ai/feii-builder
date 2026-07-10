using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格修复工具
    /// 参考 Open3D Mesh repair 功能
    /// 提供孔洞填充、非流形修复、重叠面移除等功能
    /// </summary>
    public static class MeshRepair
    {
        /// <summary>
        /// 修复网格的所有问题
        /// 包括：孔洞填充、非流形修复、重叠面移除、退化面移除
        /// </summary>
        public static Result<Mesh> RepairAll(Mesh mesh, MeshRepairOptions? options = null)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            options ??= new MeshRepairOptions();
            var result = (Mesh)mesh.Duplicate();

            try
            {
                // 1. 移除退化面
                if (options.RemoveDegenerateFaces)
                {
                    var degenerateResult = RemoveDegenerateFaces(result, options.DegenerateAreaThreshold);
                    if (!degenerateResult.IsSuccess)
                        return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "退化面移除失败", nameof(MeshRepair));
                    result = degenerateResult.Value!;
                }

                // 2. 移除重叠面
                if (options.RemoveDuplicateFaces)
                {
                    var duplicateResult = RemoveDuplicateFaces(result);
                    if (!duplicateResult.IsSuccess)
                        return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "重叠面移除失败", nameof(MeshRepair));
                    result = duplicateResult.Value!;
                }

                // 3. 修复非流形边
                if (options.FixNonManifoldEdges)
                {
                    var edgeResult = FixNonManifoldEdges(result);
                    if (!edgeResult.IsSuccess)
                        return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "非流形边修复失败", nameof(MeshRepair));
                    result = edgeResult.Value!;
                }

                // 4. 修复非流形顶点
                if (options.FixNonManifoldVertices)
                {
                    var vertexResult = FixNonManifoldVertices(result);
                    if (!vertexResult.IsSuccess)
                        return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "非流形顶点修复失败", nameof(MeshRepair));
                    result = vertexResult.Value!;
                }

                // 5. 填充孔洞
                if (options.FillHoles)
                {
                    var holeResult = FillHoles(result, options.MaxHoleSize);
                    if (!holeResult.IsSuccess)
                        return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "孔洞填充失败", nameof(MeshRepair));
                    result = holeResult.Value!;
                }

                // 6. 移除孤立顶点
                if (options.RemoveIsolatedVertices)
                {
                    CompactMesh(result);
                }

                result.ComputeNormals();
                return Result<Mesh>.Success(result);
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, $"网格修复失败: {ex.Message}", nameof(MeshRepair));
            }
        }

        /// <summary>
        /// 移除退化面（面积过小或为零的面）
        /// 参考 Open3D RemoveDegenerateTriangles
        /// </summary>
        public static Result<Mesh> RemoveDegenerateFaces(Mesh mesh, double areaThreshold = 1e-10)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            var result = (Mesh)mesh.Duplicate();
            var degenerateFaces = new HashSet<int>();

            for (int i = 0; i < result.FaceCount; i++)
            {
                var face = result.Faces[i];
                double area = ComputeFaceArea(result, face);

                if (area < areaThreshold)
                    degenerateFaces.Add(i);
            }

            // 移除退化面
            for (int i = result.FaceCount - 1; i >= 0; i--)
            {
                if (degenerateFaces.Contains(i))
                    result.Faces.RemoveAt(i);
            }

            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 移除重叠面（完全相同的面）
        /// 参考 Open3D RemoveDuplicateTriangles
        /// </summary>
        public static Result<Mesh> RemoveDuplicateFaces(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            var result = (Mesh)mesh.Duplicate();
            var duplicateFaces = new HashSet<int>();
            var faceSignatures = new Dictionary<string, int>();

            for (int i = 0; i < result.FaceCount; i++)
            {
                var face = result.Faces[i];
                var indices = face.VertexIndices.ToList();
                indices.Sort(); // 排序以生成唯一签名

                string signature = string.Join(",", indices);

                if (faceSignatures.ContainsKey(signature))
                {
                    // 找到重复面，标记当前面为重复
                    duplicateFaces.Add(i);
                }
                else
                {
                    faceSignatures[signature] = i;
                }
            }

            // 移除重复面
            for (int i = result.FaceCount - 1; i >= 0; i--)
            {
                if (duplicateFaces.Contains(i))
                    result.Faces.RemoveAt(i);
            }

            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 修复非流形边（被超过2个面共享的边）
        /// 参考 Open3D FixNonManifoldEdges
        /// </summary>
        public static Result<Mesh> FixNonManifoldEdges(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            var result = (Mesh)mesh.Duplicate();
            var edgeFaceCount = BuildEdgeFaceCountMap(result);

            // 找到所有非流形边
            var nonManifoldEdges = new List<(int v0, int v1, int count)>();
            foreach (var kvp in edgeFaceCount)
            {
                if (kvp.Value > 2)
                {
                    int v0 = (int)(kvp.Key & 0xFFFFFFFF);
                    int v1 = (int)(kvp.Key >> 32);
                    nonManifoldEdges.Add((v0, v1, kvp.Value));
                }
            }

            // 修复策略：移除共享该边的多余面
            foreach (var (v0, v1, count) in nonManifoldEdges)
            {
                // 找到共享该边的所有面
                var facesSharingEdge = new List<int>();
                for (int i = 0; i < result.FaceCount; i++)
                {
                    var face = result.Faces[i];
                    if (FaceContainsEdge(face, v0, v1))
                        facesSharingEdge.Add(i);
                }

                // 保留前2个面，移除其余面
                for (int i = 2; i < facesSharingEdge.Count; i++)
                {
                    result.Faces.RemoveAt(facesSharingEdge[i]);
                }
            }

            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 修复非流形顶点（连接到非流形边的顶点）
        /// 参考 Open3D FixNonManifoldVertices
        /// </summary>
        public static Result<Mesh> FixNonManifoldVertices(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            var result = (Mesh)mesh.Duplicate();

            // 检查每个顶点的流形性
            var vertexFaceMap = BuildVertexFaceMap(result);
            var edgeFaceCount = BuildEdgeFaceCountMap(result);

            var nonManifoldVertices = new HashSet<int>();

            foreach (var kvp in vertexFaceMap)
            {
                int vertexIndex = kvp.Key;
                var adjacentFaces = kvp.Value;

                // 检查顶点是否为非流形
                if (!IsVertexManifold(vertexIndex, adjacentFaces, edgeFaceCount, result))
                    nonManifoldVertices.Add(vertexIndex);
            }

            // 修复策略：移除连接到非流形顶点的面
            foreach (var vertexIndex in nonManifoldVertices)
            {
                var adjacentFaces = vertexFaceMap[vertexIndex];
                // 移除所有连接到该顶点的面
                for (int i = result.FaceCount - 1; i >= 0; i--)
                {
                    var face = result.Faces[i];
                    if (face.VertexIndices.Contains(vertexIndex))
                        result.Faces.RemoveAt(i);
                }
            }

            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 填充孔洞（边界环）
        /// 参考 Open3D FillHoles
        /// 使用最小面积三角化方法填充孔洞
        /// </summary>
        public static Result<Mesh> FillHoles(Mesh mesh, int maxHoleSize = 100)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            var result = (Mesh)mesh.Duplicate();

            // 找到所有边界边（只被1个面共享的边）
            var boundaryEdges = FindBoundaryEdges(result);

            // 构建边界环
            var boundaryLoops = BuildBoundaryLoops(boundaryEdges);

            // 填充每个边界环
            foreach (var loop in boundaryLoops)
            {
                if (loop.Count > maxHoleSize)
                    continue; // 跳过过大的孔洞

                FillBoundaryLoop(result, loop);
            }

            return Result<Mesh>.Success(result);
        }

        /// <summary>
        /// 填充单个边界环
        /// 使用最小面积三角化方法
        /// </summary>
        private static void FillBoundaryLoop(Mesh mesh, List<int> loop)
        {
            if (loop.Count < 3)
                return;

            // 简单的扇形三角化（从第一个顶点开始）
            int baseVertex = loop[0];
            for (int i = 1; i < loop.Count - 1; i++)
            {
                mesh.Faces.AddFace(new TriFace(baseVertex, loop[i], loop[i + 1]));
            }
        }

        /// <summary>
        /// 找到所有边界边
        /// </summary>
        private static List<(int v0, int v1)> FindBoundaryEdges(Mesh mesh)
        {
            var edgeFaceCount = BuildEdgeFaceCountMap(mesh);
            var boundaryEdges = new List<(int v0, int v1)>();

            foreach (var kvp in edgeFaceCount)
            {
                if (kvp.Value == 1) // 边界边：只被1个面共享
                {
                    int v0 = (int)(kvp.Key & 0xFFFFFFFF);
                    int v1 = (int)(kvp.Key >> 32);
                    boundaryEdges.Add((v0, v1));
                }
            }

            return boundaryEdges;
        }

        /// <summary>
        /// 构建边界环（从边界边）
        /// </summary>
        private static List<List<int>> BuildBoundaryLoops(List<(int v0, int v1)> boundaryEdges)
        {
            var loops = new List<List<int>>();
            var edgeSet = new HashSet<(int v0, int v1)>(boundaryEdges);

            while (edgeSet.Count > 0)
            {
                var loop = new List<int>();
                var firstEdge = edgeSet.First();
                edgeSet.Remove(firstEdge);

                loop.Add(firstEdge.v0);
                loop.Add(firstEdge.v1);

                int currentVertex = firstEdge.v1;
                bool foundNext = true;

                while (foundNext && edgeSet.Count > 0)
                {
                    foundNext = false;
                    foreach (var edge in edgeSet)
                    {
                        if (edge.v0 == currentVertex)
                        {
                            loop.Add(edge.v1);
                            currentVertex = edge.v1;
                            edgeSet.Remove(edge);
                            foundNext = true;
                            break;
                        }
                        else if (edge.v1 == currentVertex)
                        {
                            loop.Add(edge.v0);
                            currentVertex = edge.v0;
                            edgeSet.Remove(edge);
                            foundNext = true;
                            break;
                        }
                    }
                }

                if (loop.Count >= 3)
                    loops.Add(loop);
            }

            return loops;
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
        /// 构建边-面计数映射
        /// </summary>
        private static Dictionary<long, int> BuildEdgeFaceCountMap(Mesh mesh)
        {
            var edgeFaceCount = new Dictionary<long, int>();

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                var indices = face.VertexIndices;

                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);

                    if (!edgeFaceCount.ContainsKey(key))
                        edgeFaceCount[key] = 0;
                    edgeFaceCount[key]++;
                }
            }

            return edgeFaceCount;
        }

        /// <summary>
        /// 构建顶点-面映射
        /// </summary>
        private static Dictionary<int, List<int>> BuildVertexFaceMap(Mesh mesh)
        {
            var vertexFaceMap = new Dictionary<int, List<int>>();

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var face = mesh.Faces[i];
                foreach (var vertexIndex in face.VertexIndices)
                {
                    if (!vertexFaceMap.ContainsKey(vertexIndex))
                        vertexFaceMap[vertexIndex] = new List<int>();
                    vertexFaceMap[vertexIndex].Add(i);
                }
            }

            return vertexFaceMap;
        }

        /// <summary>
        /// 检查顶点是否为流形
        /// </summary>
        private static bool IsVertexManifold(int vertexIndex, List<int> adjacentFaces, Dictionary<long, int> edgeFaceCount, Mesh mesh)
        {
            if (adjacentFaces.Count == 0)
                return true;

            if (adjacentFaces.Count == 1)
            {
                // 边界顶点：检查是否在边界边上
                var face = mesh.Faces[adjacentFaces[0]];
                int pos = IndexOfVertex(face.VertexIndices, vertexIndex);
                if (pos < 0) return false;

                int prev = face.VertexIndices[(pos - 1 + face.VertexCount) % face.VertexCount];
                int next = face.VertexIndices[(pos + 1) % face.VertexCount];

                long key1 = MakeEdgeKey(vertexIndex, prev);
                long key2 = MakeEdgeKey(vertexIndex, next);

                bool isBoundary1 = edgeFaceCount.TryGetValue(key1, out int c1) && c1 == 1;
                bool isBoundary2 = edgeFaceCount.TryGetValue(key2, out int c2) && c2 == 1;

                return isBoundary1 || isBoundary2;
            }

            // 检查边的一致性
            var edgeCount = new Dictionary<long, int>();
            foreach (int fi in adjacentFaces)
            {
                var face = mesh.Faces[fi];
                int pos = IndexOfVertex(face.VertexIndices, vertexIndex);
                if (pos < 0) continue;

                int prev = face.VertexIndices[(pos - 1 + face.VertexCount) % face.VertexCount];
                int next = face.VertexIndices[(pos + 1) % face.VertexCount];

                long key1 = MakeEdgeKey(vertexIndex, prev);
                long key2 = MakeEdgeKey(vertexIndex, next);

                if (!edgeCount.ContainsKey(key1)) edgeCount[key1] = 0;
                if (!edgeCount.ContainsKey(key2)) edgeCount[key2] = 0;
                edgeCount[key1]++;
                edgeCount[key2]++;
            }

            // 流形顶点：每条边恰好被2个面共享（内部顶点）或1个面共享（边界顶点）
            int boundaryEdges = 0;
            foreach (var kvp in edgeCount)
            {
                if (kvp.Value == 1) boundaryEdges++;
                else if (kvp.Value != 2) return false; // 非流形边
            }

            // 边界顶点恰好有2条边界边，内部顶点没有边界边
            return boundaryEdges == 0 || boundaryEdges == 2;
        }

        /// <summary>
        /// 检查面是否包含边
        /// </summary>
        private static bool FaceContainsEdge(MeshFace face, int v0, int v1)
        {
            var indices = face.VertexIndices;
            for (int i = 0; i < indices.Count; i++)
            {
                int next = (i + 1) % indices.Count;
                if (indices[i] == v0 && indices[next] == v1)
                    return true;
                if (indices[i] == v1 && indices[next] == v0)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 查找顶点在列表中的位置
        /// </summary>
        private static int IndexOfVertex(IReadOnlyList<int> indices, int vertex)
        {
            for (int i = 0; i < indices.Count; i++)
                if (indices[i] == vertex) return i;
            return -1;
        }

        /// <summary>
        /// 生成边的唯一键
        /// </summary>
        private static long MakeEdgeKey(int a, int b)
        {
            int lo = Math.Min(a, b);
            int hi = Math.Max(a, b);
            return ((long)hi << 32) | (uint)lo;
        }

        /// <summary>
        /// 压缩网格，移除孤立顶点
        /// </summary>
        private static void CompactMesh(Mesh mesh)
        {
            mesh.Compact();
        }
    }

    /// <summary>
    /// 网格修复选项
    /// </summary>
    public class MeshRepairOptions
    {
        /// <summary>是否移除退化面</summary>
        public bool RemoveDegenerateFaces { get; set; } = true;

        /// <summary>退化面面积阈值</summary>
        public double DegenerateAreaThreshold { get; set; } = 1e-10;

        /// <summary>是否移除重叠面</summary>
        public bool RemoveDuplicateFaces { get; set; } = true;

        /// <summary>是否修复非流形边</summary>
        public bool FixNonManifoldEdges { get; set; } = true;

        /// <summary>是否修复非流形顶点</summary>
        public bool FixNonManifoldVertices { get; set; } = true;

        /// <summary>是否填充孔洞</summary>
        public bool FillHoles { get; set; } = true;

        /// <summary>最大孔洞大小（顶点数）</summary>
        public int MaxHoleSize { get; set; } = 100;

        /// <summary>是否移除孤立顶点</summary>
        public bool RemoveIsolatedVertices { get; set; } = true;
    }
}