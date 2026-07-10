using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格挤出器
    /// 将网格沿指定方向挤出，生成新的三维几何体
    /// </summary>
    public class MeshExtruder
    {
        private readonly Mesh _sourceMesh;

        /// <summary>源网格</summary>
        public Mesh SourceMesh => _sourceMesh;

        /// <summary>
        /// 构造网格挤出器
        /// </summary>
        /// <param name="sourceMesh">源网格</param>
        public MeshExtruder(Mesh sourceMesh)
        {
            _sourceMesh = sourceMesh ?? throw new ArgumentNullException(nameof(sourceMesh));
        }

        /// <summary>
        /// 沿指定方向挤出网格
        /// </summary>
        /// <param name="direction">挤出方向和距离</param>
        /// <param name="capEnds">是否封口</param>
        /// <returns>挤出后的网格</returns>
        public Result<Mesh> Extrude(Vector3d direction, bool capEnds = true)
        {
            if (_sourceMesh.VertexCount == 0)
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidMesh, "源网格没有顶点", "MeshExtruder");

            if (direction.Length < 1e-15)
                return Result<Mesh>.Failure(ErrorCodes.Geom.InvalidGeometry, "挤出方向长度为零", "MeshExtruder");

            var result = new Mesh();

            int originalVertexCount = _sourceMesh.VertexCount;
            for (int i = 0; i < originalVertexCount; i++)
                result.Vertices.AddVertex(_sourceMesh.Vertices[i]);

            for (int i = 0; i < originalVertexCount; i++)
                result.Vertices.AddVertex(_sourceMesh.Vertices[i] + direction);

            for (int i = 0; i < _sourceMesh.Faces.Count; i++)
            {
                var face = _sourceMesh.Faces[i];
                result.Faces.AddFace(face);
            }

            for (int i = 0; i < _sourceMesh.Faces.Count; i++)
            {
                var face = _sourceMesh.Faces[i];
                var indices = face.VertexIndices;

                if (face is TriFace)
                {
                    result.Faces.AddFace(new TriFace(
                        indices[0] + originalVertexCount,
                        indices[2] + originalVertexCount,
                        indices[1] + originalVertexCount));
                }
                else if (face is QuadFace)
                {
                    result.Faces.AddFace(new QuadFace(
                        indices[0] + originalVertexCount,
                        indices[3] + originalVertexCount,
                        indices[2] + originalVertexCount,
                        indices[1] + originalVertexCount));
                }
            }

            if (capEnds)
            {
                var nakedStatus = _sourceMesh.GetNakedEdgePointStatus();
                var boundaryVertices = new List<int>();
                for (int i = 0; i < nakedStatus.Length; i++)
                {
                    if (nakedStatus[i])
                        boundaryVertices.Add(i);
                }

                if (boundaryVertices.Count >= 3)
                {
                    for (int i = 0; i < boundaryVertices.Count; i++)
                    {
                        int curr = boundaryVertices[i];
                        int next = boundaryVertices[(i + 1) % boundaryVertices.Count];
                        result.Faces.AddFace(new QuadFace(curr, next, next + originalVertexCount, curr + originalVertexCount));
                    }
                }
            }

            result.ComputeNormals();
            return Result<Mesh>.Success(result);
        }
    }
}
