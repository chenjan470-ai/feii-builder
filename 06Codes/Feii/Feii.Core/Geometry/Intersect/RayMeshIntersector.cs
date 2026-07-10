using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Numerics;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 射线-网格求交算法
    /// 几何逻辑权威实现，位于Feii.Core.Geometry层
    /// GPU层通过GpuGeometryKernel委托调用此类
    /// 大规模网格使用FeiiParallel并行加速面片遍历
    /// </summary>
    public static class RayMeshIntersector
    {
        private const double EPSILON = 1e-10;

        /// <summary>
        /// 射线与网格求交
        /// 大规模网格（≥1000面片）使用FeiiParallel并行加速
        /// </summary>
        public static Result<(Point3d Point, double Parameter)[]> Intersect(Ray3d ray, Mesh mesh)
        {
            if (mesh == null || mesh.FaceCount == 0)
                return Result<(Point3d Point, double Parameter)[]>.Failure(
                    Error.Create(ErrorCodes.Geom.InvalidInput, "网格无效"));

            try
            {
                var origin = ray.Position;
                var direction = ray.Direction;
                var intersections = new List<(Point3d Point, double Parameter)>();

                if (mesh.FaceCount >= 1000)
                {
                    // 并行路径：使用FeiiParallel加速大规模面片遍历
                    var localLock = new object();
                    FeiiParallel.BlockStartEndWithLocal(
                        mesh.FaceCount,
                        () => new List<(Point3d Point, double Parameter)>(),
                        (start, end, localList) =>
                        {
                            for (int i = start; i < end; i++)
                            {
                                var face = mesh.Faces[i];
                                if (!face.IsTriangle) continue;

                                var v0 = mesh.Vertices[face[0]];
                                var v1 = mesh.Vertices[face[1]];
                                var v2 = mesh.Vertices[face[2]];

                                double t = MollerTrumboreIntersect(origin, direction, v0, v1, v2);
                                if (t > EPSILON)
                                {
                                    localList.Add((
                                        new Point3d(
                                            origin.X + t * direction.X,
                                            origin.Y + t * direction.Y,
                                            origin.Z + t * direction.Z),
                                        t));
                                }
                            }
                        },
                        localList =>
                        {
                            if (localList.Count > 0)
                            {
                                lock (localLock)
                                {
                                    intersections.AddRange(localList);
                                }
                            }
                        });
                }
                else
                {
                    // 串行路径：小规模网格直接遍历
                    for (int i = 0; i < mesh.FaceCount; i++)
                    {
                        var face = mesh.Faces[i];
                        if (!face.IsTriangle) continue;

                        var v0 = mesh.Vertices[face[0]];
                        var v1 = mesh.Vertices[face[1]];
                        var v2 = mesh.Vertices[face[2]];

                        double t = MollerTrumboreIntersect(origin, direction, v0, v1, v2);
                        if (t > EPSILON)
                        {
                            intersections.Add((
                                new Point3d(
                                    origin.X + t * direction.X,
                                    origin.Y + t * direction.Y,
                                    origin.Z + t * direction.Z),
                                t));
                        }
                    }
                }

                intersections.Sort((a, b) => a.Parameter.CompareTo(b.Parameter));
                return Result<(Point3d Point, double Parameter)[]>.Success(intersections.ToArray());
            }
            catch (Exception ex)
            {
                return Result<(Point3d Point, double Parameter)[]>.Failure(
                    Error.Create(ErrorCodes.Geom.ComputeFailed, $"射线-网格相交失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// Moller-Trumbore射线-三角形求交算法
        /// </summary>
        private static double MollerTrumboreIntersect(Point3d origin, Vector3d direction, Point3d v0, Point3d v1, Point3d v2)
        {
            var edge1 = new Vector3d(v1.X - v0.X, v1.Y - v0.Y, v1.Z - v0.Z);
            var edge2 = new Vector3d(v2.X - v0.X, v2.Y - v0.Y, v2.Z - v0.Z);

            var h = new Vector3d(
                direction.Y * edge2.Z - direction.Z * edge2.Y,
                direction.Z * edge2.X - direction.X * edge2.Z,
                direction.X * edge2.Y - direction.Y * edge2.X);

            double a = edge1.X * h.X + edge1.Y * h.Y + edge1.Z * h.Z;
            if (a > -EPSILON && a < EPSILON) return -1;

            double f = 1.0 / a;
            var s = new Vector3d(origin.X - v0.X, origin.Y - v0.Y, origin.Z - v0.Z);
            double u = f * (s.X * h.X + s.Y * h.Y + s.Z * h.Z);
            if (u < 0.0 || u > 1.0) return -1;

            var q = new Vector3d(
                s.Y * edge1.Z - s.Z * edge1.Y,
                s.Z * edge1.X - s.X * edge1.Z,
                s.X * edge1.Y - s.Y * edge1.X);

            double v = f * (direction.X * q.X + direction.Y * q.Y + direction.Z * q.Z);
            if (v < 0.0 || u + v > 1.0) return -1;

            double t = f * (edge2.X * q.X + edge2.Y * q.Y + edge2.Z * q.Z);
            return t > EPSILON ? t : -1;
        }
    }
}
