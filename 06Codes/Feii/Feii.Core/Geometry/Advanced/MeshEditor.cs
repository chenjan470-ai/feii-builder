using Feii.Core.Geometry.Collections;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格编辑操作
    /// 参考 Blender BM_edge_split / BM_face_split / bmo_poke
    /// 和 FreeCAD MeshTopoAlgorithm / MeshLab TopologicalOp
    /// 提供低级网格拓扑编辑操作，供 MeshMeshCut 和 MeshBoolean 使用
    /// </summary>
    public static class MeshEditor
    {
        #region PokeTriangle - 面内插入顶点

        /// <summary>
        /// 在三角形面内插入一个顶点，将三角形分裂为3个子三角形
        /// 参考 Blender bmo_poke_exec 和 FreeCAD InsertVertex
        /// </summary>
        /// <param name="mesh">目标网格</param>
        /// <param name="faceIndex">要分裂的面索引</param>
        /// <param name="point">插入点坐标</param>
        /// <returns>分裂结果信息</returns>
        public static PokeTriangleResult PokeTriangle(Mesh mesh, int faceIndex, Point3d point)
        {
            if (mesh == null || faceIndex < 0 || faceIndex >= mesh.FaceCount)
                return PokeTriangleResult.Failed;

            var face = mesh.Faces[faceIndex];
            var indices = face.VertexIndices;

            if (indices.Count < 3)
                return PokeTriangleResult.Failed;

            // 添加新顶点
            int newVertexIndex = mesh.Vertices.AddVertex(point);

            // 将原面替换为第一个子三角形
            int v0 = indices[0], v1 = indices[1], v2 = indices[2];

            if (indices.Count == 3)
            {
                // 三角形 -> 3个三角形
                mesh.Faces[faceIndex] = new TriFace(v0, v1, newVertexIndex);
                int newFace1 = mesh.Faces.AddFace(new TriFace(v1, v2, newVertexIndex));
                int newFace2 = mesh.Faces.AddFace(new TriFace(v2, v0, newVertexIndex));

                mesh.InvalidateTopologyCache();
                return new PokeTriangleResult(newVertexIndex, faceIndex, newFace1, newFace2);
            }
            else if (indices.Count == 4)
            {
                // 四边形 -> 4个三角形
                int v3 = indices[3];
                mesh.Faces[faceIndex] = new TriFace(v0, v1, newVertexIndex);
                int newFace1 = mesh.Faces.AddFace(new TriFace(v1, v2, newVertexIndex));
                int newFace2 = mesh.Faces.AddFace(new TriFace(v2, v3, newVertexIndex));
                int newFace3 = mesh.Faces.AddFace(new TriFace(v3, v0, newVertexIndex));

                mesh.InvalidateTopologyCache();
                return new PokeTriangleResult(newVertexIndex, faceIndex, newFace1, newFace2, newFace3);
            }
            else
            {
                // Ngon -> N个三角形
                var newFaces = new int[indices.Count - 1];
                mesh.Faces[faceIndex] = new TriFace(indices[0], indices[1], newVertexIndex);
                for (int i = 1; i < indices.Count - 1; i++)
                {
                    newFaces[i - 1] = mesh.Faces.AddFace(
                        new TriFace(indices[i], indices[(i + 1) % indices.Count], newVertexIndex));
                }

                mesh.InvalidateTopologyCache();
                return new PokeTriangleResult(newVertexIndex, faceIndex, newFaces);
            }
        }

        /// <summary>
        /// PokeTriangle 操作结果
        /// </summary>
        public struct PokeTriangleResult
        {
            /// <summary>是否成功</summary>
            public bool Success;

            /// <summary>新创建的顶点索引</summary>
            public int NewVertexIndex;

            /// <summary>替换后的原始面索引</summary>
            public int OriginalFaceIndex;

            /// <summary>新创建的面索引列表（不包含替换的原始面）</summary>
            public int[] NewFaceIndices;

            public PokeTriangleResult(int newVertexIndex, int originalFaceIndex, params int[] newFaceIndices)
            {
                Success = true;
                NewVertexIndex = newVertexIndex;
                OriginalFaceIndex = originalFaceIndex;
                NewFaceIndices = newFaceIndices;
            }

            public static PokeTriangleResult Failed => new() { Success = false, NewVertexIndex = -1, NewFaceIndices = [] };
        }

        #endregion

        #region SplitEdge - 边上插入顶点

        /// <summary>
        /// 在边上插入一个顶点，分裂该边及相邻面
        /// 参考 Blender BM_edge_split 和 FreeCAD SplitEdge
        /// </summary>
        /// <param name="mesh">目标网格</param>
        /// <param name="v0">边的第一个顶点索引</param>
        /// <param name="v1">边的第二个顶点索引</param>
        /// <param name="point">插入点坐标</param>
        /// <returns>分裂结果信息</returns>
        public static SplitEdgeResult SplitEdge(Mesh mesh, int v0, int v1, Point3d point)
        {
            if (mesh == null || v0 < 0 || v1 < 0 || v0 == v1)
                return SplitEdgeResult.Failed;

            // 添加新顶点
            int newVertexIndex = mesh.Vertices.AddVertex(point);

            // 查找共享该边的面
            var adjacentFaces = mesh.GetEdgeAdjacentFaces(v0, v1);

            if (adjacentFaces.Count == 0)
            {
                // 没有面引用此边，只添加顶点
                mesh.InvalidateTopologyCache();
                return new SplitEdgeResult(newVertexIndex, []);
            }

            var newFaces = new List<int>();

            foreach (int fi in adjacentFaces)
            {
                var face = mesh.Faces[fi];
                var indices = face.VertexIndices;

                // 找到边在面中的位置
                int posA = -1;
                for (int i = 0; i < indices.Count; i++)
                {
                    if (indices[i] == v0 && indices[(i + 1) % indices.Count] == v1)
                    {
                        posA = i;
                        break;
                    }
                    if (indices[i] == v1 && indices[(i + 1) % indices.Count] == v0)
                    {
                        posA = i;
                        // 交换 v0/v1 使其与面绕序一致
                        break;
                    }
                }

                if (posA < 0) continue;

                int prevIdx = indices[posA];
                int nextIdx = indices[(posA + 1) % indices.Count];

                // 将面分裂为两个面
                // 面1: prevIdx -> newVertex -> ... (从 prevIdx 开始沿原绕序到 newVertex)
                // 面2: newVertex -> nextIdx -> ... (从 newVertex 开始沿原绕序到 nextIdx)
                var face1Verts = new List<int>();
                var face2Verts = new List<int>();

                // 收集从 nextIdx 到 prevIdx 的顶点（经过面的其余顶点）
                face1Verts.Add(prevIdx);
                face1Verts.Add(newVertexIndex);
                int idx = (posA + 1) % indices.Count; // nextIdx
                while (idx != posA)
                {
                    face2Verts.Add(indices[idx]);
                    idx = (idx + 1) % indices.Count;
                }
                face2Verts.Add(newVertexIndex);

                // 面1: prevIdx, newVertex, [从nextIdx绕回prevIdx之前的顶点]
                // 面2: nextIdx, ..., prevIdx之前的顶点, newVertex
                // 更简洁的方式：
                // 面1: prevIdx, newVertex, nextIdx, nextNext, ..., prevPrev
                // 面2: newVertex, nextIdx, nextNext, ..., prevPrev (不对)

                // 重新计算：将原面从边 (prevIdx, nextIdx) 处分裂
                // 面1: prevIdx, newVertex, nextIdx, indices[posA+2], ..., indices[posA-1]
                // 面2: newVertex, prevIdx, indices[posA-1], ..., nextIdx (不对)

                // 正确做法：沿原绕序，从 prevIdx 开始
                // 面1: prevIdx -> newVertex -> nextIdx (三角形，或继续沿原绕序)
                // 面2: prevIdx -> indices[posA-1] -> ... -> nextIdx -> newVertex (反向)

                // 更简单的实现：
                // 面1: [prevIdx, newVertex] + 从nextIdx沿原绕序到prevIdx之前的所有顶点
                // 面2: [newVertex, nextIdx] + 从nextIdx+1沿原绕序到prevIdx

                face1Verts = [prevIdx, newVertexIndex];
                face2Verts = [newVertexIndex, nextIdx];

                // 从 nextIdx 的下一个开始沿原绕序
                idx = (posA + 2) % indices.Count;
                while (idx != posA)
                {
                    face2Verts.Add(indices[idx]);
                    idx = (idx + 1) % indices.Count;
                }
                // face2Verts 最后一个应该是 prevIdx 之前的顶点
                // face1Verts 需要加上从 nextIdx 沿绕序回到 prevIdx 的顶点
                // 但实际上 face1 只有 prevIdx, newVertex, nextIdx (三角形)
                // face2 是 newVertex, nextIdx, ... , prevIdx 前一个

                // 重新实现：更清晰的方式
                // 原面的顶点序列: v[posA]=prevIdx, v[posA+1]=nextIdx, v[posA+2], ..., v[posA-1]
                // 分裂为:
                // 面1: prevIdx, newVertex, v[posA+2], ..., v[posA-1]  (如果只有3个顶点则: prevIdx, newVertex, nextIdx)
                // 面2: newVertex, nextIdx, v[posA+2], ..., v[posA-1]  (不对，这和面1重复了)

                // 正确的分裂方式（参考 Blender BM_face_split）:
                // 面1: prevIdx, newVertex, nextIdx, v[posA+2], ..., v[posA-1]
                // 面2: prevIdx, v[posA-1], ..., v[posA+2], nextIdx, newVertex
                // 但这样面1和面2覆盖了相同的区域

                // 实际上，边分裂的正确做法是：
                // 原面从 prevIdx -> nextIdx 这条边被替换为 prevIdx -> newVertex -> nextIdx
                // 这将原面分裂为两个面：
                // 面1: prevIdx, newVertex, [从nextIdx沿绕序到某个顶点] (三角形: prevIdx, newVertex, nextIdx)
                // 面2: newVertex, prevIdx, [从prevIdx逆绕序到nextIdx] (不对)

                // 最简单的正确做法：
                // 如果原面是三角形 (A, B, C)，边是 A->B
                // 分裂为: (A, newV, C) 和 (newV, B, C)
                // 如果原面是四边形 (A, B, C, D)，边是 A->B
                // 分裂为: (A, newV, C, D) 和 (newV, B, C)

                // 通用实现：
                // 面1: 从 prevIdx 沿绕序反向（逆序）到 nextIdx，中间插入 newVertex
                // 面2: 从 nextIdx 沿绕序正向到 prevIdx，中间插入 newVertex

                // 更简洁：将原面的顶点序列分成两段
                // 段1: prevIdx -> newVertex -> nextIdx (三角形)
                // 段2: newVertex -> nextIdx -> ... -> prevIdx (包含剩余顶点)

                // 实际上对于三角形 (A, B, C) 边 A-B:
                // 面1: A, newV, C (A -> newV 替换 A -> B -> C)
                // 面2: newV, B, C (newV -> B -> C)
                // 但这样面1和面2共享边 newV-C，而不是 newV-B 和 A-newV

                // 正确的三角形分裂 (A, B, C) 边 A-B:
                // 面1: A, newV, C
                // 面2: newV, B, C
                // 共享边: newV-C

                // 等等，这不对。让我重新想。
                // 原三角形 (A, B, C)，边 A->B
                // 分裂后应该是：
                // 面1: A, newV, C  (A->newV->C)
                // 面2: newV, B, C  (newV->B->C)
                // 这样面1和面2共享边 newV-C，但原边 A-B 被替换为 A-newV 和 newV-B
                // 面A-B-C 被替换为 A-newV-C 和 newV-B-C

                // 但这丢失了三角形 A-newV-B！
                // 实际上，边分裂只影响共享该边的两个面，每个面被分成两个
                // 对于三角形 (A, B, C) 边 A-B:
                // 面1: A, newV, C
                // 面2: newV, B, C
                // 这是对的！因为 A-newV-B 不是一个面，newV 在边 A-B 上

                // 对于四边形 (A, B, C, D) 边 A-B:
                // 面1: A, newV, C, D
                // 面2: newV, B, C
                // 不对，面2应该是三角形 newV, B, C
                // 面1: A, newV, D, C 不对...

                // 让我参考 FreeCAD 的 SplitEdge 实现
                // FreeCAD: 两个相邻三角形共享边，分裂后变成4个三角形
                // 对于单个三角形 (A, B, C) 边 A-B:
                // 分裂为 (A, newV, C) 和 (newV, B, C)

                // OK 让我重新实现，更清晰

                // 重新收集顶点
                var firstHalf = new List<int>();
                var secondHalf = new List<int>();

                // 从 prevIdx 开始沿绕序到 nextIdx（不含 nextIdx），加上 newVertex
                firstHalf.Add(prevIdx);
                firstHalf.Add(newVertexIndex);
                // 从 nextIdx 沿绕序到 prevIdx（不含 prevIdx）
                int cur = (posA + 1) % indices.Count; // nextIdx
                while (cur != posA)
                {
                    secondHalf.Add(indices[cur]);
                    cur = (cur + 1) % indices.Count;
                }
                // secondHalf: nextIdx, nextNext, ..., prevPrev

                // 面1: prevIdx, newVertex, secondHalf (如果secondHalf只有1个元素则是三角形)
                // 面2: newVertex, secondHalf (去掉最后一个) ... 不对

                // 正确的分裂：
                // 面1: prevIdx, newVertex, secondHalf[1..] (从nextIdx的下一个开始到最后)
                // 面2: newVertex, secondHalf[0], secondHalf[1], ... (nextIdx到最后)

                // 不对，让我用最简单的方式
                // 原面顶点序列: ..., prevIdx, nextIdx, v2, v3, ..., vk, ...
                // 分裂为:
                // 面1: prevIdx, newVertex, v2, v3, ..., vk (从newVertex沿绕序到prevIdx之前)
                // 面2: newVertex, nextIdx, v2, v3, ..., vk 不对

                // 我换一种思路。把原面的顶点序列看作一个环。
                // 边 prevIdx->nextIdx 将环分成两段:
                // 段A: prevIdx, nextIdx, v[posA+2], ..., v[posA-1] (原面全部顶点)
                // 插入 newVertex 后:
                // 面1: prevIdx, newVertex, v[posA-1], v[posA-2], ..., v[posA+2] (从prevIdx逆绕序到nextIdx)
                // 面2: newVertex, nextIdx, v[posA+2], ..., v[posA-1] (从newVertex沿绕序到prevIdx)

                // 不，这太复杂了。让我用最直接的方式。

                // 对于三角形 (A, B, C) 边 A-B (posA=0):
                // 面1: A, newV, C  (A, newV, indices[2])
                // 面2: newV, B, C  (newV, indices[1], indices[2])

                // 对于四边形 (A, B, C, D) 边 A-B (posA=0):
                // 面1: A, newV, C, D  (A, newV, indices[2], indices[3])
                // 面2: newV, B, C     (newV, indices[1], indices[2])

                // 通用: 边 prevIdx(posA)->nextIdx(posA+1)
                // 面1: prevIdx, newV, indices[posA+2], ..., indices[posA-1] (从posA+2到posA-1沿绕序)
                // 面2: newV, nextIdx, indices[posA+2], ..., indices[posA-1] (从posA+1+1到posA-1沿绕序)
                // 不对，面2应该只有 newV, nextIdx 加上从 nextIdx 绕回 prevIdx 的顶点
                // 但如果面1已经包含了那些顶点...

                // 我终于想明白了：
                // 边分裂将一个面分成两个面，共享新边 newVertex-C（对面中不在被分裂边上的顶点）
                // 对于三角形 (A, B, C) 边 A-B:
                //   对顶点是 C
                //   面1: A, newV, C
                //   面2: newV, B, C
                //   共享边: newV-C
                // 对于四边形 (A, B, C, D) 边 A-B:
                //   面1: A, newV, C, D  (A -> newV 替换 A -> B)
                //   面2: newV, B, C     (newV -> B -> C)
                //   共享边: newV-C
                // 不对，这样面1是四边形 A,newV,C,D，面2是三角形 newV,B,C
                // 但 A-newV-C-D 和 newV-B-C 的并集不等于原四边形 A-B-C-D
                // 缺了三角形 A-newV-B？不对，newV在A-B边上

                // 画图理解：四边形 ABCD，边AB上插入newV
                // 原面: A-B-C-D
                // 分裂后: A-newV-C-D 和 newV-B-C
                // A-newV-C-D 的面积 + newV-B-C 的面积 = A-B-C-D 的面积？
                // A-newV-C-D: 包含三角形 A-newV-C 和 A-C-D
                // newV-B-C: 三角形
                // A-newV-C + A-C-D + newV-B-C = A-B-C + A-C-D = A-B-C-D ✓ (因为newV在AB上)

                // OK，这个是对的！

                // 通用实现：
                // 收集从 posA+2 沿绕序到 posA 的顶点（不含 posA 和 posA+1）
                var vertsAfterEdge = new List<int>();
                cur = (posA + 2) % indices.Count;
                while (cur != posA)
                {
                    vertsAfterEdge.Add(indices[cur]);
                    cur = (cur + 1) % indices.Count;
                }
                // vertsAfterEdge: indices[posA+2], indices[posA+3], ..., indices[posA-1]

                // 面1: prevIdx, newVertex, vertsAfterEdge[0], vertsAfterEdge[1], ...
                var face1Indices = new List<int> { prevIdx, newVertexIndex };
                face1Indices.AddRange(vertsAfterEdge);

                // 面2: newVertex, nextIdx, vertsAfterEdge[0], vertsAfterEdge[1], ...
                // 但如果 vertsAfterEdge 为空（三角形），面2: newVertex, nextIdx
                // 这不够，三角形需要3个顶点
                // 对于三角形 (A, B, C) 边 A-B: vertsAfterEdge = [C]
                // 面1: A, newV, C (三角形) ✓
                // 面2: newV, B, C (三角形) ✓
                var face2Indices = new List<int> { newVertexIndex, nextIdx };
                face2Indices.AddRange(vertsAfterEdge);

                // 替换原面为面1
                mesh.Faces[fi] = CreateFaceFromIndices(face1Indices);

                // 添加面2
                int newFi = mesh.Faces.AddFace(CreateFaceFromIndices(face2Indices));
                newFaces.Add(newFi);
            }

            mesh.InvalidateTopologyCache();
            return new SplitEdgeResult(newVertexIndex, newFaces.ToArray());
        }

        private static MeshFace CreateFaceFromIndices(List<int> indices)
        {
            return indices.Count switch
            {
                3 => new TriFace(indices[0], indices[1], indices[2]),
                4 => new QuadFace(indices[0], indices[1], indices[2], indices[3]),
                _ => new NgonFace(indices)
            };
        }

        /// <summary>
        /// SplitEdge 操作结果
        /// </summary>
        public struct SplitEdgeResult
        {
            /// <summary>是否成功</summary>
            public bool Success;

            /// <summary>新创建的顶点索引</summary>
            public int NewVertexIndex;

            /// <summary>新创建的面索引列表</summary>
            public int[] NewFaceIndices;

            public SplitEdgeResult(int newVertexIndex, int[] newFaceIndices)
            {
                Success = true;
                NewVertexIndex = newVertexIndex;
                NewFaceIndices = newFaceIndices;
            }

            public static SplitEdgeResult Failed => new() { Success = false, NewVertexIndex = -1, NewFaceIndices = [] };
        }

        #endregion

        #region FlipEdge - 翻转边

        /// <summary>
        /// 翻转两个相邻三角形共享的边
        /// 参考 MeshLab FlipEdge 和 FreeCAD SwapEdge
        /// 将边 AB 替换为对角线 CD，其中 C 和 D 是两个三角形中不在边 AB 上的顶点
        /// </summary>
        /// <param name="mesh">目标网格</param>
        /// <param name="v0">边的第一个顶点索引</param>
        /// <param name="v1">边的第二个顶点索引</param>
        /// <returns>是否成功</returns>
        public static bool FlipEdge(Mesh mesh, int v0, int v1)
        {
            if (mesh == null) return false;

            var adjacentFaces = mesh.GetEdgeAdjacentFaces(v0, v1);
            if (adjacentFaces.Count != 2) return false;

            var face0 = mesh.Faces[adjacentFaces[0]];
            var face1 = mesh.Faces[adjacentFaces[1]];

            // 只支持两个三角形之间的边翻转
            if (!face0.IsTriangle || !face1.IsTriangle) return false;

            var idx0 = face0.VertexIndices;
            var idx1 = face1.VertexIndices;

            // 找到不在共享边上的两个顶点
            int c = -1, d = -1;
            foreach (int vi in idx0)
                if (vi != v0 && vi != v1) { c = vi; break; }
            foreach (int vi in idx1)
                if (vi != v0 && vi != v1) { d = vi; break; }

            if (c < 0 || d < 0) return false;

            // 检查新边 C-D 是否已存在（避免产生非流形边）
            var existingFaces = mesh.GetEdgeAdjacentFaces(c, d);
            if (existingFaces.Count > 0) return false;

            // 翻转：将 (A, B, C) 和 (A, B, D) 替换为 (C, D, A) 和 (D, C, B)
            // 需要保持一致的绕序
            // 原面0: 包含 A, B, C
            // 原面1: 包含 A, B, D
            // 新面0: C, D, A (或 C, D, B)
            // 新面1: D, C, B (或 D, C, A)

            // 保持法向一致：原面0的法向应与新面0一致
            // 面0: v0, v1, c -> c, d, v0 (如果v0在面0中v1之后)
            // 需要确定 v0, v1 在面0中的顺序
            int posV0InFace0 = -1, posV1InFace0 = -1;
            for (int i = 0; i < 3; i++)
            {
                if (idx0[i] == v0) posV0InFace0 = i;
                if (idx0[i] == v1) posV1InFace0 = i;
            }

            // 面0中 v0->v1 的方向决定了法向
            // 如果 v0 紧接 v1 之前（即 posV0+1 == posV1），则法向由 v0->v1->c 决定
            // 翻转后: c->d->v0 或 c->d->v1

            // 简化：直接用 c, d, 和原来不在共享边上的顶点
            // 面0原来是 (v0, v1, c) 或 (v1, v0, c)
            // 翻转后面0变成 (c, d, v0) 或 (c, d, v1)
            // 面1变成 (d, c, v1) 或 (d, c, v0)

            // 确定面0中 v0 和 v1 的顺序
            bool v0BeforeV1 = (posV1InFace0 == (posV0InFace0 + 1) % 3);

            if (v0BeforeV1)
            {
                // 面0: ..., v0, v1, c, ...
                // 翻转后: c, d, v0
                mesh.Faces[adjacentFaces[0]] = new TriFace(c, d, v0);
                mesh.Faces[adjacentFaces[1]] = new TriFace(d, c, v1);
            }
            else
            {
                // 面0: ..., v1, v0, c, ...
                // 翻转后: c, d, v1
                mesh.Faces[adjacentFaces[0]] = new TriFace(c, d, v1);
                mesh.Faces[adjacentFaces[1]] = new TriFace(d, c, v0);
            }

            mesh.InvalidateTopologyCache();
            return true;
        }

        #endregion

        #region RemoveFaces - 删除面

        /// <summary>
        /// 删除指定面索引集合的面，并压缩网格
        /// </summary>
        /// <param name="mesh">目标网格</param>
        /// <param name="faceIndices">要删除的面索引集合</param>
        public static void RemoveFaces(Mesh mesh, HashSet<int> faceIndices)
        {
            if (mesh == null || faceIndices.Count == 0) return;

            // 从后往前删除，避免索引偏移
            var sorted = new List<int>(faceIndices);
            sorted.Sort();
            sorted.Reverse();

            foreach (int fi in sorted)
            {
                if (fi >= 0 && fi < mesh.FaceCount)
                    mesh.Faces.RemoveAt(fi);
            }

            mesh.InvalidateTopologyCache();
        }

        #endregion

        #region FindEdge - 查找边

        /// <summary>
        /// 查找两个顶点之间的边
        /// 返回共享该边的面索引列表
        /// </summary>
        public static List<int> FindEdgeFaces(Mesh mesh, int v0, int v1)
        {
            if (mesh == null) return [];
            return mesh.GetEdgeAdjacentFaces(v0, v1);
        }

        #endregion

        #region WeldVertices - 焊接顶点

        /// <summary>
        /// 焊接距离小于容差的顶点
        /// 委托给 MeshOperations.WeldVertices
        /// </summary>
        public static void WeldVertices(Mesh mesh, double tolerance)
        {
            MeshOperations.WeldVertices(mesh, tolerance);
        }

        #endregion
    }
}
