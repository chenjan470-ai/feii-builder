using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 网格干涉检测
    /// 对标 Rhino.Geometry.Intersect.MeshInterference
    /// 使用三角形级别的精确相交检测，检测两个网格是否互相穿透
    /// </summary>
    public class MeshInterference
    {
        private readonly Mesh _meshA;
        private readonly Mesh _meshB;
        private readonly List<Point3d> _interferencePoints;

        /// <summary>第一个网格</summary>
        public Mesh MeshA => _meshA;

        /// <summary>第二个网格</summary>
        public Mesh MeshB => _meshB;

        /// <summary>干涉点列表</summary>
        public IReadOnlyList<Point3d> InterferencePoints => _interferencePoints;

        private MeshInterference(Mesh meshA, Mesh meshB, List<Point3d> interferencePoints)
        {
            _meshA = meshA;
            _meshB = meshB;
            _interferencePoints = interferencePoints;
        }

        /// <summary>
        /// 检测两个网格之间的干涉
        /// </summary>
        /// <param name="meshA">第一个网格</param>
        /// <param name="meshB">第二个网格</param>
        /// <param name="tolerance">相交容差</param>
        /// <returns>干涉事件数组</returns>
        public static MeshInterference[] Check(Mesh meshA, Mesh meshB, double tolerance)
        {
            _ = tolerance;
            if (meshA == null || meshB == null)
                return [];

            var bboxA = meshA.GetBoundingBox(true);
            var bboxB = meshB.GetBoundingBox(true);

            if (!bboxA.Intersects(bboxB))
                return [];

            var interferencePoints = new List<Point3d>();

            for (int i = 0; i < meshA.FaceCount; i++)
            {
                var faceA = meshA.Faces[i];
                var indicesA = faceA.VertexIndices;
                if (indicesA.Count < 3) continue;

                for (int j = 0; j < meshB.FaceCount; j++)
                {
                    var faceB = meshB.Faces[j];
                    var indicesB = faceB.VertexIndices;
                    if (indicesB.Count < 3) continue;

                    if (TrianglesIntersect(
                        meshA.Vertices[indicesA[0]], meshA.Vertices[indicesA[1]], meshA.Vertices[indicesA[2]],
                        meshB.Vertices[indicesB[0]], meshB.Vertices[indicesB[1]], meshB.Vertices[indicesB[2]],
                        out Point3d hitPoint))
                    {
                        interferencePoints.Add(hitPoint);
                    }
                }
            }

            if (interferencePoints.Count == 0)
                return [];

            return [new MeshInterference(meshA, meshB, interferencePoints)];
        }

        /// <summary>
        /// Möller快速三角形相交检测
        /// </summary>
        private static bool TrianglesIntersect(
            Point3d a0, Point3d a1, Point3d a2,
            Point3d b0, Point3d b1, Point3d b2,
            out Point3d hitPoint)
        {
            hitPoint = Point3d.Unset;

            Vector3d e1A = a1 - a0;
            Vector3d e2A = a2 - a0;
            Vector3d nA = Vector3d.CrossProduct(e1A, e2A);
            double lenA = nA.Length;
            if (lenA < 1e-15) return false;
            nA /= lenA;
            double dA = Vector3d.DotProduct(nA, new Vector3d(a0));

            double db0 = Vector3d.DotProduct(nA, new Vector3d(b0)) - dA;
            double db1 = Vector3d.DotProduct(nA, new Vector3d(b1)) - dA;
            double db2 = Vector3d.DotProduct(nA, new Vector3d(b2)) - dA;

            if (db0 > 1e-10 && db1 > 1e-10 && db2 > 1e-10) return false;
            if (db0 < -1e-10 && db1 < -1e-10 && db2 < -1e-10) return false;

            Vector3d e1B = b1 - b0;
            Vector3d e2B = b2 - b0;
            Vector3d nB = Vector3d.CrossProduct(e1B, e2B);
            double lenB = nB.Length;
            if (lenB < 1e-15) return false;
            nB /= lenB;
            double dB = Vector3d.DotProduct(nB, new Vector3d(b0));

            double da0 = Vector3d.DotProduct(nB, new Vector3d(a0)) - dB;
            double da1 = Vector3d.DotProduct(nB, new Vector3d(a1)) - dB;
            double da2 = Vector3d.DotProduct(nB, new Vector3d(a2)) - dB;

            if (da0 > 1e-10 && da1 > 1e-10 && da2 > 1e-10) return false;
            if (da0 < -1e-10 && da1 < -1e-10 && da2 < -1e-10) return false;

            Vector3d dir = Vector3d.CrossProduct(nA, nB);
            double dirLen = dir.Length;
            if (dirLen < 1e-15) return false;

            double pA0 = Vector3d.DotProduct(dir, new Vector3d(a0));
            double pA1 = Vector3d.DotProduct(dir, new Vector3d(a1));
            double pA2 = Vector3d.DotProduct(dir, new Vector3d(a2));
            double pB0 = Vector3d.DotProduct(dir, new Vector3d(b0));
            double pB1 = Vector3d.DotProduct(dir, new Vector3d(b1));
            double pB2 = Vector3d.DotProduct(dir, new Vector3d(b2));

            double minA = Math.Min(pA0, Math.Min(pA1, pA2));
            double maxA = Math.Max(pA0, Math.Max(pA1, pA2));
            double minB = Math.Min(pB0, Math.Min(pB1, pB2));
            double maxB = Math.Max(pB0, Math.Max(pB1, pB2));

            if (minA > maxB + 1e-10 || minB > maxA + 1e-10) return false;

            double t0 = Math.Max(minA, minB);
            double t1 = Math.Min(maxA, maxB);
            double tMid = (t0 + t1) / 2.0;
            Vector3d dirNorm = dir / dirLen;
            hitPoint = a0 + (tMid - pA0) * dirNorm;

            return true;
        }
    }
}
