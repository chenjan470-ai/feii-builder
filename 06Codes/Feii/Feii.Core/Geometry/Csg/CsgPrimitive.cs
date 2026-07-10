using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry;
using Feii.Shared.Config;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Csg
{
    /// <summary>
    /// CSG基本体工厂
    /// 对标 OpenSCAD 的基本体创建功能
    /// 提供创建Box、Sphere、Cylinder等基本几何体的方法
    /// </summary>
    public static class CsgPrimitive
    {
        /// <summary>
        /// 创建立方体（Box）
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="width">宽度（X方向）</param>
        /// <param name="height">高度（Y方向）</param>
        /// <param name="depth">深度（Z方向）</param>
        /// <param name="center">是否以中心为原点（默认false，以底面中心为原点）</param>
        /// <returns>立方体CSG叶子节点</returns>
        public static CsgLeaf CreateBox(IPrecisionContext precision, double width, double height, double depth, bool center = false)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (width <= 0 || height <= 0 || depth <= 0)
                return CsgNode.CreateEmptySet();

            var brep = CreateBoxBrep(width, height, depth, center);
            return new CsgLeaf(brep, $"box({width},{height},{depth})");
        }

        /// <summary>
        /// 创建球体（Sphere）
        /// </summary>
        /// <param name="precision">精度上下文，用于根据行业领域确定默认分段数</param>
        /// <param name="radius">半径</param>
        /// <param name="segments">经度分段数（默认0=按行业默认值）</param>
        /// <returns>球体CSG叶子节点</returns>
        public static CsgLeaf CreateSphere(IPrecisionContext precision, double radius, int segments = 0)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0)
                return CsgNode.CreateEmptySet();

            // segments<=0 时使用行业默认分段数
            if (segments <= 0)
                segments = IndustrySegmentDefaults.GetSphereSegments(precision.Industry);

            if (segments < 8)
                segments = 8;

            var brep = CreateSphereBrep(radius, segments);
            return new CsgLeaf(brep, $"sphere(r={radius})");
        }

        /// <summary>
        /// 创建二十面体球（Icosphere）
        /// <para>对标 Blender Ico Sphere 和 Godot Icosphere。</para>
        /// <para>从正二十面体开始，通过细分每个三角面为4个子三角面并投影到球面，获得均匀分布的三角网格。</para>
        /// <para>无极点问题，三角形分布均匀，适合渲染和物理模拟。</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="radius">球体半径</param>
        /// <param name="subdivisions">细分次数（0=正二十面体20面，1=80面，2=320面，3=1280面；默认2）</param>
        /// <returns>二十面体球CSG叶子节点</returns>
        /// <exception cref="ArgumentNullException">precision 为 null</exception>
        public static CsgLeaf CreateIcosphere(IPrecisionContext precision, double radius, int subdivisions = 2)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0)
                return CsgNode.CreateEmptySet();

            if (subdivisions < 0)
                subdivisions = 0;
            if (subdivisions > 5)
                subdivisions = 5;

            var brep = CreateIcosphereBrep(radius, subdivisions);
            return new CsgLeaf(brep, $"icosphere(r={radius},sub={subdivisions})");
        }

        /// <summary>
        /// 创建立方体球（CubeSphere）
        /// <para>对标 Unity CubeSphere 和 Blender Cube projection。</para>
        /// <para>从细分立方体出发，将每个顶点投影到球面，获得无极点的均匀网格。</para>
        /// <para>六面拓扑适合纹理映射和六面体网格有限元分析。</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="radius">球体半径</param>
        /// <param name="subdivisions">每面细分次数（每面产生 subdivisions×subdivisions 个四边形；默认16）</param>
        /// <returns>立方体球CSG叶子节点</returns>
        /// <exception cref="ArgumentNullException">precision 为 null</exception>
        public static CsgLeaf CreateCubeSphere(IPrecisionContext precision, double radius, int subdivisions = 16)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0)
                return CsgNode.CreateEmptySet();

            if (subdivisions < 4)
                subdivisions = 4;
            if (subdivisions > 64)
                subdivisions = 64;

            var brep = CreateCubeSphereBrep(radius, subdivisions);
            return new CsgLeaf(brep, $"cubesphere(r={radius},sub={subdivisions})");
        }

        /// <summary>
        /// 创建圆柱体（Cylinder）
        /// </summary>
        /// <param name="precision">精度上下文，用于根据行业领域确定默认分段数</param>
        /// <param name="radius">半径</param>
        /// <param name="height">高度</param>
        /// <param name="segments">分段数（默认0=按行业默认值）</param>
        /// <param name="center">是否以中心为原点（默认false）</param>
        /// <returns>圆柱体CSG叶子节点</returns>
        public static CsgLeaf CreateCylinder(IPrecisionContext precision, double radius, double height, int segments = 0, bool center = false)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0 || height <= 0)
                return CsgNode.CreateEmptySet();

            // segments<=0 时使用行业默认分段数
            if (segments <= 0)
                segments = IndustrySegmentDefaults.GetCylinderSegments(precision.Industry);

            if (segments < 8)
                segments = 8;

            var brep = CreateCylinderBrep(radius, height, segments, center);
            return new CsgLeaf(brep, $"cylinder(r={radius},h={height})");
        }

        /// <summary>
        /// 创建圆锥体（Cone）
        /// </summary>
        /// <param name="precision">精度上下文，用于根据行业领域确定默认分段数</param>
        /// <param name="radius1">底部半径</param>
        /// <param name="radius2">顶部半径（默认0）</param>
        /// <param name="height">高度</param>
        /// <param name="segments">分段数（默认0=按行业默认值）</param>
        /// <param name="center">是否以中心为原点（默认false）</param>
        /// <returns>圆锥体CSG叶子节点</returns>
        public static CsgLeaf CreateCone(IPrecisionContext precision, double radius1, double radius2, double height, int segments = 0, bool center = false)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius1 <= 0 || height <= 0)
                return CsgNode.CreateEmptySet();

            // segments<=0 时使用行业默认分段数
            if (segments <= 0)
                segments = IndustrySegmentDefaults.GetConeSegments(precision.Industry);

            if (segments < 8)
                segments = 8;

            var brep = CreateConeBrep(radius1, radius2, height, segments, center);
            return new CsgLeaf(brep, $"cone(r1={radius1},r2={radius2},h={height})");
        }

        /// <summary>
        /// 创建圆环体（Torus）
        /// <para>对标 OpenSCAD rotate_extrude 和 Three.js TorusGeometry。</para>
        /// <para>使用UV参数化网格创建，majorSegments为绕主轴分段数，minorSegments为管截面分段数。</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于根据行业领域确定默认分段数</param>
        /// <param name="majorRadius">主半径（圆环中心轴到管截面中心的距离）</param>
        /// <param name="minorRadius">次半径（管截面半径）</param>
        /// <param name="majorSegments">主圆方向分段数（默认0=按行业默认值）</param>
        /// <param name="minorSegments">管截面方向分段数（默认0=按行业默认值）</param>
        /// <returns>圆环体CSG叶子节点</returns>
        /// <exception cref="ArgumentNullException">precision 为 null</exception>
        public static CsgLeaf CreateTorus(IPrecisionContext precision, double majorRadius, double minorRadius, int majorSegments = 0, int minorSegments = 0)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (majorRadius <= 0 || minorRadius <= 0)
                return CsgNode.CreateEmptySet();
            if (minorRadius >= majorRadius)
                return CsgNode.CreateEmptySet();

            // majorSegments/minorSegments<=0 时使用行业默认分段数
            if (majorSegments <= 0 || minorSegments <= 0)
            {
                var (defMajor, defMinor) = IndustrySegmentDefaults.GetTorusSegments(precision.Industry);
                if (majorSegments <= 0) majorSegments = defMajor;
                if (minorSegments <= 0) minorSegments = defMinor;
            }

            if (majorSegments < 8)
                majorSegments = 8;
            if (minorSegments < 6)
                minorSegments = 6;

            var brep = CreateTorusBrep(majorRadius, minorRadius, majorSegments, minorSegments);
            return new CsgLeaf(brep, $"torus(R={majorRadius},r={minorRadius})");
        }

        /// <summary>
        /// 创建立方体Brep
        /// </summary>
        private static Brep CreateBoxBrep(double width, double height, double depth, bool center)
        {
            var brep = new Brep();

            // 计算顶点位置
            var minX = center ? -width / 2 : 0;
            var maxX = center ? width / 2 : width;
            var minY = center ? -height / 2 : 0;
            var maxY = center ? height / 2 : height;
            var minZ = center ? -depth / 2 : 0;
            var maxZ = center ? depth / 2 : depth;

            // 创建8个顶点
            var vertices = new[]
            {
                brep.AddVertex(new Point3d(minX, minY, minZ)),
                brep.AddVertex(new Point3d(maxX, minY, minZ)),
                brep.AddVertex(new Point3d(maxX, maxY, minZ)),
                brep.AddVertex(new Point3d(minX, maxY, minZ)),
                brep.AddVertex(new Point3d(minX, minY, maxZ)),
                brep.AddVertex(new Point3d(maxX, minY, maxZ)),
                brep.AddVertex(new Point3d(maxX, maxY, maxZ)),
                brep.AddVertex(new Point3d(minX, maxY, maxZ))
            };

            // 创建6个面（使用四边形）
            CreateQuadFace(brep, vertices[0], vertices[1], vertices[2], vertices[3]); // 底面
            CreateQuadFace(brep, vertices[4], vertices[5], vertices[6], vertices[7]); // 顶面
            CreateQuadFace(brep, vertices[0], vertices[1], vertices[5], vertices[4]); // 前面
            CreateQuadFace(brep, vertices[2], vertices[3], vertices[7], vertices[6]); // 后面
            CreateQuadFace(brep, vertices[0], vertices[3], vertices[7], vertices[4]); // 左面
            CreateQuadFace(brep, vertices[1], vertices[2], vertices[6], vertices[5]); // 右面

            return brep;
        }

        /// <summary>
        /// 创建球体Brep（使用UV参数化）
        /// </summary>
        private static Brep CreateSphereBrep(double radius, int segments)
        {
            var brep = new Brep();

            // 创建UV网格顶点
            var vertices = new List<BrepVertex>();
            for (int i = 0; i <= segments; i++)
            {
                var u = i * Math.PI / segments; // 纬度（0到π）
                for (int j = 0; j <= segments; j++)
                {
                    var v = j * 2 * Math.PI / segments; // 经度（0到2π）

                    var x = radius * Math.Sin(u) * Math.Cos(v);
                    var y = radius * Math.Sin(u) * Math.Sin(v);
                    var z = radius * Math.Cos(u);

                    vertices.Add(brep.AddVertex(new Point3d(x, y, z)));
                }
            }

            // 创建四边形面片
            for (int i = 0; i < segments; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    var v0 = vertices[i * (segments + 1) + j];
                    var v1 = vertices[i * (segments + 1) + j + 1];
                    var v2 = vertices[(i + 1) * (segments + 1) + j + 1];
                    var v3 = vertices[(i + 1) * (segments + 1) + j];

                    CreateQuadFace(brep, v0, v1, v2, v3);
                }
            }

            return brep;
        }

        /// <summary>
        /// 创建二十面体球Brep
        /// <para>算法：从正二十面体出发，递归细分每个三角面为4个子三角面，新顶点投影到球面。</para>
        /// <para>使用边中点缓存避免重复顶点，保证拓扑一致。</para>
        /// </summary>
        private static Brep CreateIcosphereBrep(double radius, int subdivisions)
        {
            var brep = new Brep();

            // 正二十面体的12个顶点（使用黄金比例φ）
            double phi = (1.0 + Math.Sqrt(5.0)) / 2.0;
            double norm = Math.Sqrt(1.0 + phi * phi);
            double scale = radius / norm;

            var vertexList = new List<Point3d>
            {
                new(-1 * scale, phi * scale, 0),
                new(1 * scale, phi * scale, 0),
                new(-1 * scale, -phi * scale, 0),
                new(1 * scale, -phi * scale, 0),
                new(0, -1 * scale, phi * scale),
                new(0, 1 * scale, phi * scale),
                new(0, -1 * scale, -phi * scale),
                new(0, 1 * scale, -phi * scale),
                new(phi * scale, 0, -1 * scale),
                new(phi * scale, 0, 1 * scale),
                new(-phi * scale, 0, -1 * scale),
                new(-phi * scale, 0, 1 * scale)
            };

            // 正二十面体的20个三角面（顶点索引）
            var faces = new List<(int, int, int)>
            {
                (0, 11, 5), (0, 5, 1), (0, 1, 7), (0, 7, 10), (0, 10, 11),
                (1, 5, 9), (5, 11, 4), (11, 10, 2), (10, 7, 6), (7, 1, 8),
                (3, 9, 4), (3, 4, 2), (3, 2, 6), (3, 6, 8), (3, 8, 9),
                (4, 9, 5), (2, 4, 11), (6, 2, 10), (8, 6, 7), (9, 8, 1)
            };

            // 递归细分
            for (int sub = 0; sub < subdivisions; sub++)
            {
                var newFaces = new List<(int, int, int)>();
                var midpointCache = new Dictionary<(int, int), int>();

                foreach (var face in faces)
                {
                    int a = face.Item1, b = face.Item2, c = face.Item3;
                    int ab = GetMidpoint(vertexList, midpointCache, a, b, radius);
                    int bc = GetMidpoint(vertexList, midpointCache, b, c, radius);
                    int ca = GetMidpoint(vertexList, midpointCache, c, a, radius);

                    newFaces.Add((a, ab, ca));
                    newFaces.Add((b, bc, ab));
                    newFaces.Add((c, ca, bc));
                    newFaces.Add((ab, bc, ca));
                }
                faces = newFaces;
            }

            // 创建Brep三角面
            var brepVertices = new List<BrepVertex>();
            foreach (var pt in vertexList)
                brepVertices.Add(brep.AddVertex(pt));

            foreach (var face in faces)
                CreateTriFace(brep, brepVertices[face.Item1], brepVertices[face.Item2], brepVertices[face.Item3]);

            return brep;
        }

        /// <summary>
        /// 获取边中点索引（带缓存），并将中点投影到球面
        /// </summary>
        private static int GetMidpoint(List<Point3d> vertices, Dictionary<(int, int), int> cache, int a, int b, double radius)
        {
            var key = a < b ? (a, b) : (b, a);
            if (cache.TryGetValue(key, out int cached))
                return cached;

            var pa = vertices[a];
            var pb = vertices[b];
            var mid = new Point3d((pa.X + pb.X) * 0.5, (pa.Y + pb.Y) * 0.5, (pa.Z + pb.Z) * 0.5);

            // 投影到球面
            double len = Math.Sqrt(mid.X * mid.X + mid.Y * mid.Y + mid.Z * mid.Z);
            if (len > 0)
                mid = new Point3d(mid.X * radius / len, mid.Y * radius / len, mid.Z * radius / len);

            int index = vertices.Count;
            vertices.Add(mid);
            cache[key] = index;
            return index;
        }

        /// <summary>
        /// 创建立方体球Brep
        /// <para>算法：创建6面细分立方体，将每个顶点归一化投影到球面。</para>
        /// <para>六面拓扑保留，适合纹理映射和六面体网格。</para>
        /// </summary>
        private static Brep CreateCubeSphereBrep(double radius, int subdivisions)
        {
            var brep = new Brep();

            // 6个面的方向定义：每个面由法向量和两个切向量组成
            // 面定义：(origin, uDir, vDir, normal)
            var faceDefs = new (Vector3d origin, Vector3d uDir, Vector3d vDir)[]
            {
                (new Vector3d(-1, -1, 1), new Vector3d(2, 0, 0), new Vector3d(0, 2, 0)),    // +Z 面
                (new Vector3d(1, -1, -1), new Vector3d(-2, 0, 0), new Vector3d(0, 2, 0)),   // -Z 面
                (new Vector3d(-1, 1, 1), new Vector3d(2, 0, 0), new Vector3d(0, 0, -2)),    // +Y 面
                (new Vector3d(-1, -1, -1), new Vector3d(2, 0, 0), new Vector3d(0, 0, 2)),   // -Y 面
                (new Vector3d(1, -1, 1), new Vector3d(0, 2, 0), new Vector3d(0, 0, -2)),    // +X 面
                (new Vector3d(-1, -1, -1), new Vector3d(0, 2, 0), new Vector3d(0, 0, 2))    // -X 面
            };

            foreach (var (origin, uDir, vDir) in faceDefs)
            {
                // 为当前面创建 (subdivisions+1)×(subdivisions+1) 顶点网格
                var faceVertices = new BrepVertex[subdivisions + 1, subdivisions + 1];

                for (int i = 0; i <= subdivisions; i++)
                {
                    double u = (double)i / subdivisions;
                    for (int j = 0; j <= subdivisions; j++)
                    {
                        double v = (double)j / subdivisions;

                        // 立方体表面坐标
                        double px = origin.X + uDir.X * u + vDir.X * v;
                        double py = origin.Y + uDir.Y * u + vDir.Y * v;
                        double pz = origin.Z + uDir.Z * u + vDir.Z * v;

                        // 投影到球面
                        double len = Math.Sqrt(px * px + py * py + pz * pz);
                        double sx = px * radius / len;
                        double sy = py * radius / len;
                        double sz = pz * radius / len;

                        faceVertices[i, j] = brep.AddVertex(new Point3d(sx, sy, sz));
                    }
                }

                // 创建四边形面片
                for (int i = 0; i < subdivisions; i++)
                {
                    for (int j = 0; j < subdivisions; j++)
                    {
                        CreateQuadFace(brep,
                            faceVertices[i, j],
                            faceVertices[i + 1, j],
                            faceVertices[i + 1, j + 1],
                            faceVertices[i, j + 1]);
                    }
                }
            }

            return brep;
        }

        /// <summary>
        /// 创建圆柱体Brep
        /// </summary>
        private static Brep CreateCylinderBrep(double radius, double height, int segments, bool center)
        {
            var brep = new Brep();

            var minZ = center ? -height / 2 : 0;
            var maxZ = center ? height / 2 : height;

            // 创建底部和顶部圆周顶点
            var bottomVertices = new List<BrepVertex>();
            var topVertices = new List<BrepVertex>();

            for (int i = 0; i < segments; i++)
            {
                var angle = i * 2 * Math.PI / segments;
                var x = radius * Math.Cos(angle);
                var y = radius * Math.Sin(angle);

                bottomVertices.Add(brep.AddVertex(new Point3d(x, y, minZ)));
                topVertices.Add(brep.AddVertex(new Point3d(x, y, maxZ)));
            }

            // 创建底部中心顶点
            var bottomCenter = brep.AddVertex(new Point3d(0, 0, minZ));
            // 创建顶部中心顶点
            var topCenter = brep.AddVertex(new Point3d(0, 0, maxZ));

            // 创建底部面（三角形扇形）
            for (int i = 0; i < segments; i++)
            {
                var v0 = bottomCenter;
                var v1 = bottomVertices[i];
                var v2 = bottomVertices[(i + 1) % segments];
                CreateTriFace(brep, v0, v1, v2);
            }

            // 创建顶部面（三角形扇形）
            for (int i = 0; i < segments; i++)
            {
                var v0 = topCenter;
                var v1 = topVertices[(i + 1) % segments];
                var v2 = topVertices[i];
                CreateTriFace(brep, v0, v1, v2);
            }

            // 创建侧面（四边形）
            for (int i = 0; i < segments; i++)
            {
                var v0 = bottomVertices[i];
                var v1 = bottomVertices[(i + 1) % segments];
                var v2 = topVertices[(i + 1) % segments];
                var v3 = topVertices[i];
                CreateQuadFace(brep, v0, v1, v2, v3);
            }

            return brep;
        }

        /// <summary>
        /// 创建圆锥体Brep
        /// </summary>
        private static Brep CreateConeBrep(double radius1, double radius2, double height, int segments, bool center)
        {
            var brep = new Brep();

            var minZ = center ? -height / 2 : 0;
            var maxZ = center ? height / 2 : height;

            // 创建底部圆周顶点
            var bottomVertices = new List<BrepVertex>();
            for (int i = 0; i < segments; i++)
            {
                var angle = i * 2 * Math.PI / segments;
                var x = radius1 * Math.Cos(angle);
                var y = radius1 * Math.Sin(angle);
                bottomVertices.Add(brep.AddVertex(new Point3d(x, y, minZ)));
            }

            // 创建底部中心顶点
            var bottomCenter = brep.AddVertex(new Point3d(0, 0, minZ));

            // 创建顶部顶点（如果radius2 > 0，创建圆周；否则创建单点）
            List<BrepVertex> topVertices;
            BrepVertex? topCenter = null;

            if (radius2 > 0)
            {
                topVertices = new List<BrepVertex>();
                for (int i = 0; i < segments; i++)
                {
                    var angle = i * 2 * Math.PI / segments;
                    var x = radius2 * Math.Cos(angle);
                    var y = radius2 * Math.Sin(angle);
                    topVertices.Add(brep.AddVertex(new Point3d(x, y, maxZ)));
                }
                topCenter = brep.AddVertex(new Point3d(0, 0, maxZ));
            }
            else
            {
                topVertices = new List<BrepVertex>();
                topCenter = brep.AddVertex(new Point3d(0, 0, maxZ));
            }

            // 创建底部面（三角形扇形）
            for (int i = 0; i < segments; i++)
            {
                var v0 = bottomCenter;
                var v1 = bottomVertices[i];
                var v2 = bottomVertices[(i + 1) % segments];
                CreateTriFace(brep, v0, v1, v2);
            }

            // 创建顶部面（如果radius2 > 0）
            if (radius2 > 0 && topCenter is not null)
            {
                for (int i = 0; i < segments; i++)
                {
                    var v0 = topCenter;
                    var v1 = topVertices[(i + 1) % segments];
                    var v2 = topVertices[i];
                    CreateTriFace(brep, v0, v1, v2);
                }
            }

            // 创建侧面
            for (int i = 0; i < segments; i++)
            {
                var v0 = bottomVertices[i];
                var v1 = bottomVertices[(i + 1) % segments];

                if (radius2 > 0)
                {
                    var v2 = topVertices[(i + 1) % segments];
                    var v3 = topVertices[i];
                    CreateQuadFace(brep, v0, v1, v2, v3);
                }
                else if (topCenter is not null)
                {
                    CreateTriFace(brep, v0, v1, topCenter);
                }
            }

            return brep;
        }

        /// <summary>
        /// 创建圆环体Brep
        /// <para>参数方程：x=(R+r·cos(v))·cos(u), y=(R+r·cos(v))·sin(u), z=r·sin(v)</para>
        /// <para>u∈[0,2π) 绕主轴，v∈[0,2π) 绕管截面</para>
        /// </summary>
        private static Brep CreateTorusBrep(double majorRadius, double minorRadius, int majorSegments, int minorSegments)
        {
            var brep = new Brep();

            // 创建UV网格顶点：majorSegments × minorSegments（闭合，不重复端点）
            var vertices = new BrepVertex[majorSegments, minorSegments];
            for (int i = 0; i < majorSegments; i++)
            {
                double u = i * 2.0 * Math.PI / majorSegments;
                double cosU = Math.Cos(u);
                double sinU = Math.Sin(u);

                for (int j = 0; j < minorSegments; j++)
                {
                    double v = j * 2.0 * Math.PI / minorSegments;
                    double cosV = Math.Cos(v);
                    double sinV = Math.Sin(v);

                    double ringRadius = majorRadius + minorRadius * cosV;
                    double x = ringRadius * cosU;
                    double y = ringRadius * sinU;
                    double z = minorRadius * sinV;

                    vertices[i, j] = brep.AddVertex(new Point3d(x, y, z));
                }
            }

            // 创建四边形面片
            for (int i = 0; i < majorSegments; i++)
            {
                int nextI = (i + 1) % majorSegments;
                for (int j = 0; j < minorSegments; j++)
                {
                    int nextJ = (j + 1) % minorSegments;

                    var v0 = vertices[i, j];
                    var v1 = vertices[nextI, j];
                    var v2 = vertices[nextI, nextJ];
                    var v3 = vertices[i, nextJ];

                    CreateQuadFace(brep, v0, v1, v2, v3);
                }
            }

            return brep;
        }

        /// <summary>
        /// 创建四边形面
        /// </summary>
        private static void CreateQuadFace(Brep brep, BrepVertex v0, BrepVertex v1, BrepVertex v2, BrepVertex v3)
        {
            var face = brep.AddFace(null);
            var loop = brep.AddLoop(face.FaceIndex);

            var edge0 = brep.AddEdge(null, v0.VertexIndex, v1.VertexIndex, new Interval(0, 1));
            var edge1 = brep.AddEdge(null, v1.VertexIndex, v2.VertexIndex, new Interval(0, 1));
            var edge2 = brep.AddEdge(null, v2.VertexIndex, v3.VertexIndex, new Interval(0, 1));
            var edge3 = brep.AddEdge(null, v3.VertexIndex, v0.VertexIndex, new Interval(0, 1));

            brep.AddTrim(edge0.EdgeIndex, loop.LoopIndex, null, true);
            brep.AddTrim(edge1.EdgeIndex, loop.LoopIndex, null, true);
            brep.AddTrim(edge2.EdgeIndex, loop.LoopIndex, null, true);
            brep.AddTrim(edge3.EdgeIndex, loop.LoopIndex, null, true);
        }

        /// <summary>
        /// 创建三角形面
        /// </summary>
        private static void CreateTriFace(Brep brep, BrepVertex v0, BrepVertex v1, BrepVertex v2)
        {
            var face = brep.AddFace(null);
            var loop = brep.AddLoop(face.FaceIndex);

            var edge0 = brep.AddEdge(null, v0.VertexIndex, v1.VertexIndex, new Interval(0, 1));
            var edge1 = brep.AddEdge(null, v1.VertexIndex, v2.VertexIndex, new Interval(0, 1));
            var edge2 = brep.AddEdge(null, v2.VertexIndex, v0.VertexIndex, new Interval(0, 1));

            brep.AddTrim(edge0.EdgeIndex, loop.LoopIndex, null, true);
            brep.AddTrim(edge1.EdgeIndex, loop.LoopIndex, null, true);
            brep.AddTrim(edge2.EdgeIndex, loop.LoopIndex, null, true);
        }
    }
}