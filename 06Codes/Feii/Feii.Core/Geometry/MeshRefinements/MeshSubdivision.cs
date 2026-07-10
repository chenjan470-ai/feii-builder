using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.MeshRefinements
{
    /// <summary>
    /// 网格细分算子
    /// 对标 Rhino.Geometry.SubD 和 OpenSubdiv
    /// 实现 Loop 和 Catmull-Clark 两种细分方案
    ///
    /// Loop细分：适用于三角形网格，每步将每个三角形分裂为4个三角形
    /// Catmull-Clark细分：适用于四边形网格，每步将每个四边形分裂为4个四边形
    ///
    /// 参考：
    /// - Loop, C.T. "Smooth Subdivision Surfaces Based on Triangles" (1987)
    /// - Catmull, E. & Clark, J. "Recursively Generated B-Spline Surfaces on Arbitrary Topological Meshes" (1978)
    /// - OpenSubdiv: https://graphics.pixar.com/opensubdiv/docs.html
    /// </summary>
    public static class MeshSubdivision
    {
        /// <summary>
        /// 细分类型
        /// </summary>
        public enum SubdivisionType
        {
            /// <summary>Loop三角形细分</summary>
            Loop,

            /// <summary>Catmull-Clark四边形细分</summary>
            CatmullClark
        }

        /// <summary>
        /// 对网格执行一次细分
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="type">细分类型</param>
        /// <param name="creaseEdges">折痕边集合（可选）</param>
        /// <returns>细分后的新网格</returns>
        public static Mesh Subdivide(Mesh mesh, SubdivisionType type, CreaseEdges? creaseEdges = null)
        {
            if (mesh == null || mesh.Vertices.Count == 0 || mesh.Faces.Count == 0)
                return new Mesh();

            return type switch
            {
                SubdivisionType.Loop => PerformLoopSubdivision(mesh, creaseEdges),
                SubdivisionType.CatmullClark => PerformCatmullClarkSubdivision(mesh, creaseEdges),
                _ => throw new ArgumentOutOfRangeException(nameof(type), $"不支持的细分类型: {type}")
            };
        }

        /// <summary>
        /// 对网格执行多次Loop细分
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="iterations">迭代次数</param>
        /// <param name="creaseEdges">折痕边集合（可选）</param>
        /// <returns>细分后的新网格</returns>
        public static Mesh LoopSubdivide(Mesh mesh, int iterations = 1, CreaseEdges? creaseEdges = null)
        {
            if (mesh == null || mesh.Vertices.Count == 0 || mesh.Faces.Count == 0)
                return new Mesh();

            if (iterations < 1)
                iterations = 1;

            Mesh current = mesh;
            for (int i = 0; i < iterations; i++)
            {
                current = PerformLoopSubdivision(current, creaseEdges);
            }

            return current;
        }

        /// <summary>
        /// 对网格执行多次Catmull-Clark细分
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="iterations">迭代次数</param>
        /// <param name="creaseEdges">折痕边集合（可选）</param>
        /// <returns>细分后的新网格</returns>
        public static Mesh CatmullClarkSubdivide(Mesh mesh, int iterations = 1, CreaseEdges? creaseEdges = null)
        {
            if (mesh == null || mesh.Vertices.Count == 0 || mesh.Faces.Count == 0)
                return new Mesh();

            if (iterations < 1)
                iterations = 1;

            Mesh current = mesh;
            for (int i = 0; i < iterations; i++)
            {
                current = PerformCatmullClarkSubdivision(current, creaseEdges);
            }

            return current;
        }

        #region Loop细分

        /// <summary>
        /// 执行一次Loop细分
        /// 算法步骤：
        /// 1. 计算每条边的新顶点（边点），使用LoopFormula.ComputeEdgePoint
        /// 2. 计算每个原顶点的新位置（顶点点），使用LoopFormula.ComputeVertexPoint
        /// 3. 每个三角形分裂为4个三角形
        /// </summary>
        private static Mesh PerformLoopSubdivision(Mesh mesh, CreaseEdges? creaseEdges)
        {
            // 如果存在四边形面，先三角化
            Mesh triMesh = EnsureTriangleMesh(mesh);

            var result = new Mesh();
            int vertexCount = triMesh.Vertices.Count;

            // 边到新顶点索引的映射
            var edgeVertexMap = new Dictionary<long, int>();

            // 第一步：添加原顶点的新位置（顶点点）
            // 新网格中，索引0~vertexCount-1 对应原顶点的新位置
            for (int i = 0; i < vertexCount; i++)
            {
                double creaseWeight = GetVertexCreaseWeight(creaseEdges, i);
                Point3d newVertexPoint = LoopFormula.ComputeVertexPoint(triMesh, i, creaseWeight);
                result.Vertices.AddVertex(newVertexPoint);
            }

            // 第二步：计算并添加边点
            var edges = triMesh.GetEdges();
            foreach (var (v0, v1) in edges)
            {
                long key = MakeEdgeKey(v0, v1);
                double creaseWeight = creaseEdges?.CreaseWeight(v0, v1) ?? 0.0;
                Point3d edgePoint = LoopFormula.ComputeEdgePoint(triMesh, v0, v1, creaseWeight);
                int edgeVertexIndex = result.Vertices.AddVertex(edgePoint);
                edgeVertexMap[key] = edgeVertexIndex;
            }

            // 第三步：每个三角形分裂为4个三角形
            for (int fi = 0; fi < triMesh.Faces.Count; fi++)
            {
                var face = triMesh.Faces[fi];
                int a = face[0];
                int b = face[1];
                int c = face[2];

                // 获取三条边对应的边点索引
                int ab = edgeVertexMap[MakeEdgeKey(a, b)];
                int bc = edgeVertexMap[MakeEdgeKey(b, c)];
                int ca = edgeVertexMap[MakeEdgeKey(c, a)];

                // 原顶点在新网格中的索引保持不变（0~vertexCount-1）
                // 四个三角形：
                //   中心三角形：ab-bc-ca
                //   角三角形1：a-ab-ca
                //   角三角形2：b-bc-ab
                //   角三角形3：c-ca-bc
                result.Faces.AddFace(new TriFace(a, ab, ca));
                result.Faces.AddFace(new TriFace(b, bc, ab));
                result.Faces.AddFace(new TriFace(c, ca, bc));
                result.Faces.AddFace(new TriFace(ab, bc, ca));
            }

            result.ComputeNormals();
            return result;
        }

        /// <summary>
        /// 确保网格为纯三角形网格
        /// 如果存在四边形面，将其三角化
        /// </summary>
        private static Mesh EnsureTriangleMesh(Mesh mesh)
        {
            // 检查是否已经是纯三角形网格
            bool hasNonTriFace = false;
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                if (!mesh.Faces[i].IsTriangle)
                {
                    hasNonTriFace = true;
                    break;
                }
            }

            if (!hasNonTriFace)
                return mesh;

            // 需要三角化，复制顶点并将四边形面拆分为三角形
            var triMesh = new Mesh();
            for (int i = 0; i < mesh.Vertices.Count; i++)
                triMesh.Vertices.AddVertex(mesh.Vertices[i]);

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                if (face.IsTriangle)
                {
                    triMesh.Faces.AddFace(new TriFace(face[0], face[1], face[2]));
                }
                else if (face.IsQuad)
                {
                    // 四边形拆分为两个三角形
                    triMesh.Faces.AddFace(new TriFace(face[0], face[1], face[2]));
                    triMesh.Faces.AddFace(new TriFace(face[0], face[2], face[3]));
                }
                else
                {
                    // Ngon面扇形三角化
                    var indices = face.VertexIndices;
                    for (int j = 1; j < indices.Count - 1; j++)
                    {
                        triMesh.Faces.AddFace(new TriFace(indices[0], indices[j], indices[j + 1]));
                    }
                }
            }

            return triMesh;
        }

        /// <summary>
        /// 获取顶点的综合折痕权重
        /// 综合考虑顶点自身折痕和相连边的折痕（参考Blender Vertex Crease）
        /// </summary>
        private static double GetVertexCreaseWeight(CreaseEdges? creaseEdges, int vertexIndex)
        {
            if (creaseEdges is null)
                return 0.0;

            return creaseEdges.EffectiveVertexCreaseWeight(vertexIndex);
        }

        #endregion

        #region Catmull-Clark细分

        /// <summary>
        /// 执行一次Catmull-Clark细分
        /// 算法步骤：
        /// 1. 计算面点：每个面的顶点平均值
        /// 2. 计算边点：内部边 = (边端点平均 + 相邻面点平均) / 2；边界边 = 中点
        /// 3. 计算顶点点：Q/4 + 2R/4 + (n-3)S/n
        ///    Q = 相邻面点平均，R = 相邻边中点平均，S = 原顶点，n = 价
        /// 4. 每个面分裂为若干四边形
        /// </summary>
        private static Mesh PerformCatmullClarkSubdivision(Mesh mesh, CreaseEdges? creaseEdges)
        {
            var result = new Mesh();
            int originalVertexCount = mesh.Vertices.Count;
            int originalFaceCount = mesh.Faces.Count;

            // 获取边界顶点集合
            var boundaryVertexSet = new HashSet<int>(mesh.GetBoundaryVertices());

            // 获取边-面邻接
            var edgeFaceMap = BuildEdgeFaceMap(mesh);

            // ========== 第一步：计算面点 ==========
            // 面点索引范围：0 ~ originalFaceCount-1
            var facePoints = new Point3d[originalFaceCount];
            for (int fi = 0; fi < originalFaceCount; fi++)
            {
                facePoints[fi] = ComputeFacePoint(mesh, fi);
                result.Vertices.AddVertex(facePoints[fi]);
            }

            // ========== 第二步：计算边点 ==========
            // 边点索引范围：originalFaceCount ~ originalFaceCount + edgeCount-1
            var edgeVertexMap = new Dictionary<long, int>();
            foreach (var kvp in edgeFaceMap)
            {
                long edgeKey = kvp.Key;
                int v0 = (int)(edgeKey >> 32);
                int v1 = (int)(edgeKey & 0xFFFFFFFF);
                var adjacentFaces = kvp.Value;

                Point3d edgePoint;
                double creaseWeight = creaseEdges?.CreaseWeight(v0, v1) ?? 0.0;

                if (adjacentFaces.Count == 1 || creaseWeight >= 1.0 - 1e-10)
                {
                    // 边界边或完全折痕边：取中点
                    edgePoint = (mesh.Vertices[v0] + mesh.Vertices[v1]) / 2.0;
                }
                else if (creaseWeight > 1e-10)
                {
                    // 半折痕边：在光滑边点和折痕边点之间插值
                    Point3d smoothPoint = ComputeSmoothEdgePoint(mesh, v0, v1, adjacentFaces, facePoints);
                    Point3d sharpPoint = (mesh.Vertices[v0] + mesh.Vertices[v1]) / 2.0;
                    edgePoint = (1.0 - creaseWeight) * smoothPoint + creaseWeight * sharpPoint;
                }
                else
                {
                    // 内部光滑边
                    edgePoint = ComputeSmoothEdgePoint(mesh, v0, v1, adjacentFaces, facePoints);
                }

                int edgeVertexIndex = result.Vertices.AddVertex(edgePoint);
                edgeVertexMap[edgeKey] = edgeVertexIndex;
            }

            // ========== 第三步：计算顶点点 ==========
            // 顶点点索引范围：originalFaceCount + edgeCount ~ originalFaceCount + edgeCount + originalVertexCount-1
            var vertexPointIndices = new int[originalVertexCount];
            for (int vi = 0; vi < originalVertexCount; vi++)
            {
                Point3d vertexPoint;
                double creaseWeight = GetVertexCreaseWeight(creaseEdges, vi);

                if (boundaryVertexSet.Contains(vi) && creaseWeight < 1e-10)
                {
                    // 边界顶点（非折痕）：使用边界规则
                    vertexPoint = ComputeBoundaryVertexPoint(mesh, vi);
                }
                else if (creaseWeight >= 1.0 - 1e-10)
                {
                    // 完全折痕顶点：使用折痕规则
                    vertexPoint = ComputeCreaseVertexPoint(mesh, creaseEdges!, vi);
                }
                else if (creaseWeight > 1e-10)
                {
                    // 半折痕顶点：在光滑和折痕之间插值
                    Point3d smoothPoint = ComputeSmoothVertexPoint(mesh, vi, facePoints, edgeFaceMap);
                    Point3d sharpPoint = ComputeCreaseVertexPoint(mesh, creaseEdges!, vi);
                    vertexPoint = (1.0 - creaseWeight) * smoothPoint + creaseWeight * sharpPoint;
                }
                else
                {
                    // 内部光滑顶点
                    vertexPoint = ComputeSmoothVertexPoint(mesh, vi, facePoints, edgeFaceMap);
                }

                vertexPointIndices[vi] = result.Vertices.AddVertex(vertexPoint);
            }

            // ========== 第四步：构建新面 ==========
            for (int fi = 0; fi < originalFaceCount; fi++)
            {
                var face = mesh.Faces[fi];
                var indices = face.VertexIndices;
                int n = indices.Count;

                // 获取面点索引
                int facePointIdx = fi;

                // 获取每条边的边点索引
                var faceEdgePointIndices = new int[n];
                for (int i = 0; i < n; i++)
                {
                    int a = indices[i];
                    int b = indices[(i + 1) % n];
                    long key = MakeEdgeKey(a, b);
                    faceEdgePointIndices[i] = edgeVertexMap[key];
                }

                if (n == 4)
                {
                    // 四边形面分裂为4个四边形
                    int v0 = vertexPointIndices[indices[0]];
                    int v1 = vertexPointIndices[indices[1]];
                    int v2 = vertexPointIndices[indices[2]];
                    int v3 = vertexPointIndices[indices[3]];

                    int e01 = faceEdgePointIndices[0];
                    int e12 = faceEdgePointIndices[1];
                    int e23 = faceEdgePointIndices[2];
                    int e30 = faceEdgePointIndices[3];

                    result.Faces.AddFace(new QuadFace(v0, e01, facePointIdx, e30));
                    result.Faces.AddFace(new QuadFace(e01, v1, e12, facePointIdx));
                    result.Faces.AddFace(new QuadFace(facePointIdx, e12, v2, e23));
                    result.Faces.AddFace(new QuadFace(e30, facePointIdx, e23, v3));
                }
                else if (n == 3)
                {
                    // 三角形面分裂为3个四边形
                    // 三角形面会产生奇异点（面点的价=3而非4）
                    int v0 = vertexPointIndices[indices[0]];
                    int v1 = vertexPointIndices[indices[1]];
                    int v2 = vertexPointIndices[indices[2]];

                    int e01 = faceEdgePointIndices[0];
                    int e12 = faceEdgePointIndices[1];
                    int e20 = faceEdgePointIndices[2];

                    result.Faces.AddFace(new QuadFace(v0, e01, facePointIdx, e20));
                    result.Faces.AddFace(new QuadFace(e01, v1, e12, facePointIdx));
                    result.Faces.AddFace(new QuadFace(e20, facePointIdx, e12, v2));
                }
                else
                {
                    // Ngon面：每个顶点生成一个四边形
                    for (int i = 0; i < n; i++)
                    {
                        int vi = vertexPointIndices[indices[i]];
                        int eCurr = faceEdgePointIndices[i];
                        int ePrev = faceEdgePointIndices[(i + n - 1) % n];

                        result.Faces.AddFace(new QuadFace(vi, eCurr, facePointIdx, ePrev));
                    }
                }
            }

            result.ComputeNormals();
            return result;
        }

        /// <summary>
        /// 计算面点（面顶点的平均值）
        /// </summary>
        private static Point3d ComputeFacePoint(Mesh mesh, int faceIndex)
        {
            var indices = mesh.Faces[faceIndex].VertexIndices;
            double x = 0, y = 0, z = 0;
            int count = indices.Count;

            for (int i = 0; i < count; i++)
            {
                Point3d v = mesh.Vertices[indices[i]];
                x += v.X;
                y += v.Y;
                z += v.Z;
            }

            return new Point3d(x / count, y / count, z / count);
        }

        /// <summary>
        /// 计算光滑边点
        /// 内部边：EP = (V0 + V1) / 2 + (F0 + F1) / 2，再除以2
        /// 即 EP = (V0 + V1 + F0 + F1) / 4
        /// </summary>
        private static Point3d ComputeSmoothEdgePoint(Mesh mesh, int v0, int v1,
            List<int> adjacentFaces, Point3d[] facePoints)
        {
            Point3d p0 = mesh.Vertices[v0];
            Point3d p1 = mesh.Vertices[v1];

            // 边端点平均
            double x = (p0.X + p1.X) / 2.0;
            double y = (p0.Y + p1.Y) / 2.0;
            double z = (p0.Z + p1.Z) / 2.0;

            // 相邻面点平均
            double fx = 0, fy = 0, fz = 0;
            for (int i = 0; i < adjacentFaces.Count; i++)
            {
                Point3d fp = facePoints[adjacentFaces[i]];
                fx += fp.X;
                fy += fp.Y;
                fz += fp.Z;
            }
            fx /= adjacentFaces.Count;
            fy /= adjacentFaces.Count;
            fz /= adjacentFaces.Count;

            // 最终边点 = (边端点平均 + 面点平均) / 2
            return new Point3d(
                (x + fx) / 2.0,
                (y + fy) / 2.0,
                (z + fz) / 2.0);
        }

        /// <summary>
        /// 计算光滑顶点点
        /// Catmull-Clark公式：VP = Q/4 + 2R/4 + (n-3)S/n
        /// Q = 相邻面点平均，R = 相邻边中点平均，S = 原顶点，n = 价
        /// 等价于：VP = (Q + 2R + (n-3)S) / n
        /// </summary>
        private static Point3d ComputeSmoothVertexPoint(Mesh mesh, int vertexIndex,
            Point3d[] facePoints, Dictionary<long, List<int>> edgeFaceMap)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var adjacentFaces = mesh.GetVertexAdjacentFaces(vertexIndex);
            var adjacentVertices = mesh.GetVertexAdjacentVertices(vertexIndex);
            int n = adjacentVertices.Count;

            if (n == 0)
                return S;

            // Q = 相邻面点平均
            double qx = 0, qy = 0, qz = 0;
            for (int i = 0; i < adjacentFaces.Count; i++)
            {
                Point3d fp = facePoints[adjacentFaces[i]];
                qx += fp.X;
                qy += fp.Y;
                qz += fp.Z;
            }
            qx /= adjacentFaces.Count;
            qy /= adjacentFaces.Count;
            qz /= adjacentFaces.Count;

            // R = 相邻边中点平均
            double rx = 0, ry = 0, rz = 0;
            for (int i = 0; i < adjacentVertices.Count; i++)
            {
                Point3d neighbor = mesh.Vertices[adjacentVertices[i]];
                // 边中点 = (S + neighbor) / 2
                rx += (S.X + neighbor.X) / 2.0;
                ry += (S.Y + neighbor.Y) / 2.0;
                rz += (S.Z + neighbor.Z) / 2.0;
            }
            rx /= adjacentVertices.Count;
            ry /= adjacentVertices.Count;
            rz /= adjacentVertices.Count;

            // VP = Q/4 + 2R/4 + (n-3)S/n
            // 等价于：VP = (Q + 2R + (n-3)*S) / n
            double vpX = (qx + 2.0 * rx + (n - 3) * S.X) / n;
            double vpY = (qy + 2.0 * ry + (n - 3) * S.Y) / n;
            double vpZ = (qz + 2.0 * rz + (n - 3) * S.Z) / n;

            return new Point3d(vpX, vpY, vpZ);
        }

        /// <summary>
        /// 计算边界顶点点
        /// 边界规则：VP = (1/8) * V_prev + (6/8) * V + (1/8) * V_next
        /// 其中V_prev和V_next是沿边界的两个相邻顶点
        /// </summary>
        private static Point3d ComputeBoundaryVertexPoint(Mesh mesh, int vertexIndex)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var neighbors = mesh.GetVertexAdjacentVertices(vertexIndex);

            if (neighbors.Count < 2)
                return S;

            // 找到边界上的两个相邻顶点
            var boundaryNeighbors = FindBoundaryNeighbors(mesh, vertexIndex, neighbors);

            if (boundaryNeighbors.Count >= 2)
            {
                Point3d prev = mesh.Vertices[boundaryNeighbors[0]];
                Point3d next = mesh.Vertices[boundaryNeighbors[1]];
                return new Point3d(
                    (prev.X + 6.0 * S.X + next.X) / 8.0,
                    (prev.Y + 6.0 * S.Y + next.Y) / 8.0,
                    (prev.Z + 6.0 * S.Z + next.Z) / 8.0);
            }

            // 退化情况：只有一个边界邻居
            if (boundaryNeighbors.Count == 1)
            {
                Point3d neighbor = mesh.Vertices[boundaryNeighbors[0]];
                return new Point3d(
                    (neighbor.X + 6.0 * S.X) / 7.0,
                    (neighbor.Y + 6.0 * S.Y) / 7.0,
                    (neighbor.Z + 6.0 * S.Z) / 7.0);
            }

            return S;
        }

        /// <summary>
        /// 计算折痕顶点点
        /// 折痕规则：VP = (1/8) * V_prev + (6/8) * V + (1/8) * V_next
        /// 其中V_prev和V_next是沿折痕边的两个相邻顶点
        /// </summary>
        private static Point3d ComputeCreaseVertexPoint(Mesh mesh, CreaseEdges creaseEdges, int vertexIndex)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var connectedCreaseEdges = creaseEdges.GetConnectedCreaseEdges(vertexIndex);

            if (connectedCreaseEdges.Count < 2)
            {
                // 少于2条折痕边连接的顶点，退化为边界规则或直接返回
                if (connectedCreaseEdges.Count == 1)
                {
                    Point3d neighbor = mesh.Vertices[connectedCreaseEdges[0].otherVertex];
                    return new Point3d(
                        (neighbor.X + 6.0 * S.X) / 7.0,
                        (neighbor.Y + 6.0 * S.Y) / 7.0,
                        (neighbor.Z + 6.0 * S.Z) / 7.0);
                }
                return S;
            }

            // 取前两条折痕边的对端顶点
            Point3d prev = mesh.Vertices[connectedCreaseEdges[0].otherVertex];
            Point3d next = mesh.Vertices[connectedCreaseEdges[1].otherVertex];

            return new Point3d(
                (prev.X + 6.0 * S.X + next.X) / 8.0,
                (prev.Y + 6.0 * S.Y + next.Y) / 8.0,
                (prev.Z + 6.0 * S.Z + next.Z) / 8.0);
        }

        /// <summary>
        /// 查找顶点在边界上的相邻顶点
        /// </summary>
        private static List<int> FindBoundaryNeighbors(Mesh mesh, int vertexIndex, List<int> neighbors)
        {
            var boundaryNeighbors = new List<int>();
            var edgeFaceCount = BuildEdgeFaceCountMap(mesh);

            foreach (int neighbor in neighbors)
            {
                long key = MakeEdgeKey(vertexIndex, neighbor);
                if (edgeFaceCount.TryGetValue(key, out int count) && count == 1)
                {
                    boundaryNeighbors.Add(neighbor);
                }
            }

            return boundaryNeighbors;
        }

        #endregion

        #region 极限曲面点计算

        /// <summary>
        /// 计算Catmull-Clark极限曲面上的点位置
        /// 深度参考 Blender OpenSubdiv 集成和 Halstead et al. 1993 论文
        /// 
        /// 极限点公式（Halstead 1993）：
        /// - 光滑内部顶点：P_limit = (n-2)/n * P + 3/(n*n) * R + 1/(n*n) * Q
        ///   其中 Q = 相邻面点平均，R = 相邻边中点平均，P = 原顶点，n = 价
        /// - 边界顶点：P_limit = (1/8)*V_prev + (6/8)*V + (1/8)*V_next
        /// - 角点：P_limit = P（不变）
        /// - 折痕顶点：在光滑和折痕之间按权重插值
        /// 
        /// 优势：无需多次细分迭代，直接计算极限位置的精确坐标
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="creaseEdges">折痕边和顶点折痕集合（可选）</param>
        /// <returns>每个顶点对应的极限曲面点位置</returns>
        public static Point3d[] ComputeLimitPoints(Mesh mesh, CreaseEdges? creaseEdges = null)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            int vertexCount = mesh.VertexCount;
            var limitPoints = new Point3d[vertexCount];

            var boundaryVertexSet = new HashSet<int>(mesh.GetBoundaryVertices());

            // 预计算面点
            var facePoints = new Point3d[mesh.FaceCount];
            for (int fi = 0; fi < mesh.FaceCount; fi++)
                facePoints[fi] = ComputeFacePoint(mesh, fi);

            for (int vi = 0; vi < vertexCount; vi++)
            {
                double vertexCrease = GetVertexCreaseWeight(creaseEdges, vi);
                bool isBoundary = boundaryVertexSet.Contains(vi);

                if (vertexCrease >= 1.0 - 1e-10)
                {
                    // 完全折痕/角点：位置不变
                    limitPoints[vi] = mesh.Vertices[vi];
                }
                else if (isBoundary && vertexCrease < 1e-10)
                {
                    // 边界顶点（无折痕）：使用边界极限规则
                    limitPoints[vi] = ComputeBoundaryLimitPoint(mesh, vi);
                }
                else if (vertexCrease > 1e-10)
                {
                    // 半折痕顶点：在光滑极限点和折痕极限点之间插值
                    Point3d smoothLimit = ComputeSmoothLimitPoint(mesh, vi, facePoints);
                    Point3d creaseLimit = ComputeCreaseLimitPoint(mesh, creaseEdges!, vi);
                    limitPoints[vi] = (1.0 - vertexCrease) * smoothLimit + vertexCrease * creaseLimit;
                }
                else
                {
                    // 内部光滑顶点：Halstead极限点公式
                    limitPoints[vi] = ComputeSmoothLimitPoint(mesh, vi, facePoints);
                }
            }

            return limitPoints;
        }

        /// <summary>
        /// 计算Catmull-Clark极限曲面上的法线
        /// 参考Halstead et al. 1993的极限法线公式
        /// 
        /// 极限法线 = τ1 × τ2，其中τ1和τ2是极限曲面的偏导数方向
        /// 简化实现：使用1环邻域的加权法线平均
        /// </summary>
        /// <param name="mesh">输入网格</param>
        /// <param name="creaseEdges">折痕边和顶点折痕集合（可选）</param>
        /// <returns>每个顶点对应的极限曲面法线</returns>
        public static Vector3d[] ComputeLimitNormals(Mesh mesh, CreaseEdges? creaseEdges = null)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            int vertexCount = mesh.VertexCount;
            var limitNormals = new Vector3d[vertexCount];

            for (int vi = 0; vi < vertexCount; vi++)
            {
                var adjacentFaces = mesh.GetVertexAdjacentFaces(vi);
                if (adjacentFaces.Count == 0)
                {
                    limitNormals[vi] = Vector3d.ZAxis;
                    continue;
                }

                // 加权法线平均：按邻域面的面积加权
                double totalArea = 0;
                double nx = 0, ny = 0, nz = 0;

                foreach (int fi in adjacentFaces)
                {
                    var face = mesh.Faces[fi];
                    var indices = face.VertexIndices;
                    if (indices.Count < 3) continue;

                    // 计算面法线和面积
                    Point3d p0 = mesh.Vertices[indices[0]];
                    Point3d p1 = mesh.Vertices[indices[1]];
                    Point3d p2 = mesh.Vertices[indices[2]];

                    Vector3d e1 = p1 - p0;
                    Vector3d e2 = p2 - p0;
                    Vector3d faceNormal = e1.Cross(e2);
                    double area = faceNormal.Length;

                    if (area > 1e-15)
                    {
                        nx += faceNormal.X;
                        ny += faceNormal.Y;
                        nz += faceNormal.Z;
                        totalArea += area;
                    }
                }

                if (totalArea > 1e-15)
                {
                    var normal = new Vector3d(nx, ny, nz);
                    limitNormals[vi] = normal.Normalized;
                }
                else
                {
                    limitNormals[vi] = Vector3d.ZAxis;
                }
            }

            return limitNormals;
        }

        /// <summary>
        /// 计算光滑内部顶点的极限点
        /// Halstead公式：P_limit = (n-2)/n * P + 3/(n*n) * R + 1/(n*n) * Q
        /// </summary>
        private static Point3d ComputeSmoothLimitPoint(Mesh mesh, int vertexIndex, Point3d[] facePoints)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var adjacentFaces = mesh.GetVertexAdjacentFaces(vertexIndex);
            var adjacentVertices = mesh.GetVertexAdjacentVertices(vertexIndex);
            int n = adjacentVertices.Count;

            if (n == 0)
                return S;

            // Q = 相邻面点平均
            double qx = 0, qy = 0, qz = 0;
            for (int i = 0; i < adjacentFaces.Count; i++)
            {
                Point3d fp = facePoints[adjacentFaces[i]];
                qx += fp.X;
                qy += fp.Y;
                qz += fp.Z;
            }
            qx /= adjacentFaces.Count;
            qy /= adjacentFaces.Count;
            qz /= adjacentFaces.Count;

            // R = 相邻边中点平均
            double rx = 0, ry = 0, rz = 0;
            for (int i = 0; i < adjacentVertices.Count; i++)
            {
                Point3d neighbor = mesh.Vertices[adjacentVertices[i]];
                rx += (S.X + neighbor.X) / 2.0;
                ry += (S.Y + neighbor.Y) / 2.0;
                rz += (S.Z + neighbor.Z) / 2.0;
            }
            rx /= adjacentVertices.Count;
            ry /= adjacentVertices.Count;
            rz /= adjacentVertices.Count;

            // P_limit = (n-2)/n * S + 3/(n*n) * R + 1/(n*n) * Q
            double invN = 1.0 / n;
            double limitX = (n - 2) * invN * S.X + 3.0 * invN * invN * rx + invN * invN * qx;
            double limitY = (n - 2) * invN * S.Y + 3.0 * invN * invN * ry + invN * invN * qy;
            double limitZ = (n - 2) * invN * S.Z + 3.0 * invN * invN * rz + invN * invN * qz;

            return new Point3d(limitX, limitY, limitZ);
        }

        /// <summary>
        /// 计算边界顶点的极限点
        /// 边界极限规则：P_limit = (1/8)*V_prev + (6/8)*V + (1/8)*V_next
        /// </summary>
        private static Point3d ComputeBoundaryLimitPoint(Mesh mesh, int vertexIndex)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var neighbors = mesh.GetVertexAdjacentVertices(vertexIndex);

            if (neighbors.Count < 2)
                return S;

            var boundaryNeighbors = FindBoundaryNeighbors(mesh, vertexIndex, neighbors);

            if (boundaryNeighbors.Count >= 2)
            {
                Point3d prev = mesh.Vertices[boundaryNeighbors[0]];
                Point3d next = mesh.Vertices[boundaryNeighbors[1]];
                return new Point3d(
                    (prev.X + 6.0 * S.X + next.X) / 8.0,
                    (prev.Y + 6.0 * S.Y + next.Y) / 8.0,
                    (prev.Z + 6.0 * S.Z + next.Z) / 8.0);
            }

            if (boundaryNeighbors.Count == 1)
            {
                Point3d neighbor = mesh.Vertices[boundaryNeighbors[0]];
                return new Point3d(
                    (neighbor.X + 6.0 * S.X) / 7.0,
                    (neighbor.Y + 6.0 * S.Y) / 7.0,
                    (neighbor.Z + 6.0 * S.Z) / 7.0);
            }

            return S;
        }

        /// <summary>
        /// 计算折痕顶点的极限点
        /// 折痕极限规则：P_limit = (1/8)*V_prev + (6/8)*V + (1/8)*V_next
        /// 其中V_prev和V_next是沿折痕边的两个相邻顶点
        /// </summary>
        private static Point3d ComputeCreaseLimitPoint(Mesh mesh, CreaseEdges creaseEdges, int vertexIndex)
        {
            Point3d S = mesh.Vertices[vertexIndex];
            var connectedCreaseEdges = creaseEdges.GetConnectedCreaseEdges(vertexIndex);

            if (connectedCreaseEdges.Count < 2)
            {
                if (connectedCreaseEdges.Count == 1)
                {
                    Point3d neighbor = mesh.Vertices[connectedCreaseEdges[0].otherVertex];
                    return new Point3d(
                        (neighbor.X + 6.0 * S.X) / 7.0,
                        (neighbor.Y + 6.0 * S.Y) / 7.0,
                        (neighbor.Z + 6.0 * S.Z) / 7.0);
                }
                return S;
            }

            Point3d prev = mesh.Vertices[connectedCreaseEdges[0].otherVertex];
            Point3d next = mesh.Vertices[connectedCreaseEdges[1].otherVertex];

            return new Point3d(
                (prev.X + 6.0 * S.X + next.X) / 8.0,
                (prev.Y + 6.0 * S.Y + next.Y) / 8.0,
                (prev.Z + 6.0 * S.Z + next.Z) / 8.0);
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 构造边的唯一键
        /// 使用较小索引作为高32位，较大索引作为低32位
        /// 与 MeshTopologyRepair.MakeEdgeKey 保持一致
        /// </summary>
        private static long MakeEdgeKey(int v0, int v1)
        {
            int lo = Math.Min(v0, v1);
            int hi = Math.Max(v0, v1);
            return ((long)lo << 32) | (uint)hi;
        }

        /// <summary>
        /// 构建边-面邻接映射
        /// </summary>
        private static Dictionary<long, List<int>> BuildEdgeFaceMap(Mesh mesh)
        {
            var map = new Dictionary<long, List<int>>();
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!map.ContainsKey(key))
                        map[key] = [];
                    map[key].Add(fi);
                }
            }
            return map;
        }

        /// <summary>
        /// 构建边-面计数映射
        /// </summary>
        private static Dictionary<long, int> BuildEdgeFaceCountMap(Mesh mesh)
        {
            var map = new Dictionary<long, int>();
            for (int fi = 0; fi < mesh.Faces.Count; fi++)
            {
                var indices = mesh.Faces[fi].VertexIndices;
                for (int j = 0; j < indices.Count; j++)
                {
                    int a = indices[j];
                    int b = indices[(j + 1) % indices.Count];
                    long key = MakeEdgeKey(a, b);
                    if (!map.ContainsKey(key))
                        map[key] = 0;
                    map[key]++;
                }
            }
            return map;
        }

        #endregion
    }
}
