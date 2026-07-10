using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Utilities
{
    public static class MeshHelpers
    {
        public static Mesh CreateFromCurvePipe(Curve curve, double radius, int segments, bool capEnds)
        {
            if (curve == null || radius <= 0 || segments < 3)
                return new Mesh();

            var mesh = new Mesh();
            int sampleCount = Math.Max(segments * 4, 50);
            double curveLength = curve.Length;
            if (curveLength <= 0)
                return new Mesh();

            var rings = new List<List<int>>();
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = curve.Domain.T0 + (double)i / sampleCount * (curve.Domain.T1 - curve.Domain.T0);
                Point3d center = curve.PointAt(t);
                Vector3d tangent = curve.TangentAt(t);
                if (tangent.Length < 1e-10)
                    continue;
                tangent.Unitize();

                Vector3d up = Math.Abs(tangent.Z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0);
                Vector3d normal = Vector3d.CrossProduct(tangent, up);
                if (normal.Length < 1e-10)
                    continue;
                normal.Unitize();
                Vector3d binormal = Vector3d.CrossProduct(tangent, normal).Normalized;

                var ring = new List<int>();
                for (int j = 0; j < segments; j++)
                {
                    double angle = 2.0 * Math.PI * j / segments;
                    double cosA = Math.Cos(angle);
                    double sinA = Math.Sin(angle);
                    Point3d pt = center + normal * (radius * cosA) + binormal * (radius * sinA);
                    int idx = mesh.Vertices.AddVertex(pt);
                    ring.Add(idx);
                }
                rings.Add(ring);
            }

            for (int i = 0; i < rings.Count - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int jNext = (j + 1) % segments;
                    int v0 = rings[i][j];
                    int v1 = rings[i][jNext];
                    int v2 = rings[i + 1][jNext];
                    int v3 = rings[i + 1][j];
                    mesh.Faces.AddQuadFace(v0, v1, v2, v3);
                }
            }

            if (capEnds && rings.Count > 0)
            {
                int ci = mesh.Vertices.AddVertex(curve.PointAt(curve.Domain.T0));
                for (int j = 0; j < segments; j++)
                {
                    int jNext = (j + 1) % segments;
                    mesh.Faces.AddTriFace(ci, rings[0][j], rings[0][jNext]);
                }

                int ce = mesh.Vertices.AddVertex(curve.PointAt(curve.Domain.T1));
                int lastRingStart = rings.Count - 1;
                for (int j = 0; j < segments; j++)
                {
                    int jNext = (j + 1) % segments;
                    mesh.Faces.AddTriFace(ce, rings[lastRingStart][jNext], rings[lastRingStart][j]);
                }
            }

            return mesh;
        }

        public static Mesh CreateFromCurveExtrusion(Curve curve, Vector3d direction, double distance)
        {
            if (curve == null || direction.Length < 1e-10 || distance <= 0)
                return new Mesh();

            var mesh = new Mesh();
            var nurbs = curve.ToNurbsCurve();
            if (nurbs == null)
                return new Mesh();

            var dir = direction;
            dir.Unitize();
            dir = dir * distance;

            int count = nurbs.ControlPoints.Count;
            for (int i = 0; i < count; i++)
            {
                var pt = nurbs.ControlPoints[i].Location;
                mesh.Vertices.AddVertex(pt);
            }
            for (int i = 0; i < count; i++)
            {
                var pt = nurbs.ControlPoints[i].Location + dir;
                mesh.Vertices.AddVertex(pt);
            }

            for (int i = 0; i < count - 1; i++)
            {
                mesh.Faces.AddQuadFace(i, i + 1, count + i + 1, count + i);
            }

            return mesh;
        }

        public static Mesh CreatePlanarMesh(Polyline boundary)
        {
            if (boundary == null || boundary.Count < 4)
                return new Mesh();

            var mesh = new Mesh();
            var vertexIndices = new List<int>();
            foreach (var pt in boundary)
                vertexIndices.Add(mesh.Vertices.AddVertex(pt));

            int centerIdx = mesh.Vertices.AddVertex(new Point3d(0, 0, 0));
            double cx = 0, cy = 0, cz = 0;
            int n = boundary.Count - 1;
            for (int i = 0; i < n; i++)
            {
                cx += boundary[i].X;
                cy += boundary[i].Y;
                cz += boundary[i].Z;
            }
            mesh.Vertices[centerIdx] = new Point3d(cx / n, cy / n, cz / n);

            for (int i = 0; i < n; i++)
            {
                int next = (i + 1) % n;
                mesh.Faces.AddTriFace(vertexIndices[i], vertexIndices[next], centerIdx);
            }

            return mesh;
        }

        public static double ComputeMeshVolume(Mesh mesh)
        {
            if (mesh == null || !mesh.IsClosed)
                return 0;

            double volume = 0;
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                Point3d p0 = mesh.Vertices[face[0]];
                Point3d p1 = mesh.Vertices[face[1]];
                Point3d p2 = mesh.Vertices[face[2]];

                volume += (p0.X * (p1.Y * p2.Z - p2.Y * p1.Z)
                         - p1.X * (p0.Y * p2.Z - p2.Y * p0.Z)
                         + p2.X * (p0.Y * p1.Z - p1.Y * p0.Z)) / 6.0;
            }
            return volume;
        }

        public static double ComputeMeshArea(Mesh mesh)
        {
            if (mesh == null)
                return 0;

            double area = 0;
            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                Point3d p0 = mesh.Vertices[face[0]];
                Point3d p1 = mesh.Vertices[face[1]];
                Point3d p2 = mesh.Vertices[face[2]];
                Vector3d cross = Vector3d.CrossProduct(p1 - p0, p2 - p0);
                area += cross.Length * 0.5;

                if (face.IsQuad)
                {
                    Point3d p3 = mesh.Vertices[face[3]];
                    Vector3d cross2 = Vector3d.CrossProduct(p2 - p0, p3 - p0);
                    area += cross2.Length * 0.5;
                }
            }
            return area;
        }

        public static Vector3d ComputeFaceNormal(Mesh mesh, int faceIndex)
        {
            if (mesh == null || faceIndex < 0 || faceIndex >= mesh.Faces.Count)
                return Vector3d.Zero;

            var face = mesh.Faces[faceIndex];
            Point3d p0 = mesh.Vertices[face[0]];
            Point3d p1 = mesh.Vertices[face[1]];
            Point3d p2 = mesh.Vertices[face[2]];
            Vector3d normal = Vector3d.CrossProduct(p1 - p0, p2 - p0);
            if (normal.Length > 1e-10)
                normal.Unitize();
            return normal;
        }

        public static Point3d ComputeFaceCenter(Mesh mesh, int faceIndex)
        {
            if (mesh == null || faceIndex < 0 || faceIndex >= mesh.Faces.Count)
                return Point3d.Origin;

            var face = mesh.Faces[faceIndex];
            Point3d p0 = mesh.Vertices[face[0]];
            Point3d p1 = mesh.Vertices[face[1]];
            Point3d p2 = mesh.Vertices[face[2]];

            if (face.IsTriangle)
            {
                return new Point3d(
                    (p0.X + p1.X + p2.X) / 3.0,
                    (p0.Y + p1.Y + p2.Y) / 3.0,
                    (p0.Z + p1.Z + p2.Z) / 3.0);
            }

            Point3d p3 = mesh.Vertices[face[3]];
            return new Point3d(
                (p0.X + p1.X + p2.X + p3.X) / 4.0,
                (p0.Y + p1.Y + p2.Y + p3.Y) / 4.0,
                (p0.Z + p1.Z + p2.Z + p3.Z) / 4.0);
        }

        public static Mesh WeldVertices(Mesh mesh, double tolerance)
        {
            if (mesh == null)
                return new Mesh();

            var result = new Mesh();
            var vertexMap = new Dictionary<int, int>();
            var uniqueVertices = new List<Point3d>();
            var toleranceSq = tolerance * tolerance;

            for (int i = 0; i < mesh.Vertices.Count; i++)
            {
                int foundIdx = -1;
                for (int j = 0; j < uniqueVertices.Count; j++)
                {
                    double dx = mesh.Vertices[i].X - uniqueVertices[j].X;
                    double dy = mesh.Vertices[i].Y - uniqueVertices[j].Y;
                    double dz = mesh.Vertices[i].Z - uniqueVertices[j].Z;
                    if (dx * dx + dy * dy + dz * dz < toleranceSq)
                    {
                        foundIdx = j;
                        break;
                    }
                }

                if (foundIdx >= 0)
                {
                    vertexMap[i] = foundIdx;
                }
                else
                {
                    uniqueVertices.Add(mesh.Vertices[i]);
                    vertexMap[i] = uniqueVertices.Count - 1;
                }
            }

            foreach (var v in uniqueVertices)
                result.Vertices.AddVertex(v);

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                if (face.IsTriangle)
                    result.Faces.AddTriFace(vertexMap[face[0]], vertexMap[face[1]], vertexMap[face[2]]);
                else if (face.IsQuad)
                    result.Faces.AddQuadFace(vertexMap[face[0]], vertexMap[face[1]], vertexMap[face[2]], vertexMap[face[3]]);
            }

            return result;
        }

        public static Mesh FlipNormals(Mesh mesh)
        {
            if (mesh == null)
                return new Mesh();

            var result = new Mesh();
            foreach (var v in mesh.Vertices)
                result.Vertices.AddVertex(v);

            for (int i = 0; i < mesh.Faces.Count; i++)
            {
                var face = mesh.Faces[i];
                if (face.IsTriangle)
                    result.Faces.AddTriFace(face[2], face[1], face[0]);
                else if (face.IsQuad)
                    result.Faces.AddQuadFace(face[3], face[2], face[1], face[0]);
            }

            return result;
        }
    }
}
