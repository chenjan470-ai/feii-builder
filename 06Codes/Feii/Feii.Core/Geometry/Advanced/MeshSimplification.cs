using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Meshes;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public class MeshSimplification
    {
        private double _targetReduction = 0.5;
        private double _edgeLengthThreshold = 0.01;

        public double TargetReduction { get => _targetReduction; set => _targetReduction = Math.Clamp(value, 0, 0.99); }
        public double EdgeLengthThreshold { get => _edgeLengthThreshold; set => _edgeLengthThreshold = Math.Max(0, value); }

        public Result<Mesh> Simplify(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);

            if (mesh.VertexCount < 4 || _targetReduction <= 0 || _targetReduction >= 1)
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "invalid input parameters");

            int targetCount = Math.Max(4, (int)(mesh.VertexCount * (1.0 - _targetReduction)));
            return Result<Mesh>.Success(QemSimplify(mesh, targetCount));
        }

        public Result<Mesh> Simplify(Mesh mesh, ReduceMeshParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            ArgumentNullException.ThrowIfNull(parameters);

            _targetReduction = 1.0 - parameters.Accuracy;
            return Simplify(mesh);
        }

        private static Mesh QemSimplify(Mesh mesh, int targetVertexCount)
        {
            var vertices = new List<Point3d>();
            for (int i = 0; i < mesh.VertexCount; i++) vertices.Add(mesh.Vertices[i]);
            var faces = new List<MeshFace>();
            for (int i = 0; i < mesh.FaceCount; i++) faces.Add(mesh.Faces[i]);

            var vertexQuadrics = ComputeQuadrics(vertices, faces);
            var alive = new bool[vertices.Count];
            for (int i = 0; i < vertices.Count; i++) alive[i] = true;

            var faceAlive = new bool[faces.Count];
            for (int i = 0; i < faces.Count; i++) faceAlive[i] = true;

            var edgeCollapses = BuildEdgeCollapseList(vertices, faces, faceAlive, vertexQuadrics);

            int removedCount = 0;
            int maxRemove = vertices.Count - targetVertexCount;

            foreach (var collapse in edgeCollapses)
            {
                if (removedCount >= maxRemove) break;

                int v0 = collapse.V0;
                int v1 = collapse.V1;

                if (!alive[v0] || !alive[v1]) continue;
                if (v0 == v1) continue;

                Point3d newPos = collapse.Position;

                if (IsEdgeCollapseValid(v0, v1, newPos, vertices, faces, faceAlive))
                {
                    vertices[v0] = newPos;
                    alive[v1] = false;

                    for (int fi = 0; fi < faces.Count; fi++)
                    {
                        if (!faceAlive[fi]) continue;
                        var f = faces[fi];
                        var indices = new List<int>();
                        for (int k = 0; k < f.VertexCount; k++)
                        {
                            int idx = f[k];
                            if (idx == v1) idx = v0;
                            indices.Add(idx);
                        }

                        bool hasDup = false;
                        for (int a = 0; a < indices.Count; a++)
                            for (int b = a + 1; b < indices.Count; b++)
                                if (indices[a] == indices[b]) hasDup = true;

                        if (hasDup)
                        {
                            faceAlive[fi] = false;
                        }
                        else
                        {
                            if (indices.Count == 3)
                                faces[fi] = new TriFace(indices[0], indices[1], indices[2]);
                            else if (indices.Count == 4)
                                faces[fi] = new QuadFace(indices[0], indices[1], indices[2], indices[3]);
                        }
                    }

                    removedCount++;
                }
            }

            return RebuildMesh(vertices, faces, faceAlive, alive);
        }

        private static List<double[]> ComputeQuadrics(List<Point3d> vertices, List<MeshFace> faces)
        {
            var quadrics = new List<double[]>(vertices.Count);
            for (int i = 0; i < vertices.Count; i++)
                quadrics.Add(new double[10]);

            foreach (var face in faces)
            {
                if (face.VertexCount < 3) continue;
                Point3d p0 = vertices[face[0]];
                Point3d p1 = vertices[face[1]];
                Point3d p2 = vertices[face[2]];

                Vector3d e1 = p1 - p0;
                Vector3d e2 = p2 - p0;
                Vector3d normal = Vector3d.CrossProduct(e1, e2);
                double len = normal.Length;
                if (len < 1e-15) continue;
                normal = normal / len;

                double a = normal.X, b = normal.Y, c = normal.Z;
                double d = -(a * p0.X + b * p0.Y + c * p0.Z);

                double[] q = [a * a, a * b, a * c, a * d, b * b, b * c, b * d, c * c, c * d, d * d];

                for (int vi = 0; vi < face.VertexCount; vi++)
                    AddQuadric(quadrics[face[vi]], q);
            }

            return quadrics;
        }

        private static void AddQuadric(double[] target, double[] source)
        {
            for (int i = 0; i < 10; i++)
                target[i] += source[i];
        }

        private static List<EdgeCollapse> BuildEdgeCollapseList(List<Point3d> vertices, List<MeshFace> faces,
            bool[] faceAlive, List<double[]> quadrics)
        {
            var edgeSet = new HashSet<(int, int)>();

            for (int fi = 0; fi < faces.Count; fi++)
            {
                if (!faceAlive[fi]) continue;
                var f = faces[fi];

                for (int j = 0; j < f.VertexCount; j++)
                {
                    int v0 = f[j];
                    int v1 = f[(j + 1) % f.VertexCount];
                    AddEdgeToSet(edgeSet, v0, v1);
                }
            }

            var collapses = new List<EdgeCollapse>();
            foreach (var (v0, v1) in edgeSet)
            {
                double[] combined = new double[10];
                for (int i = 0; i < 10; i++)
                    combined[i] = quadrics[v0][i] + quadrics[v1][i];

                Point3d optimal = ComputeOptimalPosition(combined, vertices[v0], vertices[v1]);
                double cost = EvaluateQuadric(combined, optimal);

                collapses.Add(new EdgeCollapse(v0, v1, optimal, cost));
            }

            collapses.Sort((a, b) => a.Cost.CompareTo(b.Cost));
            return collapses;
        }

        private static void AddEdgeToSet(HashSet<(int, int)> edgeSet, int a, int b)
        {
            int min = Math.Min(a, b), max = Math.Max(a, b);
            edgeSet.Add((min, max));
        }

        private static Point3d ComputeOptimalPosition(double[] q, Point3d p0, Point3d p1)
        {
            double a00 = q[0], a01 = q[1], a02 = q[2], a03 = q[3];
            double a11 = q[4], a12 = q[5], a13 = q[6];
            double a22 = q[7], a23 = q[8];

            double det = a00 * (a11 * a22 - a12 * a12) -
                         a01 * (a01 * a22 - a12 * a02) +
                         a02 * (a01 * a12 - a11 * a02);

            if (Math.Abs(det) > 1e-10)
            {
                double x = (-a03 * (a11 * a22 - a12 * a12) +
                            a01 * (a13 * a22 - a12 * a23) -
                            a02 * (a13 * a12 - a11 * a23)) / det;
                double y = (a00 * (a13 * a22 - a12 * a23) -
                            a03 * (a01 * a22 - a12 * a02) +
                            a02 * (a01 * a23 - a13 * a02)) / det;
                double z = (a00 * (a11 * a23 - a13 * a12) -
                            a01 * (a01 * a23 - a13 * a02) +
                            a03 * (a01 * a12 - a11 * a02)) / det;

                return new Point3d(x, y, z);
            }

            double cost0 = EvaluateQuadric(q, p0);
            double cost1 = EvaluateQuadric(q, p1);
            Point3d mid = p0 + (p1 - p0) * 0.5;
            double costMid = EvaluateQuadric(q, mid);

            if (cost0 <= cost1 && cost0 <= costMid) return p0;
            if (cost1 <= cost0 && cost1 <= costMid) return p1;
            return mid;
        }

        private static double EvaluateQuadric(double[] q, Point3d p)
        {
            double x = p.X, y = p.Y, z = p.Z;
            return q[0] * x * x + 2 * q[1] * x * y + 2 * q[2] * x * z + 2 * q[3] * x +
                   q[4] * y * y + 2 * q[5] * y * z + 2 * q[6] * y +
                   q[7] * z * z + 2 * q[8] * z +
                   q[9];
        }

        private static bool IsEdgeCollapseValid(int v0, int v1, Point3d newPos, List<Point3d> vertices,
            List<MeshFace> faces, bool[] faceAlive)
        {
            for (int fi = 0; fi < faces.Count; fi++)
            {
                if (!faceAlive[fi]) continue;
                var f = faces[fi];

                bool hasV0 = false, hasV1 = false;
                for (int k = 0; k < f.VertexCount; k++)
                {
                    if (f[k] == v0) hasV0 = true;
                    if (f[k] == v1) hasV1 = true;
                }

                if (!hasV1) continue;
                if (hasV0) continue;

                var testVerts = new List<Point3d>();
                for (int k = 0; k < f.VertexCount; k++)
                    testVerts.Add(f[k] == v1 ? newPos : vertices[f[k]]);

                for (int i = 0; i < testVerts.Count - 2; i++)
                {
                    Vector3d e1 = testVerts[i + 1] - testVerts[i];
                    Vector3d e2 = testVerts[i + 2] - testVerts[i];
                    Vector3d normal = Vector3d.CrossProduct(e1, e2);
                    if (normal.Length < 1e-15) return false;
                }
            }

            return true;
        }

        private static Mesh RebuildMesh(List<Point3d> vertices, List<MeshFace> faces,
            bool[] faceAlive, bool[] vertexAlive)
        {
            var indexMap = new int[vertices.Count];
            for (int i = 0; i < indexMap.Length; i++) indexMap[i] = -1;

            var newVertices = new List<Point3d>();
            for (int i = 0; i < vertices.Count; i++)
            {
                if (vertexAlive[i])
                {
                    indexMap[i] = newVertices.Count;
                    newVertices.Add(vertices[i]);
                }
            }

            var result = new Mesh();
            foreach (var v in newVertices)
                result.Vertices.AddVertex(v);

            for (int fi = 0; fi < faces.Count; fi++)
            {
                if (!faceAlive[fi]) continue;
                var f = faces[fi];

                var mappedIndices = new List<int>();
                bool allValid = true;
                for (int k = 0; k < f.VertexCount; k++)
                {
                    int mapped = indexMap[f[k]];
                    if (mapped < 0) { allValid = false; break; }
                    mappedIndices.Add(mapped);
                }

                if (!allValid) continue;

                if (mappedIndices.Count == 3)
                    result.Faces.AddFace(new TriFace(mappedIndices[0], mappedIndices[1], mappedIndices[2]));
                else if (mappedIndices.Count == 4)
                    result.Faces.AddFace(new QuadFace(mappedIndices[0], mappedIndices[1], mappedIndices[2], mappedIndices[3]));
            }

            return result;
        }

        private readonly struct EdgeCollapse
        {
            public readonly int V0;
            public readonly int V1;
            public readonly Point3d Position;
            public readonly double Cost;

            public EdgeCollapse(int v0, int v1, Point3d position, double cost)
            {
                V0 = v0; V1 = v1; Position = position; Cost = cost;
            }
        }
    }
}
