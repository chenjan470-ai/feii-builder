using Feii.Core.Geometry.Meshes;

namespace Feii.Core.Geometry.Collections
{
    /// <summary>
    /// 网格面法线列表
    /// 对标 Rhino.Geometry.Collections.MeshFaceNormalList
    /// 管理网格面法线的集合，法线数量应与面数量一致
    /// </summary>
    public class MeshFaceNormalList
    {
        private readonly List<Vector3d> _normals = [];

        /// <summary>法线数量</summary>
        public int Count => _normals.Count;

        /// <summary>
        /// 索引访问面法线
        /// </summary>
        /// <param name="index">面法线索引</param>
        public Vector3d this[int index] => _normals[index];

        /// <summary>
        /// 添加面法线
        /// </summary>
        /// <param name="normal">法线向量</param>
        public void Add(Vector3d normal) => _normals.Add(normal);

        /// <summary>
        /// 根据网格面计算面法线
        /// 遍历每个面，通过顶点叉积计算面法线并归一化
        /// </summary>
        /// <param name="mesh">所属网格</param>
        public void ComputeNormals(Mesh mesh)
        {
            ArgumentNullException.ThrowIfNull(mesh);
            _normals.Clear();
            var vertices = mesh.Vertices;
            var faces = mesh.Faces;

            for (int i = 0; i < faces.Count; i++)
            {
                var face = faces[i];
                var indices = face.VertexIndices;
                if (indices.Count < 3)
                {
                    _normals.Add(Vector3d.ZAxis);
                    continue;
                }

                int a = indices[0], b = indices[1], c = indices[2];
                if (a < 0 || b < 0 || c < 0 || a >= vertices.Count || b >= vertices.Count || c >= vertices.Count)
                {
                    _normals.Add(Vector3d.ZAxis);
                    continue;
                }

                var v0 = vertices[a];
                var v1 = vertices[b];
                var v2 = vertices[c];
                var normal = Vector3d.CrossProduct(v1 - v0, v2 - v0);
                if (normal.Length > 1e-10)
                    normal.Unitize();
                else
                    normal = Vector3d.ZAxis;
                _normals.Add(normal);
            }
        }

        /// <summary>清除所有面法线</summary>
        public void Clear() => _normals.Clear();
    }
}
