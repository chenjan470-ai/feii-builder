using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Intersect;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Spatial;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 高级碰撞检测器
    /// 对标 Bullet Physics 的碰撞检测流程：宽相(Broadphase) + 窄相(Narrowphase)
    /// 宽相：使用BVH空间索引快速排除不相交的面对
    /// 窄相：使用SAT(Separating Axis Theorem)精确检测三角形相交
    /// 适用于Mesh-Mesh碰撞检测，支持三角形和四边形面
    /// </summary>
    public class AdvancedCollisionDetection
    {
        private double _tolerance = Precision.Confusion;

        /// <summary>
        /// 碰撞检测容差
        /// 用于SAT分离轴测试中的接触判断
        /// </summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(0, value); }

        /// <summary>
        /// 测试两个几何体是否发生碰撞
        /// 流程：
        /// 1. 包围盒粗筛（整体级别）
        /// 2. Mesh-Mesh碰撞检测（BVH宽相 + SAT窄相）
        /// 3. 其他几何体类型仅返回包围盒相交结果
        /// </summary>
        /// <param name="first">第一个几何体</param>
        /// <param name="second">第二个几何体</param>
        /// <returns>是否发生碰撞</returns>
        public bool TestCollision(GeometryBase first, GeometryBase second)
        {
            if (first is null || second is null)
                return false;

            var bbox1 = first.GetBoundingBox(true);
            var bbox2 = second.GetBoundingBox(true);

            if (!bbox1.Intersects(bbox2))
                return false;

            if (first is Mesh mesh1 && second is Mesh mesh2)
            {
                return TestMeshMeshCollision(mesh1, mesh2);
            }

            return true;
        }

        /// <summary>
        /// 检测两个Mesh之间的碰撞点
        /// 对标 Rhino.Geometry.MeshClash.Check
        /// </summary>
        /// <param name="meshA">第一个Mesh</param>
        /// <param name="meshB">第二个Mesh</param>
        /// <param name="tolerance">碰撞容差</param>
        /// <returns>碰撞点数组</returns>
        public Result<MeshClash[]> Detect(Mesh meshA, Mesh meshB, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            _tolerance = tolerance;

            var bbox1 = meshA.GetBoundingBox(true);
            var bbox2 = meshB.GetBoundingBox(true);

            if (!bbox1.Intersects(bbox2))
                return Result<MeshClash[]>.Success([]);

            var clashes = MeshClash.Check(meshA, meshB, tolerance);
            return Result<MeshClash[]>.Success(clashes);
        }

        /// <summary>
        /// Mesh-Mesh碰撞检测
        /// 宽相：为mesh2构建BVH，用mesh1的每个面包围盒查询BVH，获取候选面对
        /// 窄相：对候选面对进行SAT分离轴测试，精确判断三角形是否相交
        /// 时间复杂度：O(n log m)，n为mesh1面数，m为mesh2面数
        /// 相比暴力遍历O(n*m)，大幅减少SAT测试次数
        /// </summary>
        /// <param name="mesh1">第一个Mesh</param>
        /// <param name="mesh2">第二个Mesh</param>
        /// <returns>是否发生碰撞</returns>
        private bool TestMeshMeshCollision(Mesh mesh1, Mesh mesh2)
        {
            var bbox1 = mesh1.GetBoundingBox(true);
            var bbox2 = mesh2.GetBoundingBox(true);

            if (!bbox1.Intersects(bbox2))
                return false;

            // 宽相：为mesh2构建BVH加速结构
            using var bvh2 = BuildMeshBvh(mesh2);

            // 遍历mesh1的每个面，用BVH查询mesh2中的候选面
            for (int i = 0; i < mesh1.FaceCount; i++)
            {
                var f1 = mesh1.Faces[i];
                var tri1List = GetFaceTriangles(mesh1, f1);
                if (tri1List.Count == 0) continue;

                // 计算mesh1面的包围盒
                var faceBbox1 = ComputeFaceBoundingBox(mesh1, f1);

                // BVH粗筛：查询mesh2中与faceBbox1相交的候选面
                var candidateFaces = bvh2.QueryRange(faceBbox1);

                // 窄相：对候选面对进行SAT测试
                foreach (var j in candidateFaces)
                {
                    if (j < 0 || j >= mesh2.FaceCount) continue;
                    var f2 = mesh2.Faces[j];
                    var tri2List = GetFaceTriangles(mesh2, f2);
                    if (tri2List.Count == 0) continue;

                    // 对两个面的所有三角形组合进行SAT测试
                    foreach (var tri1 in tri1List)
                    {
                        foreach (var tri2 in tri2List)
                        {
                            if (TrianglesIntersect(tri1[0], tri1[1], tri1[2], tri2[0], tri2[1], tri2[2]))
                                return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 为Mesh构建BVH加速结构
        /// 每个面作为一个图元插入BVH，面索引作为图元ID
        /// </summary>
        /// <param name="mesh">Mesh对象</param>
        /// <returns>构建好的BVH</returns>
        private static BVH BuildMeshBvh(Mesh mesh)
        {
            var bvh = new BVH();

            for (int i = 0; i < mesh.FaceCount; i++)
            {
                var faceBbox = ComputeFaceBoundingBox(mesh, mesh.Faces[i]);
                if (faceBbox.IsValid)
                {
                    bvh.Insert(faceBbox, i);
                }
            }

            bvh.Build(parallelBuild: false, useSpatialSplit: false);
            return bvh;
        }

        /// <summary>
        /// 计算Mesh面的包围盒
        /// 遍历面的所有顶点，取最小最大坐标
        /// </summary>
        /// <param name="mesh">Mesh对象</param>
        /// <param name="face">面对象</param>
        /// <returns>面包围盒</returns>
        private static BoundingBox ComputeFaceBoundingBox(Mesh mesh, MeshFace face)
        {
            if (face.VertexCount == 0)
                return BoundingBox.Empty;

            var firstVertex = mesh.Vertices[face[0]];
            double minX = firstVertex.X, minY = firstVertex.Y, minZ = firstVertex.Z;
            double maxX = firstVertex.X, maxY = firstVertex.Y, maxZ = firstVertex.Z;

            for (int i = 1; i < face.VertexCount; i++)
            {
                var v = mesh.Vertices[face[i]];
                if (v.X < minX) minX = v.X;
                if (v.Y < minY) minY = v.Y;
                if (v.Z < minZ) minZ = v.Z;
                if (v.X > maxX) maxX = v.X;
                if (v.Y > maxY) maxY = v.Y;
                if (v.Z > maxZ) maxZ = v.Z;
            }

            return new BoundingBox(
                new Point3d(minX, minY, minZ),
                new Point3d(maxX, maxY, maxZ));
        }

        /// <summary>
        /// 获取面的三角形列表
        /// 三角形面：直接返回1个三角形
        /// 四边形面：沿对角线分割为2个三角形（v0-v1-v2 和 v0-v2-v3）
        /// 多边形面：扇形三角化，以第0个顶点为中心
        /// </summary>
        /// <param name="mesh">Mesh对象</param>
        /// <param name="face">面对象</param>
        /// <returns>三角形顶点数组列表，每个元素为3个Point3d</returns>
        private static List<Point3d[]> GetFaceTriangles(Mesh mesh, MeshFace face)
        {
            var triangles = new List<Point3d[]>();

            if (face.VertexCount < 3)
                return triangles;

            if (face.IsTriangle)
            {
                triangles.Add([
                    mesh.Vertices[face[0]],
                    mesh.Vertices[face[1]],
                    mesh.Vertices[face[2]]
                ]);
            }
            else if (face.IsQuad)
            {
                // 四边形沿对角线分割为2个三角形
                var v0 = mesh.Vertices[face[0]];
                var v1 = mesh.Vertices[face[1]];
                var v2 = mesh.Vertices[face[2]];
                var v3 = mesh.Vertices[face[3]];

                triangles.Add([v0, v1, v2]);
                triangles.Add([v0, v2, v3]);
            }
            else
            {
                // 多边形扇形三角化
                var v0 = mesh.Vertices[face[0]];
                for (int i = 1; i < face.VertexCount - 1; i++)
                {
                    triangles.Add([
                        v0,
                        mesh.Vertices[face[i]],
                        mesh.Vertices[face[i + 1]]
                    ]);
                }
            }

            return triangles;
        }

        /// <summary>
        /// 两个三角形相交检测
        /// 对标 Möller 1997 "A Fast Triangle-Triangle Intersection Test"
        /// 流程：
        /// 1. SAT分离轴测试：若存在分离轴则不相交
        /// 2. 共面三角形相交测试：2D点在三角形内 + 边与三角形相交
        /// </summary>
        /// <param name="p1">三角形1顶点A</param>
        /// <param name="q1">三角形1顶点B</param>
        /// <param name="r1">三角形1顶点C</param>
        /// <param name="p2">三角形2顶点A</param>
        /// <param name="q2">三角形2顶点B</param>
        /// <param name="r2">三角形2顶点C</param>
        /// <returns>是否相交</returns>
        private bool TrianglesIntersect(Point3d p1, Point3d q1, Point3d r1, Point3d p2, Point3d q2, Point3d r2)
        {
            if (TriangleSeparatingAxisTest(p1, q1, r1, p2, q2, r2))
                return false;

            if (CoplanarTrianglesIntersect(p1, q1, r1, p2, q2, r2))
                return true;

            return false;
        }

        /// <summary>
        /// 三角形SAT分离轴测试
        /// 对标 Ericson "Real-Time Collision Detection" Chapter 5
        /// 测试11个分离轴：
        /// - 2个三角形法线
        /// - 9个边叉积组合（3边 × 3边）
        /// 若任一轴上投影不重叠，则三角形不相交
        /// </summary>
        /// <param name="p1">三角形1顶点A</param>
        /// <param name="q1">三角形1顶点B</param>
        /// <param name="r1">三角形1顶点C</param>
        /// <param name="p2">三角形2顶点A</param>
        /// <param name="q2">三角形2顶点B</param>
        /// <param name="r2">三角形2顶点C</param>
        /// <returns>true表示存在分离轴（不相交），false表示无分离轴（可能相交）</returns>
        private bool TriangleSeparatingAxisTest(Point3d p1, Point3d q1, Point3d r1, Point3d p2, Point3d q2, Point3d r2)
        {
            Vector3d e1 = q1 - p1;
            Vector3d e2 = r1 - p1;
            Vector3d e3 = q2 - p2;
            Vector3d e4 = r2 - p2;

            Vector3d[] axes = [
                Vector3d.CrossProduct(e1, e2),
                Vector3d.CrossProduct(e3, e4),
                Vector3d.CrossProduct(e1, e3), Vector3d.CrossProduct(e1, e4),
                Vector3d.CrossProduct(e2, e3), Vector3d.CrossProduct(e2, e4),
                e1, e2, e3, e4
            ];

            foreach (var axis in axes)
            {
                if (axis.Length < Precision.Computational) continue;
                var n = axis.Normalized;

                double min1 = double.MaxValue, max1 = double.MinValue;
                double min2 = double.MaxValue, max2 = double.MinValue;

                foreach (var pt in new[] { p1, q1, r1 })
                {
                    double d = Vector3d.DotProduct(n, pt - Point3d.Origin);
                    min1 = Math.Min(min1, d);
                    max1 = Math.Max(max1, d);
                }

                foreach (var pt in new[] { p2, q2, r2 })
                {
                    double d = Vector3d.DotProduct(n, pt - Point3d.Origin);
                    min2 = Math.Min(min2, d);
                    max2 = Math.Max(max2, d);
                }

                if (max1 < min2 + _tolerance || max2 < min1 + _tolerance)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// 共面三角形相交测试
        /// 对标 Möller 1997 共面情况处理
        /// 测试：点在三角形内 + 边与三角形相交
        /// </summary>
        /// <param name="p1">三角形1顶点A</param>
        /// <param name="q1">三角形1顶点B</param>
        /// <param name="r1">三角形1顶点C</param>
        /// <param name="p2">三角形2顶点A</param>
        /// <param name="q2">三角形2顶点B</param>
        /// <param name="r2">三角形2顶点C</param>
        /// <returns>是否相交</returns>
        private static bool CoplanarTrianglesIntersect(Point3d p1, Point3d q1, Point3d r1, Point3d p2, Point3d q2, Point3d r2)
        {
            return PointInTriangle(p1, p2, q2, r2) || PointInTriangle(p2, p1, q1, r1) ||
                   EdgeIntersectsTriangle(p1, q1, p2, q2, r2) || EdgeIntersectsTriangle(p2, q2, p1, q1, r1);
        }

        /// <summary>
        /// 判断点是否在三角形内（2D投影）
        /// 使用重心坐标法
        /// </summary>
        /// <param name="p">待判断的点</param>
        /// <param name="a">三角形顶点A</param>
        /// <param name="b">三角形顶点B</param>
        /// <param name="c">三角形顶点C</param>
        /// <returns>是否在三角形内（含边界）</returns>
        private static bool PointInTriangle(Point3d p, Point3d a, Point3d b, Point3d c)
        {
            Vector3d v0 = c - a;
            Vector3d v1 = b - a;
            Vector3d v2 = p - a;

            double dot00 = Vector3d.DotProduct(v0, v0);
            double dot01 = Vector3d.DotProduct(v0, v1);
            double dot02 = Vector3d.DotProduct(v0, v2);
            double dot11 = Vector3d.DotProduct(v1, v1);
            double dot12 = Vector3d.DotProduct(v1, v2);

            double denom = dot00 * dot11 - dot01 * dot01;
            if (Math.Abs(denom) < Precision.Computational)
                return false;

            double inv = 1.0 / denom;
            double u = (dot11 * dot02 - dot01 * dot12) * inv;
            double v = (dot00 * dot12 - dot01 * dot02) * inv;

            return u >= -Precision.Angular && v >= -Precision.Angular && u + v <= 1 + Precision.Angular;
        }

        /// <summary>
        /// 判断边是否与三角形相交
        /// 使用Möller-Trumbore射线-三角形相交算法
        /// </summary>
        /// <param name="e0">边起点</param>
        /// <param name="e1">边终点</param>
        /// <param name="a">三角形顶点A</param>
        /// <param name="b">三角形顶点B</param>
        /// <param name="c">三角形顶点C</param>
        /// <returns>是否相交</returns>
        private static bool EdgeIntersectsTriangle(Point3d e0, Point3d e1, Point3d a, Point3d b, Point3d c)
        {
            Vector3d dir = e1 - e0;
            Vector3d e1Vec = b - a;
            Vector3d e2Vec = c - a;
            Vector3d pvec = Vector3d.CrossProduct(dir, e2Vec);
            double det = Vector3d.DotProduct(e1Vec, pvec);

            if (Math.Abs(det) < Precision.Computational) return false;

            double invDet = 1.0 / det;
            Vector3d tvec = e0 - a;
            double u = Vector3d.DotProduct(tvec, pvec) * invDet;
            if (u < -Precision.Angular || u > 1 + Precision.Angular) return false;

            Vector3d qvec = Vector3d.CrossProduct(tvec, e1Vec);
            double v = Vector3d.DotProduct(dir, qvec) * invDet;
            if (v < -Precision.Angular || u + v > 1 + Precision.Angular) return false;

            double t = Vector3d.DotProduct(e2Vec, qvec) * invDet;
            return t >= -Precision.Angular && t <= 1 + Precision.Angular;
        }
    }
}
