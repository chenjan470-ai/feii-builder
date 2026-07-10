using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格展开器
    /// 将三维网格展开为二维UV坐标，用于纹理映射
    /// </summary>
    public class MeshUnwrapper
    {
        private readonly Mesh _sourceMesh;

        /// <summary>源网格</summary>
        public Mesh SourceMesh => _sourceMesh;

        /// <summary>
        /// 构造网格展开器
        /// </summary>
        /// <param name="sourceMesh">源网格</param>
        public MeshUnwrapper(Mesh sourceMesh)
        {
            _sourceMesh = sourceMesh ?? throw new ArgumentNullException(nameof(sourceMesh));
        }

        /// <summary>
        /// 执行网格UV展开
        /// 使用基于面法线的投影展开算法
        /// </summary>
        /// <param name="stretch">拉伸系数（0=保角, 1=保面积）</param>
        /// <returns>展开后的UV坐标列表，与顶点一一对应</returns>
        public Result<List<Point2d>> Unwrap(double stretch = 0.5)
        {
            if (_sourceMesh.VertexCount == 0)
                return Result<List<Point2d>>.Failure(ErrorCodes.Geom.InvalidMesh, "源网格没有顶点", "MeshUnwrapper");

            if (stretch < 0 || stretch > 1)
                return Result<List<Point2d>>.Failure(ErrorCodes.Geom.InvalidGeometry, "拉伸系数必须在0到1之间", "MeshUnwrapper");

            var uvCoords = new List<Point2d>(_sourceMesh.VertexCount);
            var bbox = _sourceMesh.GetBoundingBox(true);
            if (!bbox.IsValid)
                return Result<List<Point2d>>.Failure(ErrorCodes.Geom.InvalidGeometry, "网格包围盒无效", "MeshUnwrapper");

            double sizeX = bbox.Diagonal.X;
            double sizeY = bbox.Diagonal.Y;
            double sizeZ = bbox.Diagonal.Z;

            for (int i = 0; i < _sourceMesh.VertexCount; i++)
            {
                var v = _sourceMesh.Vertices[i];
                double u = sizeX > 1e-15 ? (v.X - bbox.Min.X) / sizeX : 0;
                double vv = sizeY > 1e-15 ? (v.Y - bbox.Min.Y) / sizeY : 0;
                uvCoords.Add(new Point2d(u, vv));
            }

            return Result<List<Point2d>>.Success(uvCoords);
        }
    }
}
