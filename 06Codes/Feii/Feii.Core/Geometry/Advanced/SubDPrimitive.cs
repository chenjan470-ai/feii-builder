using System;
using Feii.Core.Geometry.SubDs;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// SubD基本体创建
    /// 对标 Rhino.Geometry.SubD.CreateBox/Sphere/Cylinder 等方法
    /// 提供创建常见SubD基本体的功能
    /// </summary>
    public static class SubDPrimitive
    {
        /// <summary>
        /// 创建SubD立方体
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="size">尺寸</param>
        /// <returns>SubD立方体</returns>
        public static Result<SubD> CreateBox(Point3d center, double size)
        {
            if (size <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "尺寸必须大于0");

            var subd = new SubD();
            double halfSize = size / 2;

            // 创建8个顶点
            var v0 = subd.AddVertex(new Point3d(center.X - halfSize, center.Y - halfSize, center.Z - halfSize));
            var v1 = subd.AddVertex(new Point3d(center.X + halfSize, center.Y - halfSize, center.Z - halfSize));
            var v2 = subd.AddVertex(new Point3d(center.X + halfSize, center.Y + halfSize, center.Z - halfSize));
            var v3 = subd.AddVertex(new Point3d(center.X - halfSize, center.Y + halfSize, center.Z - halfSize));
            var v4 = subd.AddVertex(new Point3d(center.X - halfSize, center.Y - halfSize, center.Z + halfSize));
            var v5 = subd.AddVertex(new Point3d(center.X + halfSize, center.Y - halfSize, center.Z + halfSize));
            var v6 = subd.AddVertex(new Point3d(center.X + halfSize, center.Y + halfSize, center.Z + halfSize));
            var v7 = subd.AddVertex(new Point3d(center.X - halfSize, center.Y + halfSize, center.Z + halfSize));

            // 创建12条边
            // 底面边
            var e0 = subd.AddEdge(v0.VertexIndex, v1.VertexIndex);
            var e1 = subd.AddEdge(v1.VertexIndex, v2.VertexIndex);
            var e2 = subd.AddEdge(v2.VertexIndex, v3.VertexIndex);
            var e3 = subd.AddEdge(v3.VertexIndex, v0.VertexIndex);
            // 顶面边
            var e4 = subd.AddEdge(v4.VertexIndex, v5.VertexIndex);
            var e5 = subd.AddEdge(v5.VertexIndex, v6.VertexIndex);
            var e6 = subd.AddEdge(v6.VertexIndex, v7.VertexIndex);
            var e7 = subd.AddEdge(v7.VertexIndex, v4.VertexIndex);
            // 垂直边
            var e8 = subd.AddEdge(v0.VertexIndex, v4.VertexIndex);
            var e9 = subd.AddEdge(v1.VertexIndex, v5.VertexIndex);
            var e10 = subd.AddEdge(v2.VertexIndex, v6.VertexIndex);
            var e11 = subd.AddEdge(v3.VertexIndex, v7.VertexIndex);

            // 创建6个面
            // 底面
            subd.AddFace(new[] { e0.EdgeIndex, e1.EdgeIndex, e2.EdgeIndex, e3.EdgeIndex });
            // 顶面
            subd.AddFace(new[] { e4.EdgeIndex, e5.EdgeIndex, e6.EdgeIndex, e7.EdgeIndex });
            // 前面
            subd.AddFace(new[] { e0.EdgeIndex, e9.EdgeIndex, e4.EdgeIndex, e8.EdgeIndex });
            // 后面
            subd.AddFace(new[] { e2.EdgeIndex, e10.EdgeIndex, e6.EdgeIndex, e11.EdgeIndex });
            // 左面
            subd.AddFace(new[] { e3.EdgeIndex, e11.EdgeIndex, e7.EdgeIndex, e8.EdgeIndex });
            // 右面
            subd.AddFace(new[] { e1.EdgeIndex, e10.EdgeIndex, e5.EdgeIndex, e9.EdgeIndex });

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 创建SubD平面（四边形面）
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="width">宽度</param>
        /// <param name="height">高度</param>
        /// <returns>SubD平面</returns>
        public static Result<SubD> CreatePlane(Point3d center, double width, double height)
        {
            if (width <= 0 || height <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "宽度和高度必须大于0");

            var subd = new SubD();
            double halfWidth = width / 2;
            double halfHeight = height / 2;

            // 创建4个顶点
            var v0 = subd.AddVertex(new Point3d(center.X - halfWidth, center.Y - halfHeight, center.Z));
            var v1 = subd.AddVertex(new Point3d(center.X + halfWidth, center.Y - halfHeight, center.Z));
            var v2 = subd.AddVertex(new Point3d(center.X + halfWidth, center.Y + halfHeight, center.Z));
            var v3 = subd.AddVertex(new Point3d(center.X - halfWidth, center.Y + halfHeight, center.Z));

            // 创建4条边
            var e0 = subd.AddEdge(v0.VertexIndex, v1.VertexIndex);
            var e1 = subd.AddEdge(v1.VertexIndex, v2.VertexIndex);
            var e2 = subd.AddEdge(v2.VertexIndex, v3.VertexIndex);
            var e3 = subd.AddEdge(v3.VertexIndex, v0.VertexIndex);

            // 创建1个面
            subd.AddFace(new[] { e0.EdgeIndex, e1.EdgeIndex, e2.EdgeIndex, e3.EdgeIndex });

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 创建SubD圆柱体
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="radius">半径</param>
        /// <param name="height">高度</param>
        /// <param name="segments">分段数</param>
        /// <returns>SubD圆柱体</returns>
        public static Result<SubD> CreateCylinder(Point3d center, double radius, double height, int segments = 8)
        {
            if (radius <= 0 || height <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "半径和高度必须大于0");
            if (segments < 3)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "分段数必须至少为3");

            var subd = new SubD();
            double halfHeight = height / 2;

            // 创建底部顶点
            var bottomVertices = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                double angle = 2 * Math.PI * i / segments;
                double x = center.X + radius * Math.Cos(angle);
                double y = center.Y + radius * Math.Sin(angle);
                double z = center.Z - halfHeight;
                bottomVertices[i] = subd.AddVertex(new Point3d(x, y, z)).VertexIndex;
            }

            // 创建顶部顶点
            var topVertices = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                double angle = 2 * Math.PI * i / segments;
                double x = center.X + radius * Math.Cos(angle);
                double y = center.Y + radius * Math.Sin(angle);
                double z = center.Z + halfHeight;
                topVertices[i] = subd.AddVertex(new Point3d(x, y, z)).VertexIndex;
            }

            // 创建底部中心顶点
            var bottomCenter = subd.AddVertex(new Point3d(center.X, center.Y, center.Z - halfHeight)).VertexIndex;

            // 创建顶部中心顶点
            var topCenter = subd.AddVertex(new Point3d(center.X, center.Y, center.Z + halfHeight)).VertexIndex;

            // 创建底部边和面
            var bottomEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                bottomEdges[i] = subd.AddEdge(bottomVertices[i], bottomVertices[next]).EdgeIndex;
            }

            // 创建顶部边和面
            var topEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                topEdges[i] = subd.AddEdge(topVertices[i], topVertices[next]).EdgeIndex;
            }

            // 创建侧面边
            var sideEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                sideEdges[i] = subd.AddEdge(bottomVertices[i], topVertices[i]).EdgeIndex;
            }

            // 创建底部中心边
            var bottomCenterEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                bottomCenterEdges[i] = subd.AddEdge(bottomCenter, bottomVertices[i]).EdgeIndex;
            }

            // 创建顶部中心边
            var topCenterEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                topCenterEdges[i] = subd.AddEdge(topCenter, topVertices[i]).EdgeIndex;
            }

            // 创建侧面面
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                subd.AddFace(new[] { bottomEdges[i], sideEdges[next], topEdges[i], sideEdges[i] });
            }

            // 创建底部面（扇形）
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                subd.AddFace(new[] { bottomCenterEdges[i], bottomEdges[i], bottomCenterEdges[next] });
            }

            // 创建顶部面（扇形）
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                subd.AddFace(new[] { topCenterEdges[i], topEdges[i], topCenterEdges[next] });
            }

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 创建SubD球体（近似）
        /// 使用立方体细分方式创建
        /// </summary>
        /// <param name="center">中心点</param>
        /// <param name="radius">半径</param>
        /// <returns>SubD球体</returns>
        public static Result<SubD> CreateSphere(Point3d center, double radius)
        {
            if (radius <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "半径必须大于0");

            // 创建立方体，然后顶点投影到球面
            var boxResult = CreateBox(center, radius * 2);
            if (boxResult.IsFailed)
                return boxResult;

            var subd = boxResult.Value!;

            // 将所有顶点投影到球面
            for (int i = 0; i < subd.Vertices.Count; i++)
            {
                var vertex = subd.Vertices[i];
                var direction = vertex.Location - center;
                if (direction.Length > 0)
                {
                    var normalized = direction.Normalized;
                    vertex.Location = center + normalized * radius;
                }
            }

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 创建SubD圆锥体
        /// <para>对标 Rhino.Geometry.SubD.CreateCone</para>
        /// </summary>
        /// <param name="baseCenter">底面中心</param>
        /// <param name="baseRadius">底面半径</param>
        /// <param name="height">高度</param>
        /// <param name="segments">底面分段数（默认8）</param>
        /// <returns>SubD圆锥体</returns>
        public static Result<SubD> CreateCone(Point3d baseCenter, double baseRadius, double height, int segments = 8)
        {
            if (baseRadius <= 0 || height <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "底面半径和高度必须大于0");
            if (segments < 3)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "分段数必须至少为3");

            var subd = new SubD();

            // 创建底面顶点
            var bottomVertices = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                double angle = 2 * Math.PI * i / segments;
                double x = baseCenter.X + baseRadius * Math.Cos(angle);
                double y = baseCenter.Y + baseRadius * Math.Sin(angle);
                double z = baseCenter.Z;
                bottomVertices[i] = subd.AddVertex(new Point3d(x, y, z)).VertexIndex;
            }

            // 创建底面中心顶点
            var bottomCenter = subd.AddVertex(new Point3d(baseCenter.X, baseCenter.Y, baseCenter.Z)).VertexIndex;

            // 创建锥顶顶点
            var apex = subd.AddVertex(new Point3d(baseCenter.X, baseCenter.Y, baseCenter.Z + height)).VertexIndex;

            // 创建底面边
            var bottomEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                bottomEdges[i] = subd.AddEdge(bottomVertices[i], bottomVertices[next]).EdgeIndex;
            }

            // 创建底面中心边
            var bottomCenterEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                bottomCenterEdges[i] = subd.AddEdge(bottomCenter, bottomVertices[i]).EdgeIndex;
            }

            // 创建侧面边（底面顶点到锥顶）
            var sideEdges = new int[segments];
            for (int i = 0; i < segments; i++)
            {
                sideEdges[i] = subd.AddEdge(bottomVertices[i], apex).EdgeIndex;
            }

            // 创建底面面（扇形）
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                subd.AddFace(new[] { bottomCenterEdges[i], bottomEdges[i], bottomCenterEdges[next] });
            }

            // 创建侧面面（三角形）
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                subd.AddFace(new[] { bottomEdges[i], sideEdges[next], sideEdges[i] });
            }

            return Result<SubD>.Success(subd);
        }

        /// <summary>
        /// 创建SubD圆环体
        /// <para>对标 Rhino.Geometry.SubD.CreateTorus</para>
        /// </summary>
        /// <param name="center">圆环中心</param>
        /// <param name="majorRadius">主半径（圆环中心到管中心）</param>
        /// <param name="minorRadius">次半径（管半径）</param>
        /// <param name="majorSegments">主方向分段数（默认8）</param>
        /// <param name="minorSegments">次方向分段数（默认6）</param>
        /// <returns>SubD圆环体</returns>
        public static Result<SubD> CreateTorus(Point3d center, double majorRadius, double minorRadius,
            int majorSegments = 8, int minorSegments = 6)
        {
            if (majorRadius <= 0 || minorRadius <= 0)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "主半径和次半径必须大于0");
            if (majorSegments < 3 || minorSegments < 3)
                return Result<SubD>.Failure(ErrorCodes.Geom.InvalidGeometry, "分段数必须至少为3");

            var subd = new SubD();

            // 创建顶点网格：majorSegments × minorSegments
            var vertices = new int[majorSegments, minorSegments];
            for (int i = 0; i < majorSegments; i++)
            {
                double majorAngle = 2 * Math.PI * i / majorSegments;
                double cx = center.X + majorRadius * Math.Cos(majorAngle);
                double cy = center.Y + majorRadius * Math.Sin(majorAngle);

                for (int j = 0; j < minorSegments; j++)
                {
                    double minorAngle = 2 * Math.PI * j / minorSegments;
                    double x = cx + minorRadius * Math.Cos(minorAngle) * Math.Cos(majorAngle);
                    double y = cy + minorRadius * Math.Cos(minorAngle) * Math.Sin(majorAngle);
                    double z = center.Z + minorRadius * Math.Sin(minorAngle);
                    vertices[i, j] = subd.AddVertex(new Point3d(x, y, z)).VertexIndex;
                }
            }

            // 创建边和面
            var horizontalEdges = new int[majorSegments, minorSegments];
            var verticalEdges = new int[majorSegments, minorSegments];

            // 创建水平边（沿主方向）
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int nextI = (i + 1) % majorSegments;
                    horizontalEdges[i, j] = subd.AddEdge(vertices[i, j], vertices[nextI, j]).EdgeIndex;
                }
            }

            // 创建垂直边（沿次方向）
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int nextJ = (j + 1) % minorSegments;
                    verticalEdges[i, j] = subd.AddEdge(vertices[i, j], vertices[i, nextJ]).EdgeIndex;
                }
            }

            // 创建四边形面
            for (int i = 0; i < majorSegments; i++)
            {
                int nextI = (i + 1) % majorSegments;
                for (int j = 0; j < minorSegments; j++)
                {
                    int nextJ = (j + 1) % minorSegments;
                    subd.AddFace(new[]
                    {
                        horizontalEdges[i, j],
                        verticalEdges[nextI, j],
                        horizontalEdges[i, nextJ],
                        verticalEdges[i, j]
                    });
                }
            }

            return Result<SubD>.Success(subd);
        }
    }
}