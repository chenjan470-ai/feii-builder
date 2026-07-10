using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.MeshRefinements
{
    /// <summary>
    /// Loop细分公式
    /// 对标 Rhino.Geometry.SubD细分算法和OpenSubdiv的Loop方案
    /// 实现Charles Loop的三角形网格细分算法
    /// 
    /// 算法核心：
    /// - 边点计算：EdgeVertexWeight — 相邻两顶点权重3/8，对角顶点权重1/8
    /// - 顶点点计算：VertexVertexWeight — 根据价(valence)计算权重
    /// - Beta因子：β(n) = (5/4 - cos(2π/n)²)/n — 正则顶点的平滑因子
    /// 
    /// 参考：
    /// - Loop, C.T. "Smooth Subdivision Surfaces Based on Triangles" (1987)
    /// - Warren, J. & Weimer, H. "Subdivision Methods for Geometric Design" (2002)
    /// </summary>
    public static class LoopFormula
    {
        /// <summary>
        /// 计算边点权重
        /// Loop细分中，新边点由边的两个端点和对角顶点加权计算：
        /// EP = (3/8) * (V0 + V1) + (1/8) * (V2 + V3)
        /// 其中V0、V1是边端点，V2、V3是对角顶点
        /// </summary>
        /// <param name="vertexCount">边相邻的顶点数（2=端点，4=含对角点）</param>
        /// <returns>边点权重数组</returns>
        public static double[] EdgeVertexWeight(int vertexCount)
        {
            if (vertexCount == 2)
                return [3.0 / 8.0, 3.0 / 8.0];

            if (vertexCount == 4)
                return [3.0 / 8.0, 3.0 / 8.0, 1.0 / 8.0, 1.0 / 8.0];

            var weights = new double[vertexCount];
            double edgeWeight = 3.0 / 8.0;
            double diagWeight = vertexCount > 2 ? 1.0 / (vertexCount - 2) * (1.0 - 2.0 * edgeWeight) : 0;

            weights[0] = edgeWeight;
            weights[1] = edgeWeight;
            for (int i = 2; i < vertexCount; i++)
                weights[i] = diagWeight;

            return weights;
        }

        /// <summary>
        /// 计算顶点点权重
        /// Loop细分中，新顶点点由原顶点和其邻域顶点加权计算：
        /// VP = (1 - n*β(n)) * V + β(n) * ΣVi
        /// 其中n是价(valence)，β(n)是平滑因子，Vi是邻域顶点
        /// </summary>
        /// <param name="valence">顶点价（邻域顶点数）</param>
        /// <returns>权重元组（中心顶点权重，邻域顶点权重）</returns>
        public static (double centerWeight, double neighborWeight) VertexVertexWeight(int valence)
        {
            if (valence < 1)
                return (1.0, 0.0);

            double beta = Beta(valence);
            double centerWeight = 1.0 - valence * beta;
            double neighborWeight = beta;

            return (centerWeight, neighborWeight);
        }

        /// <summary>
        /// 计算Loop细分的Beta因子
        /// 正则顶点（价=6）：β = (5/4 - cos(2π/n)²)/n
        /// 边界顶点（价=2）：β = 1/8
        /// 奇异顶点（价≠6）：使用修正公式
        /// </summary>
        /// <param name="valence">顶点价</param>
        /// <returns>Beta因子</returns>
        public static double Beta(int valence)
        {
            if (valence < 1) return 0;
            if (valence == 2) return 1.0 / 8.0;
            if (valence == 3) return 3.0 / 16.0;

            double cosTerm = Math.Cos(2.0 * Math.PI / valence);
            double beta = (5.0 / 4.0 - cosTerm * cosTerm) / valence;

            return beta;
        }

        /// <summary>
        /// 计算边上的新顶点（边点）
        /// Loop细分规则：EP = (3/8)*(V0+V1) + (1/8)*(V2+V3)
        /// V0、V1是边的两个端点，V2、V3是共享该边的两个三角形的对角顶点
        /// </summary>
        /// <param name="mesh">原始网格</param>
        /// <param name="edgeVertex0">边端点0索引</param>
        /// <param name="edgeVertex1">边端点1索引</param>
        /// <param name="creaseWeight">折痕权重（0=光滑，1=折痕）</param>
        /// <returns>新边点位置</returns>
        public static Point3d ComputeEdgePoint(Mesh mesh, int edgeVertex0, int edgeVertex1, double creaseWeight)
        {
            if (mesh == null || mesh.Vertices == null)
                return Point3d.Origin;

            if (edgeVertex0 < 0 || edgeVertex0 >= mesh.Vertices.Count ||
                edgeVertex1 < 0 || edgeVertex1 >= mesh.Vertices.Count)
                return Point3d.Origin;

            Point3d v0 = mesh.Vertices[edgeVertex0];
            Point3d v1 = mesh.Vertices[edgeVertex1];

            if (creaseWeight >= 1.0 - 1e-10)
            {
                return new Point3d(
                    (v0.X + v1.X) / 2.0,
                    (v0.Y + v1.Y) / 2.0,
                    (v0.Z + v1.Z) / 2.0);
            }

            var oppositeVertices = FindOppositeVertices(mesh, edgeVertex0, edgeVertex1);

            if (oppositeVertices.Count == 0)
            {
                return new Point3d(
                    (v0.X + v1.X) / 2.0,
                    (v0.Y + v1.Y) / 2.0,
                    (v0.Z + v1.Z) / 2.0);
            }

            double w0 = 3.0 / 8.0;
            double w1 = 3.0 / 8.0;
            double wOpp = (1.0 - w0 - w1) / oppositeVertices.Count;

            double x = w0 * v0.X + w1 * v1.X;
            double y = w0 * v0.Y + w1 * v1.Y;
            double z = w0 * v0.Z + w1 * v1.Z;

            foreach (int oppIdx in oppositeVertices)
            {
                if (oppIdx >= 0 && oppIdx < mesh.Vertices.Count)
                {
                    Point3d opp = mesh.Vertices[oppIdx];
                    x += wOpp * opp.X;
                    y += wOpp * opp.Y;
                    z += wOpp * opp.Z;
                }
            }

            if (creaseWeight > 1e-10)
            {
                double smoothX = x, smoothY = y, smoothZ = z;
                double sharpX = (v0.X + v1.X) / 2.0;
                double sharpY = (v0.Y + v1.Y) / 2.0;
                double sharpZ = (v0.Z + v1.Z) / 2.0;

                x = (1.0 - creaseWeight) * smoothX + creaseWeight * sharpX;
                y = (1.0 - creaseWeight) * smoothY + creaseWeight * sharpY;
                z = (1.0 - creaseWeight) * smoothZ + creaseWeight * sharpZ;
            }

            return new Point3d(x, y, z);
        }

        /// <summary>
        /// 计算顶点处的新顶点（顶点点）
        /// Loop细分规则：VP = (1-n*β)*V + β*ΣVi
        /// V是原顶点，Vi是邻域顶点，β是Loop因子
        /// </summary>
        /// <param name="mesh">原始网格</param>
        /// <param name="vertexIndex">顶点索引</param>
        /// <param name="creaseWeight">折痕权重（0=光滑，1=折痕）</param>
        /// <returns>新顶点位置</returns>
        public static Point3d ComputeVertexPoint(Mesh mesh, int vertexIndex, double creaseWeight)
        {
            if (mesh == null || mesh.Vertices == null)
                return Point3d.Origin;

            if (vertexIndex < 0 || vertexIndex >= mesh.Vertices.Count)
                return Point3d.Origin;

            Point3d vertex = mesh.Vertices[vertexIndex];

            var neighbors = FindVertexNeighbors(mesh, vertexIndex);
            int valence = neighbors.Count;

            if (valence == 0)
                return vertex;

            double beta = Beta(valence);
            double centerWeight = 1.0 - valence * beta;
            double neighborWeight = beta;

            double x = centerWeight * vertex.X;
            double y = centerWeight * vertex.Y;
            double z = centerWeight * vertex.Z;

            foreach (int neighborIdx in neighbors)
            {
                if (neighborIdx >= 0 && neighborIdx < mesh.Vertices.Count)
                {
                    Point3d neighbor = mesh.Vertices[neighborIdx];
                    x += neighborWeight * neighbor.X;
                    y += neighborWeight * neighbor.Y;
                    z += neighborWeight * neighbor.Z;
                }
            }

            if (creaseWeight > 1e-10 && valence >= 2)
            {
                double smoothX = x, smoothY = y, smoothZ = z;

                double boundaryBeta = 1.0 / 8.0;
                double boundaryCenter = 1.0 - 2.0 * boundaryBeta;

                double bx = boundaryCenter * vertex.X;
                double by = boundaryCenter * vertex.Y;
                double bz = boundaryCenter * vertex.Z;

                if (neighbors.Count >= 2)
                {
                    Point3d n0 = mesh.Vertices[neighbors[0]];
                    Point3d n1 = mesh.Vertices[neighbors[neighbors.Count - 1]];
                    bx += boundaryBeta * (n0.X + n1.X);
                    by += boundaryBeta * (n0.Y + n1.Y);
                    bz += boundaryBeta * (n0.Z + n1.Z);
                }

                x = (1.0 - creaseWeight) * smoothX + creaseWeight * bx;
                y = (1.0 - creaseWeight) * smoothY + creaseWeight * by;
                z = (1.0 - creaseWeight) * smoothZ + creaseWeight * bz;
            }

            return new Point3d(x, y, z);
        }

        /// <summary>
        /// 查找共享指定边的两个三角形的对角顶点
        /// </summary>
        private static List<int> FindOppositeVertices(Mesh mesh, int v0, int v1)
        {
            var result = new List<int>();

            if (mesh.Faces == null)
                return result;

            foreach (var face in mesh.Faces)
            {
                int vertCount = face.IsTriangle ? 3 : 4;
                for (int i = 0; i < vertCount; i++)
                {
                    int a = face[i];
                    int b = face[(i + 1) % vertCount];
                    if ((a == v0 && b == v1) || (a == v1 && b == v0))
                    {
                        int opp = face[(i + 2) % vertCount];
                        if (opp != v0 && opp != v1)
                            result.Add(opp);
                        break;
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 查找顶点的邻域顶点（1-ring邻域）
        /// 通过遍历所有面，找到与指定顶点共享边的顶点
        /// </summary>
        private static List<int> FindVertexNeighbors(Mesh mesh, int vertexIndex)
        {
            var neighbors = new List<int>();
            var neighborSet = new HashSet<int>();

            if (mesh.Faces == null)
                return neighbors;

            foreach (var face in mesh.Faces)
            {
                int vertCount = face.IsTriangle ? 3 : 4;
                for (int i = 0; i < vertCount; i++)
                {
                    if (face[i] == vertexIndex)
                    {
                        int prev = face[(i + vertCount - 1) % vertCount];
                        int next = face[(i + 1) % vertCount];
                        if (neighborSet.Add(prev))
                            neighbors.Add(prev);
                        if (neighborSet.Add(next))
                            neighbors.Add(next);
                    }
                }
            }

            return neighbors;
        }
    }
}
