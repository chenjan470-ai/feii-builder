using Feii.Core.Geometry.Collections;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 纯三角形网格
    /// 对标架构文档4.1.6节
    /// 仅包含三角面，提供GPU渲染优化和三角形专用操作
    /// </summary>
    public class TriMesh : Mesh
    {
        private readonly TriFaceList _triFaces;

        /// <summary>三角形面列表（覆盖基类Faces属性，提供类型安全访问）</summary>
        public override MeshFaceList Faces => _triFaces;

        /// <summary>三角形面列表（类型安全访问）</summary>
        public TriFaceList TriFaces => _triFaces;

        public TriMesh() : base()
        {
            _triFaces = new TriFaceList();
        }

        /// <summary>
        /// 优化顶点缓存，重排面索引以提高GPU缓存命中率
        /// 使用基于优先队列的Tom Forsyth算法，复杂度O(n log n)
        /// 参考Tom Forsyth的Linear-Speed Vertex Cache Optimisation
        /// </summary>
        public void OptimizeVertexCache()
        {
            if (_triFaces.Count == 0) return;

            const int cacheSize = 24;
            const float lastTriScore = 0.75f;
            const float valenceBoostScale = 2.0f;
            const float valenceBoostPower = 0.5f;
            const float decachePower = 1.5f;

            // 计算每个顶点的活跃面数量（valence）
            var vertexValence = new int[Vertices.Count];
            var vertexActiveFaces = new List<int>[Vertices.Count];
            for (int i = 0; i < Vertices.Count; i++)
                vertexActiveFaces[i] = new List<int>();

            for (int fi = 0; fi < _triFaces.Count; fi++)
            {
                var face = _triFaces[fi];
                var idx = face.Indices;
                vertexValence[idx.V0]++;
                vertexValence[idx.V1]++;
                vertexValence[idx.V2]++;
                vertexActiveFaces[idx.V0].Add(fi);
                vertexActiveFaces[idx.V1].Add(fi);
                vertexActiveFaces[idx.V2].Add(fi);
            }

            // 计算顶点分数（基于valence）
            var vertexScores = new float[Vertices.Count];
            for (int vi = 0; vi < Vertices.Count; vi++)
            {
                if (vertexValence[vi] == 0)
                    vertexScores[vi] = -1.0f;
                else
                    vertexScores[vi] = valenceBoostScale * MathF.Pow(vertexValence[vi], -valenceBoostPower);
            }

            // 计算初始面分数并构建优先队列
            // 使用负分数使 PriorityQueue 成为最大堆（默认是最小堆）
            var faceAdded = new bool[_triFaces.Count];
            var faceScores = new float[_triFaces.Count];
            var priorityQueue = new PriorityQueue<int, float>();

            for (int fi = 0; fi < _triFaces.Count; fi++)
            {
                var face = _triFaces[fi];
                var idx = face.Indices;
                faceScores[fi] = vertexScores[idx.V0] + vertexScores[idx.V1] + vertexScores[idx.V2];
                priorityQueue.Enqueue(fi, -faceScores[fi]);
            }

            // 顶点缓存（使用数组模拟环形缓存）
            var cache = new int[cacheSize];
            var cachePosition = new int[Vertices.Count]; // -1表示不在缓存中
            for (int i = 0; i < Vertices.Count; i++)
                cachePosition[i] = -1;
            int cacheHead = 0;
            int cacheCount = 0;

            var newFaceOrder = new List<int>(_triFaces.Count);

            while (priorityQueue.Count > 0 && newFaceOrder.Count < _triFaces.Count)
            {
                // 获取最高分数的面
                int bestFace = priorityQueue.Dequeue();

                // 检查面是否已添加（可能因为分数更新被多次入队）
                if (faceAdded[bestFace])
                    continue;

                // 验证面分数是否是最新的（避免使用过期的分数）
                var face = _triFaces[bestFace];
                var idx = face.Indices;
                float currentScore = vertexScores[idx.V0] + vertexScores[idx.V1] + vertexScores[idx.V2];
                if (currentScore < faceScores[bestFace] - 0.001f)
                {
                    // 分数已过期，重新入队
                    faceScores[bestFace] = currentScore;
                    priorityQueue.Enqueue(bestFace, -currentScore);
                    continue;
                }

                // 添加面到输出
                newFaceOrder.Add(bestFace);
                faceAdded[bestFace] = true;

                // 更新顶点缓存和分数
                var verticesToUpdate = new List<int>();
                foreach (var vi in new[] { idx.V0, idx.V1, idx.V2 })
                {
                    // 减少顶点的活跃面数量
                    vertexValence[vi]--;

                    // 如果顶点不在缓存中，添加到缓存
                    if (cachePosition[vi] < 0)
                    {
                        // 如果缓存已满，移除最旧的顶点
                        if (cacheCount >= cacheSize)
                        {
                            int oldVi = cache[cacheHead];
                            cachePosition[oldVi] = -1;
                            verticesToUpdate.Add(oldVi);
                        }
                        else
                        {
                            cacheCount++;
                        }

                        // 添加新顶点到缓存
                        int pos = (cacheHead + cacheCount - 1) % cacheSize;
                        cache[pos] = vi;
                        cachePosition[vi] = pos;
                        verticesToUpdate.Add(vi);
                    }
                    else
                    {
                        // 顶点已在缓存中，需要更新其分数
                        verticesToUpdate.Add(vi);
                    }
                }

                // 更新缓存中所有顶点的分数
                // 使用时间衰减：越旧的顶点分数越低
                for (int ci = 0; ci < cacheCount; ci++)
                {
                    int cacheIdx = (cacheHead + ci) % cacheSize;
                    int cachedVi = cache[cacheIdx];
                    int age = cacheCount - 1 - ci;

                    float baseScore;
                    if (cachedVi >= 0 && cachedVi < Vertices.Count && vertexValence[cachedVi] > 0)
                    {
                        baseScore = valenceBoostScale * MathF.Pow(vertexValence[cachedVi], -valenceBoostPower);
                    }
                    else
                    {
                        baseScore = 0;
                    }

                    // 根据缓存位置计算衰减分数
                    if (age < 3)
                        vertexScores[cachedVi] = lastTriScore + baseScore;
                    else
                        vertexScores[cachedVi] = baseScore * MathF.Pow((cacheSize - age) / (float)cacheSize, decachePower);
                }

                // 更新不在缓存中但活跃面数量改变的顶点分数
                foreach (var vi in verticesToUpdate)
                {
                    if (cachePosition[vi] < 0 && vi >= 0 && vi < Vertices.Count && vertexValence[vi] > 0)
                    {
                        vertexScores[vi] = valenceBoostScale * MathF.Pow(vertexValence[vi], -valenceBoostPower);
                    }
                }

                // 更新受影响面的分数并重新入队
                foreach (var vi in verticesToUpdate)
                {
                    if (vi >= 0 && vi < Vertices.Count)
                    {
                        foreach (var affectedFi in vertexActiveFaces[vi])
                        {
                            if (!faceAdded[affectedFi])
                            {
                                var affectedFace = _triFaces[affectedFi];
                                var affectedIdx = affectedFace.Indices;
                                float newScore = vertexScores[affectedIdx.V0] + vertexScores[affectedIdx.V1] + vertexScores[affectedIdx.V2];
                                faceScores[affectedFi] = newScore;
                                priorityQueue.Enqueue(affectedFi, -newScore);
                            }
                        }
                    }
                }

                // 推进缓存头指针（移除最旧的顶点）
                if (cacheCount >= cacheSize)
                {
                    cacheHead = (cacheHead + 1) % cacheSize;
                }
            }

            // 处理剩余未添加的面（如果有）
            for (int fi = 0; fi < _triFaces.Count; fi++)
            {
                if (!faceAdded[fi])
                    newFaceOrder.Add(fi);
            }

            // 重排面列表
            var reorderedFaces = new TriFace[_triFaces.Count];
            for (int i = 0; i < newFaceOrder.Count; i++)
                reorderedFaces[i] = _triFaces[newFaceOrder[i]];

            _triFaces.Clear();
            foreach (var face in reorderedFaces)
                _triFaces.AddFace(face);
        }

        /// <summary>
        /// 生成三角形条带
        /// </summary>
        /// <returns>三角形条带列表，每条条带为顶点索引序列</returns>
        public List<List<int>> GenerateStrips()
        {
            var strips = new List<List<int>>();
            var usedFaces = new HashSet<int>();

            for (int startFace = 0; startFace < _triFaces.Count; startFace++)
            {
                if (usedFaces.Contains(startFace)) continue;

                var strip = new List<int>();
                var face = _triFaces[startFace];
                strip.Add(face.Indices.V0);
                strip.Add(face.Indices.V1);
                strip.Add(face.Indices.V2);
                usedFaces.Add(startFace);

                int currentEdge0 = face.Indices.V1;
                int currentEdge1 = face.Indices.V2;
                bool flip = false;

                while (true)
                {
                    int nextFace = -1;
                    for (int fi = 0; fi < _triFaces.Count; fi++)
                    {
                        if (usedFaces.Contains(fi)) continue;
                        var f = _triFaces[fi];
                        var indices = new[] { f.Indices.V0, f.Indices.V1, f.Indices.V2 };

                        bool hasEdge0 = false, hasEdge1 = false;
                        int otherVertex = -1;
                        for (int i = 0; i < 3; i++)
                        {
                            if (indices[i] == currentEdge0) hasEdge0 = true;
                            else if (indices[i] == currentEdge1) hasEdge1 = true;
                            else otherVertex = indices[i];
                        }

                        if (hasEdge0 && hasEdge1)
                        {
                            nextFace = fi;
                            strip.Add(otherVertex);
                            usedFaces.Add(fi);
                            currentEdge0 = currentEdge1;
                            currentEdge1 = otherVertex;
                            flip = !flip;
                            break;
                        }
                    }

                    if (nextFace < 0) break;
                }

                if (strip.Count >= 3)
                    strips.Add(strip);
            }

            return strips;
        }

        /// <summary>
        /// 获取GPU顶点布局信息
        /// </summary>
        /// <returns>顶点布局描述（位置+法线+纹理坐标的字节偏移和步长）</returns>
        public (int Stride, int PositionOffset, int NormalOffset, int TexCoordOffset) GetGpuLayout()
        {
            int stride = 12; // Position: 3 * float
            int posOffset = 0;
            int normalOffset = -1;
            int texCoordOffset = -1;

            if (Normals.Count == Vertices.Count)
            {
                normalOffset = stride;
                stride += 12; // Normal: 3 * float
            }

            if (TextureCoordinates.Count == Vertices.Count)
            {
                texCoordOffset = stride;
                stride += 8; // TexCoord: 2 * float
            }

            return (stride, posOffset, normalOffset, texCoordOffset);
        }

        /// <summary>
        /// 获取GPU顶点缓冲区数据（交错存储：位置+法线+纹理坐标）
        /// </summary>
        /// <returns>浮点数数组，按顶点交错存储</returns>
        public float[] GetGpuVertexBuffer()
        {
            var layout = GetGpuLayout();
            int stride = layout.Stride / sizeof(float); // stride 转换为 float 数量
            var vertexData = new float[Vertices.Count * stride];

            bool hasNormals = Normals.Count == Vertices.Count;
            bool hasTexCoords = TextureCoordinates.Count == Vertices.Count;

            for (int i = 0; i < Vertices.Count; i++)
            {
                int offset = i * stride;
                var v = Vertices[i];
                vertexData[offset + 0] = (float)v.X;
                vertexData[offset + 1] = (float)v.Y;
                vertexData[offset + 2] = (float)v.Z;

                if (hasNormals)
                {
                    var n = Normals[i];
                    vertexData[offset + 3] = (float)n.X;
                    vertexData[offset + 4] = (float)n.Y;
                    vertexData[offset + 5] = (float)n.Z;
                }

                if (hasTexCoords)
                {
                    int texOffset = hasNormals ? 6 : 3;
                    var tc = TextureCoordinates[i];
                    vertexData[offset + texOffset + 0] = (float)tc.X;
                    vertexData[offset + texOffset + 1] = (float)tc.Y;
                }
            }

            return vertexData;
        }

        /// <summary>
        /// 获取GPU索引缓冲区数据
        /// </summary>
        /// <returns>32位索引数组</returns>
        public int[] GetGpuIndexBuffer()
        {
            var indices = new int[_triFaces.Count * 3];
            for (int i = 0; i < _triFaces.Count; i++)
            {
                var face = _triFaces[i];
                indices[i * 3 + 0] = face.Indices.V0;
                indices[i * 3 + 1] = face.Indices.V1;
                indices[i * 3 + 2] = face.Indices.V2;
            }
            return indices;
        }

        /// <summary>
        /// 获取GPU线框边线索引缓冲区数据
        /// 如果有预先计算的WireframeEdgeIndices（保留原始四边面边），使用它；
        /// 否则从三角面提取唯一边作为回退
        /// </summary>
        /// <returns>32位边线索引数组（每2个索引构成一条线段），如果没有边线则返回null</returns>
        public int[]? GetGpuWireframeEdgeBuffer()
        {
            if (WireframeEdgeIndices != null && WireframeEdgeIndices.Count >= 2)
            {
                return WireframeEdgeIndices.ToArray();
            }

            var edgeSet = new HashSet<long>();
            var edges = new List<int>();
            for (int i = 0; i < _triFaces.Count; i++)
            {
                var face = _triFaces[i];
                int v0 = face.Indices.V0, v1 = face.Indices.V1, v2 = face.Indices.V2;
                TryAddEdge(edgeSet, edges, v0, v1);
                TryAddEdge(edgeSet, edges, v1, v2);
                TryAddEdge(edgeSet, edges, v2, v0);
            }
            return edges.Count >= 2 ? edges.ToArray() : null;
        }

        private static void TryAddEdge(HashSet<long> edgeSet, List<int> edges, int a, int b)
        {
            int lo = Math.Min(a, b), hi = Math.Max(a, b);
            long key = ((long)lo << 32) | (uint)hi;
            if (edgeSet.Add(key))
            {
                edges.Add(lo);
                edges.Add(hi);
            }
        }
    }
}
