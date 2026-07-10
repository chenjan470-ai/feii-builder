using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep封盖操作
    /// 对标 Rhino Cap 命令和 FreeCAD RefineShape Feature
    /// 填充Brep中的平面孔洞，将开放曲面转换为实体
    /// 算法：检测开放边界→判断是否平面→创建平面封盖面→缝合到Brep拓扑
    /// </summary>
    public class BrepCap
    {
        private double _tolerance = 0.001;

        /// <summary>
        /// 容差
        /// </summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(1e-10, value); }

        /// <summary>
        /// 构造Brep封盖操作
        /// </summary>
        public BrepCap() { }

        /// <summary>
        /// 构造Brep封盖操作
        /// </summary>
        /// <param name="tolerance">容差</param>
        public BrepCap(double tolerance)
        {
            Tolerance = tolerance;
        }

        /// <summary>
        /// 封盖Brep中的所有平面孔洞
        /// 算法步骤：
        /// 1. 检测所有开放边界（裸露边）
        /// 2. 将开放边界分组为边界环
        /// 3. 判断每个边界环是否为平面
        /// 4. 为平面边界环创建平面封盖面
        /// 5. 将封盖面缝合到Brep拓扑
        /// 参考Rhino Cap命令算法
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="tolerance">容差</param>
        /// <returns>封盖后的Brep</returns>
        public Result<Brep> CapPlanarHoles(Brep brep, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            var result = (Brep)brep.Duplicate();

            // Step 1: 检测所有开放边界（裸露边）
            var nakedEdges = FindNakedEdges(result);

            if (nakedEdges.Count == 0)
                return Result<Brep>.Success(result); // 无开放边界，无需封盖

            // Step 2: 将开放边界分组为边界环
            var boundaryLoops = GroupEdgesIntoLoops(nakedEdges, tolerance);

            if (boundaryLoops.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.CapFailed, "无法将开放边界分组为环");

            // Step 3: 为每个边界环创建平面封盖面
            int cappedCount = 0;
            foreach (var loopEdges in boundaryLoops)
            {
                // 判断边界环是否为平面
                if (!IsPlanarLoop(loopEdges, tolerance))
                    continue; // 非平面边界，跳过

                // 创建平面封盖面
                var capFace = CreatePlanarCapFace(result, loopEdges, tolerance);

                if (capFace is null)
                    continue; // 创建失败，跳过

                cappedCount++;
            }

            if (cappedCount == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.CapFailed, "未找到可封盖的平面边界");

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 查找Brep中的所有裸露边（开放边界）
        /// 裸露边：仅被一个面使用的边
        /// </summary>
        private static List<BrepEdge> FindNakedEdges(Brep brep)
        {
            var nakedEdges = new List<BrepEdge>();

            foreach (var edge in brep.Edges)
            {
                // 检查边是否仅被一个面使用（裸露边）
                var adjacentFaces = GetEdgeAdjacentFaces(brep, edge.EdgeIndex);

                if (adjacentFaces.Count == 1)
                {
                    nakedEdges.Add(edge);
                }
            }

            return nakedEdges;
        }

        /// <summary>
        /// 获取边两侧相邻面的索引列表
        /// </summary>
        private static List<int> GetEdgeAdjacentFaces(Brep brep, int edgeIndex)
        {
            var faceIndices = new List<int>();
            var edge = brep.Edges[edgeIndex];

            // 通过边的FaceIndices获取相邻面
            foreach (int fi in edge.FaceIndices)
            {
                if (fi >= 0 && fi < brep.Faces.Count && !faceIndices.Contains(fi))
                    faceIndices.Add(fi);
            }

            // 如果FaceIndices为空，通过修剪曲线反向查找
            if (faceIndices.Count == 0)
            {
                foreach (int trimIdx in edge.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                    var trim = brep.Trims[trimIdx];
                    int fi = trim.FaceIndex;
                    if (fi >= 0 && fi < brep.Faces.Count && !faceIndices.Contains(fi))
                        faceIndices.Add(fi);
                }
            }

            return faceIndices;
        }

        /// <summary>
        /// 将裸露边分组为边界环
        /// 通过边的端点连接关系构建环
        /// </summary>
        private static List<List<BrepEdge>> GroupEdgesIntoLoops(List<BrepEdge> nakedEdges, double tolerance)
        {
            var loops = new List<List<BrepEdge>>();
            var remainingEdges = new HashSet<BrepEdge>(nakedEdges);

            while (remainingEdges.Count > 0)
            {
                var loop = new List<BrepEdge>();
                var startEdge = remainingEdges.First();
                loop.Add(startEdge);
                remainingEdges.Remove(startEdge);

                // 从起始边的终点开始，寻找连接的边
                int startVertexIndex = startEdge.StartVertex;
                int currentVertexIndex = startEdge.EndVertex;

                // 构建环：从当前顶点寻找连接的边
                while (currentVertexIndex != startVertexIndex && remainingEdges.Count > 0)
                {
                    // 查找从当前顶点出发的边
                    var nextEdge = FindEdgeFromVertex(remainingEdges, currentVertexIndex, tolerance);

                    if (nextEdge is null)
                        break; // 无法找到连接边，环不闭合

                    loop.Add(nextEdge);
                    remainingEdges.Remove(nextEdge);

                    // 更新当前顶点
                    if (nextEdge.StartVertex == currentVertexIndex)
                        currentVertexIndex = nextEdge.EndVertex;
                    else
                        currentVertexIndex = nextEdge.StartVertex;
                }

                // 检查环是否闭合
                if (currentVertexIndex == startVertexIndex && loop.Count >= 3)
                {
                    loops.Add(loop);
                }
            }

            return loops;
        }

        /// <summary>
        /// 从剩余边中查找从指定顶点出发的边
        /// </summary>
        private static BrepEdge? FindEdgeFromVertex(HashSet<BrepEdge> edges, int vertexIndex, double tolerance)
        {
            foreach (var edge in edges)
            {
                if (edge.StartVertex == vertexIndex || edge.EndVertex == vertexIndex)
                {
                    return edge;
                }
            }
            return null;
        }

        /// <summary>
        /// 判断边界环是否为平面
        /// 通过检查所有边界点是否在同一平面上
        /// </summary>
        private static bool IsPlanarLoop(List<BrepEdge> loopEdges, double tolerance)
        {
            if (loopEdges.Count < 3)
                return false;

            // 收集边界环上的所有点
            var points = new List<Point3d>();
            foreach (var edge in loopEdges)
            {
                if (edge.Curve is null)
                    continue;

                // 在边上采样点
                int samples = 5;
                for (int i = 0; i <= samples; i++)
                {
                    double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * i / samples;
                    points.Add(edge.Curve.PointAt(t));
                }
            }

            if (points.Count < 3)
                return false;

            // 使用最小二乘法拟合平面
            var plane = FitPlaneToPoints(points, tolerance);

            if (plane is null)
                return false;

            // 检查所有点到拟合平面的距离
            foreach (var pt in points)
            {
                double distance = plane.Value.DistanceTo(pt);
                if (distance > tolerance)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 使用最小二乘法拟合平面
        /// 参考InteractivePlanarSrfCommand的平面拟合算法
        /// </summary>
        private static Plane? FitPlaneToPoints(List<Point3d> points, double tolerance)
        {
            if (points.Count < 3)
                return null;

            // 计算点集的中心点
            Point3d centroid = new Point3d(
                points.Average(p => p.X),
                points.Average(p => p.Y),
                points.Average(p => p.Z));

            // 构建协方差矩阵
            double xx = 0, xy = 0, xz = 0, yy = 0, yz = 0, zz = 0;
            foreach (var pt in points)
            {
                Vector3d diff = pt - centroid;
                xx += diff.X * diff.X;
                xy += diff.X * diff.Y;
                xz += diff.X * diff.Z;
                yy += diff.Y * diff.Y;
                yz += diff.Y * diff.Z;
                zz += diff.Z * diff.Z;
            }

            // 计算最小特征值对应的特征向量（平面法线）
            // 使用简化的方法：直接计算协方差矩阵的特征向量
            Vector3d normal = ComputeSmallestEigenVector(xx, xy, xz, yy, yz, zz, tolerance);

            if (normal.Length < tolerance)
                return null;

            normal = normal.Normalized;

            // 创建平面
            return new Plane(centroid, normal);
        }

        /// <summary>
        /// 计算协方差矩阵的最小特征向量
        /// 使用简化的方法：Jacobi迭代法
        /// </summary>
        private static Vector3d ComputeSmallestEigenVector(double xx, double xy, double xz, double yy, double yz, double zz, double tolerance)
        {
            // 简化实现：使用启发式方法
            // 对于平面拟合，最小特征向量对应平面法线

            // 计算三个候选向量
            Vector3d v1 = new Vector3d(yy - zz, -xy, -xz);
            Vector3d v2 = new Vector3d(-xy, xx - zz, -yz);
            Vector3d v3 = new Vector3d(-xz, -yz, xx - yy);

            // 选择长度最小的向量作为法线
            Vector3d normal = v1;
            if (v2.Length < normal.Length) normal = v2;
            if (v3.Length < normal.Length) normal = v3;

            return normal;
        }

        /// <summary>
        /// 为平面边界环创建平面封盖面
        /// </summary>
        private static BrepFace? CreatePlanarCapFace(Brep brep, List<BrepEdge> loopEdges, double tolerance)
        {
            // 收集边界环上的所有点
            var boundaryPoints = new List<Point3d>();
            foreach (var edge in loopEdges)
            {
                if (edge.Curve is null)
                    continue;

                // 使用边的端点作为边界点
                boundaryPoints.Add(edge.Curve.PointAt(edge.Domain.T0));
                boundaryPoints.Add(edge.Curve.PointAt(edge.Domain.T1));
            }

            if (boundaryPoints.Count < 3)
                return null;

            // 拟合平面
            var plane = FitPlaneToPoints(boundaryPoints, tolerance);

            if (plane is null)
                return null;

            // 创建平面曲面
            // 计算平面参数域范围
            double uMin = 0, uMax = 100, vMin = 0, vMax = 100;

            // 使用边界点计算参数域范围
            foreach (var pt in boundaryPoints)
            {
                // 计算点在平面上的参数(u,v)
                Vector3d v = pt - plane.Value.Origin;
                double u = Vector3d.DotProduct(v, plane.Value.XAxis);
                double vParam = Vector3d.DotProduct(v, plane.Value.YAxis);
                uMin = Math.Min(uMin, u);
                uMax = Math.Max(uMax, u);
                vMin = Math.Min(vMin, vParam);
                vMax = Math.Max(vMax, vParam);
            }

            // 扩展参数域范围，确保边界点在内部
            double expand = 10.0;
            uMin -= expand;
            uMax += expand;
            vMin -= expand;
            vMax += expand;

            // 创建平面曲面
            var planeSurface = new PlaneSurface(plane.Value, new Interval(uMin, uMax), new Interval(vMin, vMax));

            // 将平面曲面添加到Brep
            var capFace = brep.AddFace(planeSurface);

            // 创建环和修剪
            var capLoop = brep.AddLoop(capFace.FaceIndex);

            // 为边界边创建修剪
            foreach (var edge in loopEdges)
            {
                brep.AddTrim(edge.EdgeIndex, capLoop.LoopIndex, null, false);
            }

            return capFace;
        }
    }
}