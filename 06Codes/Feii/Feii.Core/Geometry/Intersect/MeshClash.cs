using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 网格碰撞检测
    /// 对标 Rhino.Geometry.Intersect.MeshClash
    /// 检测两个网格之间距离小于指定阈值的顶点对
    /// </summary>
    public class MeshClash
    {
        private readonly Mesh _meshA;
        private readonly Mesh _meshB;
        private readonly Point3d _clashPoint;
        private readonly double _clashDistance;

        /// <summary>第一个网格</summary>
        public Mesh MeshA => _meshA;

        /// <summary>第二个网格</summary>
        public Mesh MeshB => _meshB;

        /// <summary>碰撞点</summary>
        public Point3d ClashPoint => _clashPoint;

        /// <summary>碰撞距离</summary>
        public double ClashDistance => _clashDistance;

        private MeshClash(Mesh meshA, Mesh meshB, Point3d clashPoint, double clashDistance)
        {
            _meshA = meshA;
            _meshB = meshB;
            _clashPoint = clashPoint;
            _clashDistance = clashDistance;
        }

        /// <summary>
        /// 检测两个网格之间的碰撞
        /// </summary>
        /// <param name="meshA">第一个网格</param>
        /// <param name="meshB">第二个网格</param>
        /// <param name="distance">碰撞距离阈值</param>
        /// <returns>碰撞事件数组</returns>
        public static MeshClash[] Check(Mesh meshA, Mesh meshB, double distance)
        {
            if (meshA == null || meshB == null || distance < 0)
                return [];

            var result = new List<MeshClash>();
            double distSq = distance * distance;

            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);
            BoundingBox inflated = new(
                new Point3d(bboxB.Min.X - distance, bboxB.Min.Y - distance, bboxB.Min.Z - distance),
                new Point3d(bboxB.Max.X + distance, bboxB.Max.Y + distance, bboxB.Max.Z + distance));

            if (!bboxA.Intersects(inflated))
                return [];

            for (int i = 0; i < meshA.VertexCount; i++)
            {
                var pA = meshA.Vertices[i];
                for (int j = 0; j < meshB.VertexCount; j++)
                {
                    var pB = meshB.Vertices[j];
                    double dSq = (pA - pB).SquareLength;
                    if (dSq <= distSq)
                    {
                        var mid = new Point3d((pA.X + pB.X) / 2, (pA.Y + pB.Y) / 2, (pA.Z + pB.Z) / 2);
                        result.Add(new MeshClash(meshA, meshB, mid, Math.Sqrt(dSq)));
                    }
                }
            }

            return [.. result];
        }
    }
}
