using Feii.Shared.Errors;

namespace Feii.Core.Geometry.SubDs
{
    /// <summary>
    /// SubD曲面插值器
    /// 对标 OpenSubdiv 的极限曲面插值功能
    /// 计算Catmull-Clark细分极限曲面上的点和法线
    /// 参考Halstead et al. 1993论文的解析极限点公式
    /// </summary>
    public class SubDSurfaceInterpolator
    {
        private readonly SubD _subd;

        public SubDSurfaceInterpolator(SubD subd)
        {
            _subd = subd ?? throw new ArgumentNullException(nameof(subd));
        }

        /// <summary>
        /// 插值计算极限曲面上的点位置
        /// Catmull-Clark极限点公式（Halstead et al. 1993）：
        /// P_limit = (n-2)/n * P + 3/(n*n) * R + 1/(n*n) * Q
        /// 其中 Q = 面点平均，R = 边中点平均，P = 原始顶点位置
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>极限曲面上的点位置</returns>
        public Result<Point3d> Interpolate(int vertexIndex)
        {
            if (vertexIndex < 0 || vertexIndex >= _subd.Vertices.Count)
                return Result<Point3d>.Failure("SubD.InvalidVertexIndex", "顶点索引超出范围", "SubDSurfaceInterpolator");

            var vertex = _subd.Vertices[vertexIndex];
            if (vertex.EdgeIndices.Count == 0)
                return Result<Point3d>.Success(vertex.Location);

            bool isBoundary = IsBoundaryVertex(vertexIndex);

            if (isBoundary)
                return Result<Point3d>.Success(ComputeBoundaryLimitPoint(vertexIndex));

            if (vertex.IsCorner)
                return Result<Point3d>.Success(vertex.Location);

            if (vertex.IsCrease)
                return Result<Point3d>.Success(ComputeCreaseLimitPoint(vertexIndex));

            return Result<Point3d>.Success(ComputeSmoothLimitPoint(vertexIndex));
        }

        /// <summary>
        /// 计算极限曲面法线
        /// </summary>
        /// <param name="vertexIndex">顶点索引</param>
        /// <returns>极限法线向量</returns>
        public Result<Vector3d> InterpolateNormal(int vertexIndex)
        {
            if (vertexIndex < 0 || vertexIndex >= _subd.Vertices.Count)
                return Result<Vector3d>.Failure("SubD.InvalidVertexIndex", "顶点索引超出范围", "SubDSurfaceInterpolator");

            var vertex = _subd.Vertices[vertexIndex];
            if (vertex.EdgeIndices.Count < 2)
                return Result<Vector3d>.Success(Vector3d.ZAxis);

            bool isBoundary = IsBoundaryVertex(vertexIndex);
            if (isBoundary)
                return Result<Vector3d>.Success(ComputeBoundaryLimitNormal(vertexIndex));

            var limitPointResult = Interpolate(vertexIndex);
            if (limitPointResult.IsFailed)
                return Result<Vector3d>.Failure(limitPointResult.Error!);

            Point3d p = limitPointResult.Value!;
            Vector3d normal = Vector3d.Zero;

            for (int i = 0; i < vertex.EdgeIndices.Count; i++)
            {
                int next = (i + 1) % vertex.EdgeIndices.Count;
                var edge0 = _subd.Edges[vertex.EdgeIndices[i]];
                var edge1 = _subd.Edges[vertex.EdgeIndices[next]];

                int ni0 = edge0.GetOtherVertex(vertexIndex);
                int ni1 = edge1.GetOtherVertex(vertexIndex);

                var p0Result = Interpolate(ni0);
                var p1Result = Interpolate(ni1);
                if (p0Result.IsFailed || p1Result.IsFailed)
                    continue;

                Vector3d t0 = p0Result.Value! - p;
                Vector3d t1 = p1Result.Value! - p;
                normal += Vector3d.CrossProduct(t0, t1);
            }

            if (normal.Length > 1e-10)
                return Result<Vector3d>.Success(normal.Normalized);

            return Result<Vector3d>.Success(Vector3d.ZAxis);
        }

        /// <summary>
        /// 批量插值所有极限点
        /// </summary>
        /// <returns>极限点数组</returns>
        public Result<Point3d[]> InterpolateAll()
        {
            var points = new Point3d[_subd.Vertices.Count];
            for (int i = 0; i < _subd.Vertices.Count; i++)
            {
                var result = Interpolate(i);
                if (result.IsFailed)
                    return Result<Point3d[]>.Failure(result.Error!);
                points[i] = result.Value!;
            }
            return Result<Point3d[]>.Success(points);
        }

        private bool IsBoundaryVertex(int vertexIndex)
        {
            var vertex = _subd.Vertices[vertexIndex];
            foreach (int ei in vertex.EdgeIndices)
            {
                var edge = _subd.Edges[ei];
                if (edge.IsCrease || edge.FaceIndices.Count < 2)
                    return true;
            }
            return false;
        }

        private Point3d ComputeSmoothLimitPoint(int vertexIndex)
        {
            var vertex = _subd.Vertices[vertexIndex];
            int n = vertex.EdgeIndices.Count;
            if (n == 0) return vertex.Location;

            Point3d p = vertex.Location;
            Point3d q = Point3d.Origin;
            Point3d r = Point3d.Origin;

            foreach (int fi in vertex.FaceIndices)
                q += ComputeFaceCentroid(fi);
            q /= n;

            foreach (int ei in vertex.EdgeIndices)
            {
                var edge = _subd.Edges[ei];
                Point3d v0 = _subd.Vertices[edge.StartVertex].Location;
                Point3d v1 = _subd.Vertices[edge.EndVertex].Location;
                r += new Point3d((v0.X + v1.X) / 2.0, (v0.Y + v1.Y) / 2.0, (v0.Z + v1.Z) / 2.0);
            }
            r /= n;

            double nn = n;
            return new Point3d(
                (nn - 2) / nn * p.X + 3.0 / (nn * nn) * r.X + 1.0 / (nn * nn) * q.X,
                (nn - 2) / nn * p.Y + 3.0 / (nn * nn) * r.Y + 1.0 / (nn * nn) * q.Y,
                (nn - 2) / nn * p.Z + 3.0 / (nn * nn) * r.Z + 1.0 / (nn * nn) * q.Z);
        }

        private Point3d ComputeBoundaryLimitPoint(int vertexIndex)
        {
            var vertex = _subd.Vertices[vertexIndex];
            Point3d p = vertex.Location;

            var boundaryNeighbors = new List<Point3d>();
            foreach (int ei in vertex.EdgeIndices)
            {
                var edge = _subd.Edges[ei];
                if (edge.IsCrease || edge.FaceIndices.Count < 2)
                {
                    int neighborIdx = edge.GetOtherVertex(vertexIndex);
                    boundaryNeighbors.Add(_subd.Vertices[neighborIdx].Location);
                }
            }

            if (boundaryNeighbors.Count == 0)
                return p;

            if (boundaryNeighbors.Count == 1)
            {
                return new Point3d(
                    2.0 / 3.0 * p.X + 1.0 / 3.0 * boundaryNeighbors[0].X,
                    2.0 / 3.0 * p.Y + 1.0 / 3.0 * boundaryNeighbors[0].Y,
                    2.0 / 3.0 * p.Z + 1.0 / 3.0 * boundaryNeighbors[0].Z);
            }

            return new Point3d(
                4.0 / 6.0 * p.X + 1.0 / 6.0 * boundaryNeighbors[0].X + 1.0 / 6.0 * boundaryNeighbors[1].X,
                4.0 / 6.0 * p.Y + 1.0 / 6.0 * boundaryNeighbors[0].Y + 1.0 / 6.0 * boundaryNeighbors[1].Y,
                4.0 / 6.0 * p.Z + 1.0 / 6.0 * boundaryNeighbors[0].Z + 1.0 / 6.0 * boundaryNeighbors[1].Z);
        }

        private Point3d ComputeCreaseLimitPoint(int vertexIndex)
        {
            return ComputeBoundaryLimitPoint(vertexIndex);
        }

        private Point3d ComputeFaceCentroid(int faceIndex)
        {
            var face = _subd.Faces[faceIndex];
            if (face.VertexIndices.Count == 0)
                return Point3d.Origin;

            double x = 0, y = 0, z = 0;
            foreach (int vi in face.VertexIndices)
            {
                var v = _subd.Vertices[vi].Location;
                x += v.X;
                y += v.Y;
                z += v.Z;
            }
            int n = face.VertexIndices.Count;
            return new Point3d(x / n, y / n, z / n);
        }

        private Vector3d ComputeBoundaryLimitNormal(int vertexIndex)
        {
            var vertex = _subd.Vertices[vertexIndex];
            var boundaryNeighbors = new List<int>();
            foreach (int ei in vertex.EdgeIndices)
            {
                var edge = _subd.Edges[ei];
                if (edge.IsCrease || edge.FaceIndices.Count < 2)
                    boundaryNeighbors.Add(edge.GetOtherVertex(vertexIndex));
            }

            if (boundaryNeighbors.Count < 2)
                return Vector3d.ZAxis;

            Point3d p = vertex.Location;
            Point3d p0 = _subd.Vertices[boundaryNeighbors[0]].Location;
            Point3d p1 = _subd.Vertices[boundaryNeighbors[1]].Location;

            Vector3d tangent = p1 - p0;
            if (tangent.Length < 1e-10)
                return Vector3d.ZAxis;

            var faceNormals = new List<Vector3d>();
            foreach (int fi in vertex.FaceIndices)
            {
                var faceVerts = _subd.Faces[fi].VertexIndices;
                if (faceVerts.Count >= 3)
                {
                    Vector3d v0 = _subd.Vertices[faceVerts[1]].Location - _subd.Vertices[faceVerts[0]].Location;
                    Vector3d v1 = _subd.Vertices[faceVerts[2]].Location - _subd.Vertices[faceVerts[0]].Location;
                    Vector3d fn = Vector3d.CrossProduct(v0, v1);
                    if (fn.Length > 1e-10)
                        faceNormals.Add(fn.Normalized);
                }
            }

            if (faceNormals.Count > 0)
            {
                Vector3d avgNormal = Vector3d.Zero;
                foreach (var fn in faceNormals)
                    avgNormal += fn;
                avgNormal = avgNormal.Normalized;

                Vector3d result = Vector3d.CrossProduct(tangent.Normalized, avgNormal);
                if (result.Length > 1e-10)
                    return result.Normalized;
            }

            return Vector3d.ZAxis;
        }
    }
}
