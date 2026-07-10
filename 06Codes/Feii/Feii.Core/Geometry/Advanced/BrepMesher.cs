using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Meshes;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep转Mesh网格化算法
    /// <para>对标 OCCT BRepMesh_IncrementalMesh 和 Rhino MeshingParameters。</para>
    /// <para>几何逻辑权威实现，位于 Feii.Core.Geometry 层。</para>
    /// <para>GPU 层通过 GpuGeometryKernel 委托调用此类。</para>
    /// <para>使用 <see cref="UnifiedMeshParameters"/> 作为唯一的网格化参数体系。</para>
    /// </summary>
    public static class BrepMesher
    {
        /// <summary>
        /// 面片数据记录，用于跟踪每个Brep面的顶点范围和曲面引用
        /// </summary>
        private readonly struct FaceMeshData
        {
            public readonly int VertexOffset;
            public readonly int VertexCount;
            public readonly Surface Surface;
            public readonly List<(double u, double v)> UvParams;
            public readonly bool IsPlanarWithTrims;

            public FaceMeshData(int vertexOffset, int vertexCount, Surface surface,
                List<(double u, double v)> uvParams, bool isPlanarWithTrims)
            {
                VertexOffset = vertexOffset;
                VertexCount = vertexCount;
                Surface = surface;
                UvParams = uvParams;
                IsPlanarWithTrims = isPlanarWithTrims;
            }
        }

        /// <summary>
        /// 将 Brep 转换为 Mesh（使用默认参数）
        /// </summary>
        /// <param name="brep">Brep 几何体</param>
        /// <returns>转换后的 Mesh</returns>
        public static Result<Mesh> Convert(Brep brep)
        {
            return Convert(brep, UnifiedMeshParameters.Default);
        }

        /// <summary>
        /// 将 Brep 转换为 Mesh（使用指定线性容差）
        /// </summary>
        /// <param name="brep">Brep 几何体</param>
        /// <param name="tolerance">线性偏转容差</param>
        /// <returns>转换后的 Mesh</returns>
        public static Result<Mesh> Convert(Brep brep, double tolerance)
        {
            return Convert(brep, new UnifiedMeshParameters { LinearTolerance = tolerance });
        }

        /// <summary>
        /// 将 Brep 转换为 Mesh（使用完整参数）
        /// <para>对标 OCCT BRepMesh_IncrementalMesh::Perform。</para>
        /// <para>流程：遍历每个面 → 计算自适应细分密度 → 采样顶点 → 构建三角面片</para>
        /// <para>★ [2026-06-25修复] 添加OrientNormals()调用确保封闭体法线朝外</para>
        /// <para>★ [2026-06-25修复] OrientNormals后使用Surface.NormalAt重新设置解析法线</para>
        /// </summary>
        /// <param name="brep">Brep 几何体</param>
        /// <param name="parameters">网格化参数</param>
        /// <returns>转换后的 Mesh</returns>
        public static Result<Mesh> Convert(Brep brep, UnifiedMeshParameters parameters)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(parameters);

            if (brep.Faces == null || brep.Faces.Count == 0)
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.InvalidInput, "Brep无面数据"));

            try
            {
                var mesh = new Mesh();
                var faceDataList = new List<FaceMeshData>();

                foreach (var face in brep.Faces)
                {
                    var surface = face.Surface;
                    if (surface == null) continue;

                    int vertexOffset = mesh.VertexCount;

                    // ★ [2026-06-25修复] 对平面面使用trim曲线三角扇网格化
                    // 修复前：MeshFaceToMesh采样整个PlaneSurface参数域，忽略trim曲线，产生正方形底面
                    // 修复后：检测平面面是否有trim环，有则从trim曲线提取边界顶点生成三角扇
                    var planeResult = surface.TryGetPlane();
                    bool isPlanarWithTrims = planeResult.IsSuccess && face.LoopIndices.Count > 0;

                    // ★ [2026-06-27修复] 对解析球面使用专用UV球网格生成路径
                    // 修复前：通用NURBS采样路径在南北极点产生重复顶点和退化四边形，导致黑洞和错误绕序
                    // 修复后：识别球面后直接生成正确的UV球网格（极点三角扇+seam共用顶点）
                    var sphereResult = surface.TryGetSphere();
                    bool isAnalyticSphere = sphereResult.IsSuccess && !isPlanarWithTrims;

                    if (isAnalyticSphere)
                    {
                        var sphereUvParams = MeshSphereFace(mesh, sphereResult.Value, surface, parameters);
                        faceDataList.Add(new FaceMeshData(vertexOffset, mesh.VertexCount - vertexOffset, surface, sphereUvParams, false));
                        continue;
                    }

                    // ★ [2026-06-27修复] 对解析圆柱面使用专用网格生成路径
                    // 修复前：通用NURBS采样路径在seam处产生重复顶点，U=0和U=1不共享
                    // 修复后：识别圆柱面后直接生成正确网格（seam共用顶点，无退化面）
                    var cylinderResult = surface.TryGetCylinder();
                    bool isAnalyticCylinder = cylinderResult.IsSuccess && !isPlanarWithTrims;

                    if (isAnalyticCylinder)
                    {
                        var cylinderUvParams = MeshCylinderFace(mesh, cylinderResult.Value, surface, parameters);
                        faceDataList.Add(new FaceMeshData(vertexOffset, mesh.VertexCount - vertexOffset, surface, cylinderUvParams, false));
                        continue;
                    }

                    // ★ [2026-06-27修复] 对解析圆锥面使用专用网格生成路径
                    // 修复前：通用NURBS采样路径在锥顶产生退化四边形，seam处顶点重复
                    // 修复后：识别圆锥面后生成正确网格（锥顶三角扇+seam共用顶点）
                    var coneResult = surface.TryGetCone();
                    bool isAnalyticCone = coneResult.IsSuccess && !isPlanarWithTrims;

                    if (isAnalyticCone)
                    {
                        var coneUvParams = MeshConeFace(mesh, coneResult.Value, surface, parameters);
                        faceDataList.Add(new FaceMeshData(vertexOffset, mesh.VertexCount - vertexOffset, surface, coneUvParams, false));
                        continue;
                    }

                    // ★ [2026-06-28修复] 对解析圆环面使用专用网格生成路径
                    // 修复前：通用NURBS采样路径在U/V两个seam处均产生重复顶点，非闭合流形导致绕序/法线不一致，
                    //         某些角度下内侧面被错误渲染到前景
                    // 修复后：识别圆环面后生成正确闭合网格（U/V seam均共用顶点），法线一致朝外
                    var torusResult = surface.TryGetTorus();
                    bool isAnalyticTorus = torusResult.IsSuccess && !isPlanarWithTrims;

                    if (isAnalyticTorus)
                    {
                        var torusUvParams = MeshTorusFace(mesh, torusResult.Value, surface, parameters);
                        faceDataList.Add(new FaceMeshData(vertexOffset, mesh.VertexCount - vertexOffset, surface, torusUvParams, false));
                        continue;
                    }

                    if (isPlanarWithTrims)
                    {
                        MeshPlanarFaceWithTrims(mesh, brep, face, surface, parameters);
                    }
                    else
                    {
                        var uvParams = MeshFaceToMesh(mesh, surface, parameters);
                        faceDataList.Add(new FaceMeshData(vertexOffset, mesh.VertexCount - vertexOffset, surface, uvParams, false));
                        continue;
                    }

                    int vertexCount = mesh.VertexCount - vertexOffset;

                    // 平面面：所有顶点使用曲面中心UV，法线为平面法线
                    var planarUvParams = new List<(double u, double v)>(vertexCount);
                    double midU = surface.DomainU.Mid;
                    double midV = surface.DomainV.Mid;
                    for (int i = 0; i < vertexCount; i++)
                        planarUvParams.Add((midU, midV));

                    faceDataList.Add(new FaceMeshData(vertexOffset, vertexCount, surface, planarUvParams, true));
                }

                // ★ [2026-06-25修复] 使用OrientNormals替代ComputeNormals
                // OrientNormals内部调用ComputeNormals后，通过有符号体积判断法线方向
                // 封闭体（圆柱、圆锥、球体等）法线必须朝外，否则光照渲染错误
                mesh.OrientNormals();

                // ★ [2026-06-25修复] OrientNormals后用Surface.NormalAt重新设置解析法线
                // OrientNormals可能翻转了面绕序（Flip），此时法线方向也需要翻转
                // 解析法线比面法线面积加权平均更精确，特别是对球体/圆柱/圆锥等解析曲面
                ApplyAnalyticalNormals(mesh, faceDataList);

                return mesh.VertexCount > 0
                    ? Result<Mesh>.Success(mesh)
                    : Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, "Brep转Mesh失败"));
            }
            catch (Exception ex)
            {
                return Result<Mesh>.Failure(Error.Create(ErrorCodes.Geom.ComputeFailed, $"Brep转Mesh失败: {ex.Message}"));
            }
        }

        /// <summary>
        /// 对解析球面生成正确的UV球网格
        /// <para>★ [2026-06-27新增] 解决通用NURBS采样路径在极点产生重复顶点和退化四边形导致的黑洞问题</para>
        /// <para>对标OCCT BRepMesh_SphereProjector、Rhino Mesh.CreateFromSphere</para>
        /// <para>关键处理：</para>
        /// <para>1. 南北极点各只生成一个顶点（非nDiv个重复顶点）</para>
        /// <para>2. 极点附近使用三角扇（TriFace）而非退化四边形</para>
        /// <para>3. U方向seam处共用顶点（i==nDiv时复用i==0的顶点）</para>
        /// <para>4. 法线朝外（绕序正确，右手定则）</para>
        /// </summary>
        private static List<(double u, double v)> MeshSphereFace(Mesh mesh, Sphere sphere, Surface surface, UnifiedMeshParameters parameters)
        {
            int divisions = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions : 24;
            if (divisions < 8) divisions = 8;

            int nDiv = divisions;
            var uvParams = new List<(double u, double v)>((nDiv - 1) * nDiv + 2);

            double uMin = surface.DomainU.T0;
            double uMax = surface.DomainU.T1;
            double vMin = surface.DomainV.T0;
            double vMax = surface.DomainV.T1;

            // 添加北极点（v=vMin）
            int northPoleIdx = mesh.VertexCount;
            Point3d northPole = surface.PointAt(uMin, vMin);
            mesh.Vertices.AddVertex(northPole);
            uvParams.Add((uMin, vMin));

            // 中间纬线顶点（j从1到nDiv-1）
            for (int j = 1; j < nDiv; j++)
            {
                double v = vMin + (vMax - vMin) * (double)j / nDiv;

                for (int i = 0; i < nDiv; i++)
                {
                    double u = uMin + (uMax - uMin) * (double)i / nDiv;
                    Point3d pt = surface.PointAt(u, v);
                    mesh.Vertices.AddVertex(pt);
                    uvParams.Add((u, v));
                }
            }

            // 添加南极点（v=vMax）
            int southPoleIdx = mesh.VertexCount;
            Point3d southPole = surface.PointAt(uMin, vMax);
            mesh.Vertices.AddVertex(southPole);
            uvParams.Add((uMin, vMax));

            // 生成北极三角扇：北极点 → 第一行纬线点[i] → 第一行纬线点[i+1]
            int firstRowStart = northPoleIdx + 1;
            for (int i = 0; i < nDiv; i++)
            {
                int i2 = (i + 1) % nDiv;
                int a = northPoleIdx;
                int b = firstRowStart + i;
                int c = firstRowStart + i2;
                mesh.Faces.AddFace(new TriFace(a, b, c));
            }

            // 中间四边形面
            for (int j = 1; j < nDiv - 1; j++)
            {
                int currentRow = northPoleIdx + 1 + (j - 1) * nDiv;
                int nextRow = currentRow + nDiv;

                for (int i = 0; i < nDiv; i++)
                {
                    int i2 = (i + 1) % nDiv;
                    int a = currentRow + i;
                    int b = nextRow + i;
                    int c = nextRow + i2;
                    int d = currentRow + i2;
                    mesh.Faces.AddFace(new QuadFace(a, b, c, d));
                }
            }

            // 生成南极三角扇：南极点 → 最后一行纬线点[i+1] → 最后一行纬线点[i]（反向绕序）
            int lastRowStart = northPoleIdx + 1 + (nDiv - 2) * nDiv;
            for (int i = 0; i < nDiv; i++)
            {
                int i2 = (i + 1) % nDiv;
                int a = southPoleIdx;
                int b = lastRowStart + i2;
                int c = lastRowStart + i;
                mesh.Faces.AddFace(new TriFace(a, b, c));
            }

            return uvParams;
        }

        /// <summary>
        /// 对解析圆柱面生成正确的网格
        /// <para>★ [2026-06-27新增] 解决通用NURBS采样路径在seam处产生重复顶点导致渲染撕裂的问题</para>
        /// <para>对标OCCT BRepMesh_CylinderProjector、Rhino Mesh.CreateFromCylinder</para>
        /// <para>关键处理：</para>
        /// <para>1. U方向seam处共用顶点（i==nU时复用i==0的顶点索引，不重复添加）</para>
        /// <para>2. 无极点，全部使用四边形面（QuadFace）</para>
        /// <para>3. 使用surface.PointAt直接求值，保证与NURBS曲面完全一致</para>
        /// <para>4. 绕序正确（右手定则，法线朝外）</para>
        /// </summary>
        private static List<(double u, double v)> MeshCylinderFace(Mesh mesh, Cylinder cylinder, Surface surface, UnifiedMeshParameters parameters)
        {
            int nU = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions : 24;
            int nV = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions / 2 : 12;
            if (nU < 8) nU = 8;
            if (nV < 3) nV = 3;

            double uMin = surface.DomainU.T0;
            double uMax = surface.DomainU.T1;
            double vMin = surface.DomainV.T0;
            double vMax = surface.DomainV.T1;

            int vertexStart = mesh.VertexCount;

            // 顶点网格：(nU+1)列 × nV行，但最后一列(i=nU)复用以避免seam重复
            // 实际存储nU列 × nV行个顶点，U=1处引用U=0处的顶点
            var uvParams = new List<(double u, double v)>(nU * nV);

            // 添加所有顶点：j从0到nV-1（V方向），i从0到nU-1（U方向，不含U=1即seam处）
            for (int j = 0; j < nV; j++)
            {
                double v = vMin + (vMax - vMin) * (double)j / (nV - 1);

                for (int i = 0; i < nU; i++)
                {
                    double u = uMin + (uMax - uMin) * (double)i / nU;
                    Point3d pt = surface.PointAt(u, v);
                    mesh.Vertices.AddVertex(pt);
                    uvParams.Add((u, v));
                }
            }

            // ★ [2026-06-27修复] 生成四边形面：绕序从(a,b,c,d)改为(a,d,c,b)使法线朝外
            // 修复前：QuadFace(a,b,c,d)中 b-a 方向为V增大方向(朝上)，Cross(b-a,c-a)指向圆柱内部
            // 修复后：QuadFace(a,d,c,b)中 d-a 方向为U增大方向(切向)，Cross(d-a,c-a)指向圆柱外部
            for (int j = 0; j < nV - 1; j++)
            {
                int currentRow = vertexStart + j * nU;
                int nextRow = vertexStart + (j + 1) * nU;

                for (int i = 0; i < nU; i++)
                {
                    int i2 = (i + 1) % nU;
                    int a = currentRow + i;
                    int b = nextRow + i;
                    int c = nextRow + i2;
                    int d = currentRow + i2;
                    mesh.Faces.AddFace(new QuadFace(a, d, c, b));
                }
            }

            return uvParams;
        }

        /// <summary>
        /// 对解析圆锥面生成正确的网格
        /// <para>★ [2026-06-27新增] 解决通用NURBS采样路径在锥顶产生退化四边形、seam处重复顶点导致的显示问题</para>
        /// <para>对标OCCT BRepMesh_ConeProjector、Rhino Mesh.CreateFromCone</para>
        /// <para>关键处理：</para>
        /// <para>1. 锥顶只生成一个顶点（非nU个重复顶点），锥顶附近使用三角扇</para>
        /// <para>2. U方向seam处共用顶点（i==nU时复用i==0的顶点索引）</para>
        /// <para>3. 其余区域使用四边形面</para>
        /// <para>4. 使用surface.PointAt直接求值，保证与NURBS曲面完全一致</para>
        /// <para>5. 绕序正确（右手定则，法线朝外）</para>
        /// </summary>
        private static List<(double u, double v)> MeshConeFace(Mesh mesh, Cone cone, Surface surface, UnifiedMeshParameters parameters)
        {
            int nU = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions : 24;
            int nV = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions / 2 : 12;
            if (nU < 8) nU = 8;
            if (nV < 3) nV = 3;

            double uMin = surface.DomainU.T0;
            double uMax = surface.DomainU.T1;
            double vMin = surface.DomainV.T0;
            double vMax = surface.DomainV.T1;

            int vertexStart = mesh.VertexCount;
            var uvParams = new List<(double u, double v)>();

            // 添加底面顶点行（v=vMin）：nU个顶点
            int baseRowStart = vertexStart;
            for (int i = 0; i < nU; i++)
            {
                double u = uMin + (uMax - uMin) * (double)i / nU;
                Point3d pt = surface.PointAt(u, vMin);
                mesh.Vertices.AddVertex(pt);
                uvParams.Add((u, vMin));
            }

            // 中间行顶点（j从1到nV-2）：每行nU个顶点
            int middleRowCount = nV - 2;
            for (int j = 1; j <= middleRowCount; j++)
            {
                double v = vMin + (vMax - vMin) * (double)j / (nV - 1);
                for (int i = 0; i < nU; i++)
                {
                    double u = uMin + (uMax - uMin) * (double)i / nU;
                    Point3d pt = surface.PointAt(u, v);
                    mesh.Vertices.AddVertex(pt);
                    uvParams.Add((u, v));
                }
            }

            // 添加锥顶顶点（v=vMax）：1个顶点
            int apexIdx = mesh.VertexCount;
            Point3d apexPoint = surface.PointAt(uMin, vMax);
            mesh.Vertices.AddVertex(apexPoint);
            uvParams.Add((uMin, vMax));

            // ★ [2026-06-27修复] 生成底面四边形行：绕序从(a,b,c,d)改为(a,d,c,b)使法线朝外
            // 修复原因同MeshCylinderFace：b-a为V增大方向，Cross(b-a,c-a)指向圆锥内部
            if (nV >= 3)
            {
                int currentRow = baseRowStart;
                int nextRow = baseRowStart + nU;
                for (int i = 0; i < nU; i++)
                {
                    int i2 = (i + 1) % nU;
                    int a = currentRow + i;
                    int b = nextRow + i;
                    int c = nextRow + i2;
                    int d = currentRow + i2;
                    mesh.Faces.AddFace(new QuadFace(a, d, c, b));
                }
            }

            // 生成中间四边形面：同样使用(a,d,c,b)绕序
            for (int j = 1; j < middleRowCount; j++)
            {
                int currentRow = baseRowStart + j * nU;
                int nextRow = currentRow + nU;
                for (int i = 0; i < nU; i++)
                {
                    int i2 = (i + 1) % nU;
                    int a = currentRow + i;
                    int b = nextRow + i;
                    int c = nextRow + i2;
                    int d = currentRow + i2;
                    mesh.Faces.AddFace(new QuadFace(a, d, c, b));
                }
            }

            // 生成锥顶三角扇：锥顶 → 最后一行顶点[i] → 最后一行顶点[i+1]
            int lastRowStart = baseRowStart + middleRowCount * nU;
            for (int i = 0; i < nU; i++)
            {
                int i2 = (i + 1) % nU;
                int a = apexIdx;
                int b = lastRowStart + i;
                int c = lastRowStart + i2;
                mesh.Faces.AddFace(new TriFace(a, b, c));
            }

            return uvParams;
        }

        /// <summary>
        /// 对解析圆环面生成正确的闭合网格
        /// <para>★ [2026-06-28新增] 解决通用NURBS采样路径在U/V双方向seam处产生重复顶点的问题</para>
        /// <para>对标OCCT BRepMesh_TorusProjector、Rhino Mesh.CreateFromTorus</para>
        /// <para>关键处理：</para>
        /// <para>1. U方向seam处共用顶点（i==nU时复用i==0的顶点索引）</para>
        /// <para>2. V方向seam处共用顶点（j==nV时复用j==0的顶点索引）</para>
        /// <para>3. 全四边形面，无退化面，形成真正闭合的圆环流形</para>
        /// <para>4. 绕序正确（右手定则，法线朝外）</para>
        /// </summary>
        private static List<(double u, double v)> MeshTorusFace(Mesh mesh, Torus torus, Surface surface, UnifiedMeshParameters parameters)
        {
            int nU = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions : 24;
            int nV = parameters.MinimumDivisions > 0 ? parameters.MinimumDivisions : 24;
            if (nU < 8) nU = 8;
            if (nV < 8) nV = 8;

            double uMin = surface.DomainU.T0;
            double uMax = surface.DomainU.T1;
            double vMin = surface.DomainV.T0;
            double vMax = surface.DomainV.T1;

            int vertexStart = mesh.VertexCount;
            var uvParams = new List<(double u, double v)>(nU * nV);

            // 添加顶点网格：nU列 × nV行，U=1和V=1处复用U=0和V=0顶点形成闭合拓扑
            for (int j = 0; j < nV; j++)
            {
                double v = vMin + (vMax - vMin) * (double)j / nV;
                for (int i = 0; i < nU; i++)
                {
                    double u = uMin + (uMax - uMin) * (double)i / nU;
                    Point3d pt = surface.PointAt(u, v);
                    mesh.Vertices.AddVertex(pt);
                    uvParams.Add((u, v));
                }
            }

            // 生成四边形面：绕序(a,d,c,b)使法线朝外
            // a=(j,i), d=(j,i+1) 为U方向；d=(j,i+1), c=(j+1,i+1) 为V方向
            for (int j = 0; j < nV; j++)
            {
                int nextJ = (j + 1) % nV;
                for (int i = 0; i < nU; i++)
                {
                    int nextI = (i + 1) % nU;
                    int a = vertexStart + j * nU + i;
                    int b = vertexStart + nextJ * nU + i;
                    int c = vertexStart + nextJ * nU + nextI;
                    int d = vertexStart + j * nU + nextI;
                    mesh.Faces.AddFace(new QuadFace(a, d, c, b));
                }
            }

            return uvParams;
        }

        /// <summary>
        /// 对平面面使用trim曲线网格化
        /// <para>★ [2026-06-25新增] 解决BrepMesher不支持trim裁剪导致圆盘面显示为正方形的问题</para>
        /// <para>★ [2026-06-26修复] 4边trim环生成QuadFace而非TriFace三角扇</para>
        /// <para>4边形→1个QuadFace；一般多边形→中心点+边界三角扇</para>
        /// </summary>
        private static void MeshPlanarFaceWithTrims(Mesh mesh, Brep brep, BrepFace face, Surface surface, UnifiedMeshParameters parameters)
        {
            // 从外环的trim曲线提取3D边界点
            List<Point3d> boundaryPoints = new();

            foreach (int loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= brep.Loops.Count) continue;
                var loop = brep.Loops[loopIdx];
                if (loop.LoopType != BrepLoopType.Outer) continue;

                foreach (int trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                    var trim = brep.Trims[trimIdx];
                    if (trim.TrimCurve2d == null) continue;

                    // 从2D trim曲线采样点，映射到3D
                    // ★ [2026-06-26修复] 直线trim只取端点2个采样点
                    // 修复前：所有trim按MinimumDivisions采样，直线trim产生多余中间点
                    // 导致boundaryPoints去重后仍远超4个，无法走QuadFace路径，走三角扇产生对角线
                    // 修复后：直线trim只取起点和终点，保证Box的4条直线trim产生4个边界点走QuadFace
                    var trimDomain = trim.TrimCurve2d.Domain;
                    int trimSamples = trim.TrimCurve2d is LineCurve
                        ? 2
                        : Math.Max(2, parameters.MinimumDivisions);
                    for (int k = 0; k < trimSamples; k++)
                    {
                        double t = trimDomain.ParameterAt((double)k / (trimSamples - 1));
                        var uvPt = trim.TrimCurve2d.PointAt(t);
                        // 2D trim曲线的坐标就是UV参数值
                        var pt3d = surface.PointAt(uvPt.X, uvPt.Y);
                        boundaryPoints.Add(pt3d);
                    }
                }
            }

            // ★ [2026-06-26修复] 去重相邻trim共享的端点
            // 4条trim曲线×每条2个采样点 = 8个点，但相邻trim共享端点，实际只有4个唯一边界点
            // 不去重时 boundaryPoints.Count != 4，无法走 QuadFace 路径
            if (boundaryPoints.Count > 1)
            {
                const double dedupTol = 1e-10;
                var deduplicated = new List<Point3d> { boundaryPoints[0] };
                for (int i = 1; i < boundaryPoints.Count; i++)
                {
                    if ((boundaryPoints[i] - deduplicated[^1]).Length > dedupTol)
                        deduplicated.Add(boundaryPoints[i]);
                }
                // 首尾闭合时去掉末尾重复点
                if (deduplicated.Count > 1 && (deduplicated[^1] - deduplicated[0]).Length <= dedupTol)
                    deduplicated.RemoveAt(deduplicated.Count - 1);
                boundaryPoints = deduplicated;
            }

            if (boundaryPoints.Count < 3) return;

            var normal = surface.NormalAt(surface.DomainU.Mid, surface.DomainV.Mid);

            // ★ [2026-06-26修复] 4边trim环直接生成1个QuadFace（Box面等默认几何体）
            // 修复前：所有平面面都用三角扇，Box面显示三角形对角线
            // 修复后：4边形面生成1个QuadFace，其他多边形仍使用三角扇
            if (boundaryPoints.Count == 4)
            {
                int startIdx = mesh.VertexCount;
                for (int i = 0; i < 4; i++)
                    mesh.Vertices.AddVertex(boundaryPoints[i]);

                // 检查四边形法线方向
                var edge1 = mesh.Vertices[startIdx + 1] - mesh.Vertices[startIdx];
                var edge2 = mesh.Vertices[startIdx + 3] - mesh.Vertices[startIdx];
                var quadNormal = Vector3d.CrossProduct(edge1, edge2);

                if (Vector3d.DotProduct(quadNormal, normal) >= 0)
                    mesh.Faces.AddFace(new QuadFace(startIdx, startIdx + 1, startIdx + 2, startIdx + 3));
                else
                    mesh.Faces.AddFace(new QuadFace(startIdx, startIdx + 3, startIdx + 2, startIdx + 1));
                return;
            }

            // ★ [2026-06-27修复] 一般多边形：生成单Ngon面替代中心点+三角扇
            // 修复前：三角扇在相邻三角形间产生抗锯齿缝隙，线框模式显示内部对角线
            // 修复后：单Ngon面渲染为整体多边形，无接缝、无内部边线
            // 对标OCCT BRepMesh_Delaun: 对凸多边形直接生成单面，无需三角剖分
            int ngonStartIdx = mesh.VertexCount;
            for (int i = 0; i < boundaryPoints.Count; i++)
                mesh.Vertices.AddVertex(boundaryPoints[i]);

            // 检查Ngon法线方向
            var edge1N = mesh.Vertices[ngonStartIdx + 1] - mesh.Vertices[ngonStartIdx];
            var edge2N = mesh.Vertices[ngonStartIdx + 2] - mesh.Vertices[ngonStartIdx];
            var ngonNormal = Vector3d.CrossProduct(edge1N, edge2N);

            if (Vector3d.DotProduct(ngonNormal, normal) >= 0)
            {
                // CCW绕序（法线朝外），直接添加
                var indices = new List<int>(boundaryPoints.Count);
                for (int i = 0; i < boundaryPoints.Count; i++)
                    indices.Add(ngonStartIdx + i);
                mesh.Faces.AddFace(new NgonFace(indices));
            }
            else
            {
                // CW绕序（法线朝内），反转顶点顺序
                var indices = new List<int>(boundaryPoints.Count);
                for (int i = boundaryPoints.Count - 1; i >= 0; i--)
                    indices.Add(ngonStartIdx + i);
                mesh.Faces.AddFace(new NgonFace(indices));
            }
        }

        /// <summary>
        /// 将单个 Brep 面转为 Mesh
        /// <para>根据曲面类型和参数计算自适应细分密度。</para>
        /// <para>对标 OCCT BRepMesh_FaceDiscret + RangeSplitter 体系。</para>
        /// </summary>
        /// <returns>每个顶点的UV参数列表</returns>
        private static List<(double u, double v)> MeshFaceToMesh(Mesh mesh, Surface surface, UnifiedMeshParameters parameters)
        {
            int uDiv, vDiv;

            if (parameters.AdaptiveSubdivision)
            {
                // 基于曲率角度计算自适应细分密度
                // 对标 OCCT 的角度偏转控制策略
                (uDiv, vDiv) = ComputeAdaptiveDivisions(surface, parameters);
            }
            else
            {
                uDiv = parameters.MinimumDivisions;
                vDiv = parameters.MinimumDivisions;
            }

            // 平面简化：如果曲面是平面，使用最少的细分
            if (parameters.SimplifyPlanes)
            {
                var planeResult = surface.TryGetPlane();
                if (planeResult.IsSuccess)
                {
                    uDiv = 1;
                    vDiv = 1;
                }
            }

            uDiv = Math.Clamp(uDiv, 1, parameters.MaximumDivisions);
            vDiv = Math.Clamp(vDiv, 1, parameters.MaximumDivisions);

            int vertexOffset = mesh.VertexCount;
            var domainU = surface.DomainU;
            var domainV = surface.DomainV;

            // 采样顶点，同时记录每个顶点的UV参数用于解析法线计算
            var uvParams = new List<(double u, double v)>((uDiv + 1) * (vDiv + 1));

            for (int i = 0; i <= uDiv; i++)
            {
                for (int j = 0; j <= vDiv; j++)
                {
                    double u = domainU.ParameterAt((double)i / uDiv);
                    double v = domainV.ParameterAt((double)j / vDiv);
                    mesh.Vertices.AddVertex(surface.PointAt(u, v));
                    uvParams.Add((u, v));
                }
            }

            // 构建四边形面片
            // ★ [2026-06-25修复] 使用QuadFace替代两个TriFace，保留四边形拓扑结构
            // 修复前：每个参数单元生成2个TriFace，线框渲染时对角线也被绘制
            // 修复后：每个参数单元生成1个QuadFace，线框渲染只绘制4条结构边（无对角线）
            // 绕序推导：QuadFace(v0,v3,v2,v1)中v0→v3为U方向、v3→v2为V方向
            // CrossProduct(∂S/∂U, ∂S/∂V) = +NormalAt，与曲面法线方向一致
            // 参考Blender BMesh：四边面保留原始拓扑边，线框渲染使用BMEdge而非三角边
            // 参考Rhino MeshTopologyEdgeList：从面顶点索引提取结构边，QuadFace提取4条边无对角线
            for (int i = 0; i < uDiv; i++)
            {
                for (int j = 0; j < vDiv; j++)
                {
                    int v0 = vertexOffset + i * (vDiv + 1) + j;
                    int v1 = vertexOffset + i * (vDiv + 1) + j + 1;
                    int v2 = vertexOffset + (i + 1) * (vDiv + 1) + j + 1;
                    int v3 = vertexOffset + (i + 1) * (vDiv + 1) + j;
                    mesh.Faces.AddFace(new QuadFace(v0, v3, v2, v1));
                }
            }

            // 保存UV参数供调用方使用（解析法线计算）
            return uvParams;
        }

        /// <summary>
        /// 使用Surface.NormalAt设置解析法线
        /// <para>★ [2026-06-25新增] 替代面法线面积加权平均，对解析曲面提供精确法线</para>
        /// <para>对球体/圆柱/圆锥等解析曲面，NormalAt提供数学精确的法线方向</para>
        /// <para>对NURBS曲面，NormalAt基于偏导数叉积计算，同样比面法线平均更精确</para>
        /// <para>在OrientNormals之后调用，确保法线方向与面绕序一致</para>
        /// </summary>
        private static void ApplyAnalyticalNormals(Mesh mesh, List<FaceMeshData> faceDataList)
        {
            if (mesh.VertexCount == 0 || mesh.Normals.Count != mesh.VertexCount) return;

            for (int fi = 0; fi < faceDataList.Count; fi++)
            {
                var data = faceDataList[fi];
                var surface = data.Surface;

                // ★ 对球面使用解析法线（从球心指向顶点），避免C0连续边界处偏导数法线不连续
                // OCCT标准球体由4个90°弧段(C0连续)组成，偏导数在弧段拼接处不连续
                // 导致NormalAt在u=0.25/0.5/0.75处产生法线突变，渲染出现阴影接缝
                var sphereResult = surface.TryGetSphere();
                bool isSphere = sphereResult.IsSuccess;
                Point3d sphereCenter = isSphere ? sphereResult.Value.Center : Point3d.Origin;

                // ★ [2026-06-27新增] 对圆柱面使用解析法线（径向朝外）
                // 与球面同理，圆柱NURBS由4段90°弧拼接(C0连续)，偏导数在接缝处不连续
                // 解析法线：从轴线指向顶点的径向方向
                var cylinderResult = surface.TryGetCylinder();
                bool isCylinder = cylinderResult.IsSuccess;
                Vector3d cylAxis = Vector3d.Zero;
                Point3d cylAxisPoint = Point3d.Origin;
                if (isCylinder)
                {
                    var cyl = cylinderResult.Value;
                    cylAxis = cyl.Circle.Plane.ZAxis;
                    cylAxisPoint = cyl.Circle.Plane.Origin;
                }

                // ★ [2026-06-27新增] 对圆锥面使用解析法线
                // 法线 = cos(α)*径向方向 + sin(α)*轴线方向（推导见∂P/∂u×∂P/∂v）
                var coneResult = surface.TryGetCone();
                bool isCone = coneResult.IsSuccess;
                Point3d coneApex = Point3d.Origin;
                Vector3d coneAxis = Vector3d.Zero;
                double coneSinAlpha = 0, coneCosAlpha = 0;
                if (isCone)
                {
                    var cone = coneResult.Value;
                    coneApex = cone.Apex;
                    coneAxis = cone.Plane.ZAxis;
                    double slantLen = Math.Sqrt(cone.Radius * cone.Radius + cone.Height * cone.Height);
                    coneSinAlpha = cone.Radius / slantLen;
                    coneCosAlpha = cone.Height / slantLen;
                }

                // ★ [2026-06-28新增] 对圆环面使用解析法线
                // 圆环面由4段90°圆弧在U/V方向拼接(C0连续)，偏导数在接缝处不连续
                // 解析法线：从最近管截面圆心指向顶点的单位向量
                var torusResult = surface.TryGetTorus();
                bool isTorus = torusResult.IsSuccess;
                Point3d torusCenter = Point3d.Origin;
                Vector3d torusAxis = Vector3d.Zero;
                double torusMajorRadius = 0;
                if (isTorus)
                {
                    var torus = torusResult.Value;
                    torusCenter = torus.Center;
                    torusAxis = torus.Plane.ZAxis;
                    torusMajorRadius = torus.MajorRadius;
                }

                for (int i = 0; i < data.VertexCount; i++)
                {
                    int vertexIdx = data.VertexOffset + i;
                    if (vertexIdx >= mesh.VertexCount) continue;

                    Vector3d analyticalNormal;
                    var vertex = mesh.Vertices[vertexIdx];

                    if (isSphere)
                    {
                        // 球面解析法线：从球心指向顶点的单位向量
                        analyticalNormal = new Vector3d(
                            vertex.X - sphereCenter.X,
                            vertex.Y - sphereCenter.Y,
                            vertex.Z - sphereCenter.Z);
                        analyticalNormal.Unitize();
                    }
                    else if (isCylinder)
                    {
                        // 圆柱解析法线：径向朝外（垂直于轴线方向）
                        // 从轴线上最近点指向顶点
                        Vector3d ap = new Vector3d(
                            vertex.X - cylAxisPoint.X,
                            vertex.Y - cylAxisPoint.Y,
                            vertex.Z - cylAxisPoint.Z);
                        double proj = Vector3d.DotProduct(ap, cylAxis);
                        Vector3d radial = ap - proj * cylAxis;
                        radial.Unitize();
                        analyticalNormal = radial;
                    }
                    else if (isCone)
                    {
                        // 圆锥解析法线：n = cos(α)*径向方向 + sin(α)*轴线方向
                        // 径向方向从轴线指向顶点，垂直于轴线
                        Vector3d ap = new Vector3d(
                            vertex.X - coneApex.X,
                            vertex.Y - coneApex.Y,
                            vertex.Z - coneApex.Z);
                        double proj = Vector3d.DotProduct(ap, coneAxis);
                        Vector3d radial = ap - proj * coneAxis;
                        double radialLen = radial.Length;
                        if (radialLen < 1e-10)
                        {
                            // 锥顶退化点：法线无定义，回退为轴线方向
                            analyticalNormal = coneAxis;
                        }
                        else
                        {
                            Vector3d radialDir = radial / radialLen;
                            analyticalNormal = coneCosAlpha * radialDir + coneSinAlpha * coneAxis;
                            analyticalNormal.Unitize();
                        }
                    }
                    else if (isTorus)
                    {
                        // 圆环解析法线：从最近管截面圆心指向顶点的单位向量
                        // 管截面圆心位于主圆（半径majorRadius）上，且在与轴线垂直的平面内
                        Vector3d cv = new Vector3d(
                            vertex.X - torusCenter.X,
                            vertex.Y - torusCenter.Y,
                            vertex.Z - torusCenter.Z);
                        double axialProj = Vector3d.DotProduct(cv, torusAxis);
                        Vector3d perp = cv - axialProj * torusAxis;
                        double perpLen = perp.Length;
                        if (perpLen < 1e-10)
                        {
                            // 顶点恰好在轴线上（理论上不存在，但作为退化回退）
                            analyticalNormal = torusAxis;
                        }
                        else
                        {
                            Vector3d tubeCenterDir = perp / perpLen;
                            Point3d tubeCenter = torusCenter + torusMajorRadius * tubeCenterDir;
                            analyticalNormal = new Vector3d(
                                vertex.X - tubeCenter.X,
                                vertex.Y - tubeCenter.Y,
                                vertex.Z - tubeCenter.Z);
                            analyticalNormal.Unitize();
                        }
                    }
                    else
                    {
                        var (u, v) = data.UvParams[i];
                        analyticalNormal = surface.NormalAt(u, v);

                        // 极点退化处理：旋转曲面在极点处tangentU为零向量
                        if (analyticalNormal.SquareLength < 1e-10)
                        {
                            var bbox = surface.GetBoundingBox(true);
                            var center = new Vector3d(
                                (bbox.Min.X + bbox.Max.X) / 2,
                                (bbox.Min.Y + bbox.Max.Y) / 2,
                                (bbox.Min.Z + bbox.Max.Z) / 2);
                            analyticalNormal = new Vector3d(vertex.X - center.X, vertex.Y - center.Y, vertex.Z - center.Z);
                            analyticalNormal.Unitize();
                        }
                        else
                        {
                            analyticalNormal.Unitize();
                        }
                    }

                    // 检查解析法线方向是否与OrientNormals后的法线方向一致
                    var currentNormal = mesh.Normals[vertexIdx];
                    if (Vector3d.DotProduct(analyticalNormal, currentNormal) < 0)
                        analyticalNormal = -analyticalNormal;

                    mesh.Normals[vertexIdx] = analyticalNormal;
                }
            }
        }

        /// <summary>
        /// 基于曲率角度计算自适应细分密度
        /// <para>对标 OCCT BRepMesh_DelaunayDeflectionControlMeshAlgo 的偏转控制策略。</para>
        /// <para>采样曲面上的法线变化率，据此确定需要的细分段数。</para>
        /// </summary>
        private static (int uDiv, int vDiv) ComputeAdaptiveDivisions(
            Surface surface, UnifiedMeshParameters parameters)
        {
            var domainU = surface.DomainU;
            var domainV = surface.DomainV;

            // 在U/V方向各采样若干点，计算法线角度变化
            int sampleCount = 8;
            double maxAngleU = 0;
            double maxAngleV = 0;

            // U方向法线角度变化
            for (int j = 0; j <= sampleCount; j++)
            {
                double v = domainV.ParameterAt((double)j / sampleCount);
                for (int i = 0; i < sampleCount; i++)
                {
                    double u0 = domainU.ParameterAt((double)i / sampleCount);
                    double u1 = domainU.ParameterAt((double)(i + 1) / sampleCount);
                    var n0 = surface.NormalAt(u0, v);
                    var n1 = surface.NormalAt(u1, v);
                    // ★ 跳过退化法线（极点处NormalAt可能返回零向量）
                    if (n0.SquareLength < 1e-10 || n1.SquareLength < 1e-10) continue;
                    double dot = Math.Clamp(Vector3d.DotProduct(n0, n1), -1, 1);
                    double angle = Math.Acos(dot);
                    maxAngleU = Math.Max(maxAngleU, angle);
                }
            }

            // V方向法线角度变化
            for (int i = 0; i <= sampleCount; i++)
            {
                double u = domainU.ParameterAt((double)i / sampleCount);
                for (int j = 0; j < sampleCount; j++)
                {
                    double v0 = domainV.ParameterAt((double)j / sampleCount);
                    double v1 = domainV.ParameterAt((double)(j + 1) / sampleCount);
                    var n0 = surface.NormalAt(u, v0);
                    var n1 = surface.NormalAt(u, v1);
                    // ★ 跳过退化法线（极点处NormalAt可能返回零向量）
                    if (n0.SquareLength < 1e-10 || n1.SquareLength < 1e-10) continue;
                    double dot = Math.Clamp(Vector3d.DotProduct(n0, n1), -1, 1);
                    double angle = Math.Acos(dot);
                    maxAngleV = Math.Max(maxAngleV, angle);
                }
            }

            // 根据角度变化率计算细分段数
            // 角度越大，需要越多的细分来满足角度容差
            double angularTol = Math.Max(parameters.AngularTolerance, 0.01);
            int uDiv = Math.Max(parameters.MinimumDivisions, (int)Math.Ceiling(maxAngleU / angularTol));
            int vDiv = Math.Max(parameters.MinimumDivisions, (int)Math.Ceiling(maxAngleV / angularTol));

            return (uDiv, vDiv);
        }
    }
}
