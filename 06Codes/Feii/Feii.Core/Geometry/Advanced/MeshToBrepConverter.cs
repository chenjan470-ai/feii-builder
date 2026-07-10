using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 网格到Brep转换器
    /// 将TriMesh、QuadMesh、Mesh转换为Brep
    /// </summary>
    public static class MeshToBrepConverter
    {
        public static Brep? ConvertTriMeshToBrep(TriMesh triMesh)
        {
            if (triMesh == null || triMesh.VertexCount < 3 || triMesh.FaceCount == 0)
                return null;

            var brep = new Brep();
            var vertexMap = new Dictionary<int, int>();

            for (int i = 0; i < triMesh.VertexCount; i++)
            {
                var vertex = brep.AddVertex(triMesh.Vertices[i]);
                vertexMap[i] = vertex.VertexIndex;
            }

            for (int faceIdx = 0; faceIdx < triMesh.FaceCount; faceIdx++)
            {
                var triFace = triMesh.TriFaces[faceIdx];
                var brepFace = CreateTriangularBrepFace(brep, triMesh, triFace);
                if (brepFace != null)
                {
                    var loop = brep.AddLoop(brepFace.FaceIndex);
                    CreateLoopEdges(brep, triMesh, triFace, vertexMap, loop);
                }
            }

            return brep;
        }

        public static Brep? ConvertQuadMeshToBrep(QuadMesh quadMesh)
        {
            if (quadMesh == null || quadMesh.VertexCount < 4 || quadMesh.FaceCount == 0)
                return null;

            var brep = new Brep();
            var vertexMap = new Dictionary<int, int>();

            for (int i = 0; i < quadMesh.VertexCount; i++)
            {
                var vertex = brep.AddVertex(quadMesh.Vertices[i]);
                vertexMap[i] = vertex.VertexIndex;
            }

            for (int faceIdx = 0; faceIdx < quadMesh.FaceCount; faceIdx++)
            {
                var quadFace = quadMesh.QuadFaces[faceIdx];
                var brepFace = CreateQuadBrepFace(brep, quadMesh, quadFace);
                if (brepFace != null)
                {
                    var loop = brep.AddLoop(brepFace.FaceIndex);
                    CreateQuadLoopEdges(brep, quadMesh, quadFace, vertexMap, loop);
                }
            }

            return brep;
        }

        public static Brep? ConvertMeshToBrep(Mesh mesh)
        {
            if (mesh == null || mesh.Vertices.Count < 3 || mesh.Faces.Count == 0)
                return null;

            var brep = new Brep();
            var vertexMap = new Dictionary<int, int>();

            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                var vertex = brep.AddVertex(mesh.Vertices[i]);
                vertexMap[i] = vertex.VertexIndex;
            }

            for (int faceIdx = 0; faceIdx < mesh.Faces.Count; faceIdx++)
            {
                var face = mesh.Faces[faceIdx];
                BrepFace? brepFace;

                if (face.IsTriangle)
                {
                    brepFace = CreateTriangularBrepFaceFromMesh(brep, mesh, face);
                    if (brepFace != null)
                    {
                        var loop = brep.AddLoop(brepFace.FaceIndex);
                        CreateMeshLoopEdges(brep, mesh, face, vertexMap, loop, 3);
                    }
                }
                else if (face.IsQuad)
                {
                    brepFace = CreateQuadBrepFaceFromMesh(brep, mesh, face);
                    if (brepFace != null)
                    {
                        var loop = brep.AddLoop(brepFace.FaceIndex);
                        CreateMeshLoopEdges(brep, mesh, face, vertexMap, loop, 4);
                    }
                }
            }

            return brep;
        }

        private static BrepFace? CreateTriangularBrepFace(Brep brep, TriMesh mesh, TriFace triFace)
        {
            var p0 = mesh.Vertices[triFace[0]];
            var p1 = mesh.Vertices[triFace[1]];
            var p2 = mesh.Vertices[triFace[2]];

            var plane = new Plane(p0, p1, p2);
            var planeSurface = new PlaneSurface(plane, new Interval(0, 1), new Interval(0, 1));
            return brep.AddFace(planeSurface);
        }

        private static BrepFace? CreateQuadBrepFace(Brep brep, QuadMesh mesh, QuadFace quadFace)
        {
            var p0 = mesh.Vertices[quadFace[0]];
            var p1 = mesh.Vertices[quadFace[1]];
            var p2 = mesh.Vertices[quadFace[2]];
            var p3 = mesh.Vertices[quadFace[3]];

            if (IsCoplanar(p0, p1, p2, p3))
            {
                var plane = new Plane(p0, p1, p2);
                var planeSurface = new PlaneSurface(plane, new Interval(0, 1), new Interval(0, 1));
                return brep.AddFace(planeSurface);
            }
            else
            {
                return CreateBilinearSurface(brep, p0, p1, p2, p3);
            }
        }

        private static BrepFace? CreateTriangularBrepFaceFromMesh(Brep brep, Mesh mesh, MeshFace face)
        {
            var p0 = mesh.Vertices[face[0]];
            var p1 = mesh.Vertices[face[1]];
            var p2 = mesh.Vertices[face[2]];

            var plane = new Plane(p0, p1, p2);
            var planeSurface = new PlaneSurface(plane, new Interval(0, 1), new Interval(0, 1));
            return brep.AddFace(planeSurface);
        }

        private static BrepFace? CreateQuadBrepFaceFromMesh(Brep brep, Mesh mesh, MeshFace face)
        {
            var p0 = mesh.Vertices[face[0]];
            var p1 = mesh.Vertices[face[1]];
            var p2 = mesh.Vertices[face[2]];
            var p3 = mesh.Vertices[face[3]];

            if (IsCoplanar(p0, p1, p2, p3))
            {
                var plane = new Plane(p0, p1, p2);
                var planeSurface = new PlaneSurface(plane, new Interval(0, 1), new Interval(0, 1));
                return brep.AddFace(planeSurface);
            }
            else
            {
                return CreateBilinearSurface(brep, p0, p1, p2, p3);
            }
        }

        private static BrepFace? CreateBilinearSurface(Brep brep, Point3d p0, Point3d p1, Point3d p2, Point3d p3)
        {
            var center = new Point3d(
                (p0.X + p1.X + p2.X + p3.X) / 4,
                (p0.Y + p1.Y + p2.Y + p3.Y) / 4,
                (p0.Z + p1.Z + p2.Z + p3.Z) / 4
            );

            var v1 = p1 - p0;
            var v2 = p3 - p0;
            var normal = Vector3d.CrossProduct(v1, v2);
            normal.Unitize();

            var plane = new Plane(center, normal);
            var planeSurface = new PlaneSurface(plane, new Interval(0, 1), new Interval(0, 1));
            return brep.AddFace(planeSurface);
        }

        private static void CreateLoopEdges(Brep brep, TriMesh mesh, TriFace triFace, Dictionary<int, int> vertexMap, BrepLoop loop)
        {
            var indices = new[] { triFace[0], triFace[1], triFace[2] };
            for (int i = 0; i < 3; i++)
            {
                var startIdx = indices[i];
                var endIdx = indices[(i + 1) % 3];
                var startPt = mesh.Vertices[startIdx];
                var endPt = mesh.Vertices[endIdx];

                var lineCurve = new LineCurve(startPt, endPt);
                var edge = brep.AddEdge(lineCurve, vertexMap[startIdx], vertexMap[endIdx], new Interval(0, 1));
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, lineCurve, false);
            }
        }

        private static void CreateQuadLoopEdges(Brep brep, QuadMesh mesh, QuadFace quadFace, Dictionary<int, int> vertexMap, BrepLoop loop)
        {
            var indices = new[] { quadFace[0], quadFace[1], quadFace[2], quadFace[3] };
            for (int i = 0; i < 4; i++)
            {
                var startIdx = indices[i];
                var endIdx = indices[(i + 1) % 4];
                var startPt = mesh.Vertices[startIdx];
                var endPt = mesh.Vertices[endIdx];

                var lineCurve = new LineCurve(startPt, endPt);
                var edge = brep.AddEdge(lineCurve, vertexMap[startIdx], vertexMap[endIdx], new Interval(0, 1));
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, lineCurve, false);
            }
        }

        private static void CreateMeshLoopEdges(Brep brep, Mesh mesh, MeshFace face, Dictionary<int, int> vertexMap, BrepLoop loop, int vertexCount)
        {
            var indices = new int[vertexCount];
            for (int i = 0; i < vertexCount; i++)
                indices[i] = face[i];

            for (int i = 0; i < vertexCount; i++)
            {
                var startIdx = indices[i];
                var endIdx = indices[(i + 1) % vertexCount];
                var startPt = mesh.Vertices[startIdx];
                var endPt = mesh.Vertices[endIdx];

                var lineCurve = new LineCurve(startPt, endPt);
                var edge = brep.AddEdge(lineCurve, vertexMap[startIdx], vertexMap[endIdx], new Interval(0, 1));
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, lineCurve, false);
            }
        }

        private static bool IsCoplanar(Point3d p0, Point3d p1, Point3d p2, Point3d p3, double tolerance = 1e-6)
        {
            var v1 = p1 - p0;
            var v2 = p2 - p0;
            var v3 = p3 - p0;

            var normal = Vector3d.CrossProduct(v1, v2);
            var volume = Vector3d.DotProduct(normal, v3);

            return Math.Abs(volume) < tolerance;
        }
    }
}