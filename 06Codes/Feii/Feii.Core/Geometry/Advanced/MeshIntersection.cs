using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Spatial;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格相交检测结果
    /// 包含两个网格之间所有三角形对的相交线段
    /// </summary>
    public class MeshIntersectionResult
    {
        /// <summary>相交线段列表</summary>
        public List<IntersectionSegment> Segments { get; } = [];

        /// <summary>相交线段数量</summary>
        public int Count => Segments.Count;

        /// <summary>是否有相交</summary>
        public bool HasIntersections => Segments.Count > 0;
    }

    /// <summary>
    /// 相交线段
    /// 记录两个三角形相交产生的线段及关联的面索引
    /// </summary>
    public struct IntersectionSegment
    {
        /// <summary>交线端点1</summary>
        public Point3d Point0;

        /// <summary>交线端点2</summary>
        public Point3d Point1;

        /// <summary>网格A中相交的三角形面索引</summary>
        public int FaceIndexA;

        /// <summary>网格B中相交的三角形面索引</summary>
        public int FaceIndexB;

        /// <summary>相交类型</summary>
        public RobustPredicates.TriTriIntersectionType IntersectionType;

        public IntersectionSegment(Point3d p0, Point3d p1, int faceA, int faceB,
            RobustPredicates.TriTriIntersectionType type = RobustPredicates.TriTriIntersectionType.Segment)
        {
            Point0 = p0;
            Point1 = p1;
            FaceIndexA = faceA;
            FaceIndexB = faceB;
            IntersectionType = type;
        }
    }

    /// <summary>
    /// 网格相交检测
    /// 使用 AABBTree 加速的三角形对相交检测
    /// 参考 Blender DMeshAABBTree3.FindAllIntersections 和 geometry4Sharp MeshMeshCut
    /// </summary>
    public static class MeshIntersection
    {
        /// <summary>
        /// 查找两个网格之间所有三角形相交线段
        /// 使用 AABBTree 加速候选对筛选，然后精确计算交线
        /// </summary>
        /// <param name="meshA">网格A</param>
        /// <param name="meshB">网格B</param>
        /// <returns>相交检测结果</returns>
        public static MeshIntersectionResult FindAllIntersections(Mesh meshA, Mesh meshB)
        {
            ArgumentNullException.ThrowIfNull(meshA);
            ArgumentNullException.ThrowIfNull(meshB);

            var result = new MeshIntersectionResult();

            if (meshA.FaceCount == 0 || meshB.FaceCount == 0)
                return result;

            // 构建AABBTree加速结构
            var treeA = BuildTriangleAABBTree(meshA);
            var treeB = BuildTriangleAABBTree(meshB);

            // 使用AABBTree查找候选对
            var candidatePairs = FindCandidatePairs(meshA, treeA, meshB, treeB);

            // 精确计算相交
            foreach (var (fiA, fiB) in candidatePairs)
            {
                ComputeTriangleIntersection(meshA, fiA, meshB, fiB, result);
            }

            return result;
        }

        /// <summary>
        /// 为网格构建三角形级别的AABBTree
        /// </summary>
        private static AABBTree BuildTriangleAABBTree(Mesh mesh)
        {
            var tree = new AABBTree();

            for (int fi = 0; fi < mesh.FaceCount; fi++)
            {
                var face = mesh.Faces[fi];
                var indices = face.VertexIndices;

                if (indices.Count < 3) continue;

                // 将面三角化，每个三角形一个包围盒
                if (face.IsTriangle)
                {
                    var v0 = mesh.Vertices[indices[0]];
                    var v1 = mesh.Vertices[indices[1]];
                    var v2 = mesh.Vertices[indices[2]];
                    var bbox = new BoundingBox(new[] { v0, v1, v2 }.AsSpan());
                    tree.Insert(bbox, fi);
                }
                else if (face.IsQuad)
                {
                    var v0 = mesh.Vertices[indices[0]];
                    var v1 = mesh.Vertices[indices[1]];
                    var v2 = mesh.Vertices[indices[2]];
                    var v3 = mesh.Vertices[indices[3]];
                    var bbox = new BoundingBox(new[] { v0, v1, v2, v3 }.AsSpan());
                    tree.Insert(bbox, fi);
                }
                else
                {
                    var points = new List<Point3d>();
                    foreach (int vi in indices)
                        points.Add(mesh.Vertices[vi]);
                    var bbox = new BoundingBox(points.ToArray().AsSpan());
                    tree.Insert(bbox, fi);
                }
            }

            tree.Build();
            return tree;
        }

        /// <summary>
        /// 使用AABBTree查找可能相交的三角形对
        /// </summary>
        private static List<(int, int)> FindCandidatePairs(Mesh meshA, AABBTree treeA, Mesh meshB, AABBTree treeB)
        {
            var pairs = new List<(int, int)>();
            var tested = new HashSet<(int, int)>();

            // 对网格B的每个面，在A的AABBTree中搜索重叠
            for (int fiB = 0; fiB < meshB.FaceCount; fiB++)
            {
                var faceB = meshB.Faces[fiB];
                var indicesB = faceB.VertexIndices;
                if (indicesB.Count < 3) continue;

                var pointsB = new List<Point3d>();
                foreach (int vi in indicesB)
                    pointsB.Add(meshB.Vertices[vi]);
                var bboxB = new BoundingBox(pointsB.ToArray().AsSpan());

                var candidatesA = treeA.Search(bboxB);

                foreach (int fiA in candidatesA)
                {
                    if (tested.Add((fiA, fiB)))
                    {
                        pairs.Add((fiA, fiB));
                    }
                }
            }

            return pairs;
        }

        /// <summary>
        /// 精确计算两个面片的三角形相交
        /// </summary>
        private static void ComputeTriangleIntersection(
            Mesh meshA, int fiA, Mesh meshB, int fiB,
            MeshIntersectionResult result)
        {
            var faceA = meshA.Faces[fiA];
            var faceB = meshB.Faces[fiB];

            // 将面三角化并逐对检测
            var trisA = TriangulateFace(meshA, faceA);
            var trisB = TriangulateFace(meshB, faceB);

            foreach (var (a0, a1, a2) in trisA)
            {
                foreach (var (b0, b1, b2) in trisB)
                {
                    var intersection = RobustPredicates.TriangleTriangleIntersection3DEx(a0, a1, a2, b0, b1, b2);

                    if (intersection.Type == RobustPredicates.TriTriIntersectionType.Segment)
                    {
                        result.Segments.Add(new IntersectionSegment(
                            intersection.Point0, intersection.Point1, fiA, fiB));
                    }
                    else if (intersection.Type == RobustPredicates.TriTriIntersectionType.Point)
                    {
                        // 点相交退化为零长度线段
                        result.Segments.Add(new IntersectionSegment(
                            intersection.Point0, intersection.Point0, fiA, fiB,
                            RobustPredicates.TriTriIntersectionType.Point));
                    }
                    // 共面情况暂不处理（需要更复杂的2D相交算法）
                }
            }
        }

        /// <summary>
        /// 将面三角化
        /// </summary>
        private static List<(Point3d A, Point3d B, Point3d C)> TriangulateFace(Mesh mesh, MeshFace face)
        {
            var result = new List<(Point3d, Point3d, Point3d)>();
            var indices = face.VertexIndices;

            if (indices.Count < 3) return result;

            if (indices.Count == 3)
            {
                result.Add((mesh.Vertices[indices[0]], mesh.Vertices[indices[1]], mesh.Vertices[indices[2]]));
            }
            else if (indices.Count == 4)
            {
                result.Add((mesh.Vertices[indices[0]], mesh.Vertices[indices[1]], mesh.Vertices[indices[2]]));
                result.Add((mesh.Vertices[indices[0]], mesh.Vertices[indices[2]], mesh.Vertices[indices[3]]));
            }
            else
            {
                for (int i = 1; i < indices.Count - 1; i++)
                    result.Add((mesh.Vertices[indices[0]], mesh.Vertices[indices[i]], mesh.Vertices[indices[i + 1]]));
            }

            return result;
        }
    }
}
