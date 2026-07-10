using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Config;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep工厂方法类
    /// 提供创建基本几何体的静态工厂方法
    /// 对标 Rhino.Geometry.Brep.CreateXxx 系列方法
    /// 修剪曲线使用2D参数域曲线（UV空间），参考Rhino的BrepTrim规范
    /// </summary>
    public static class BrepFactory
    {
        // ★ [2026-07-02修复] CA1861: 将重复使用的数组参数改为 static readonly 字段，避免每次调用时创建新数组
        /// <summary>
        /// 所有边都不反转的标志数组（用于底面、顶面等）
        /// </summary>
        private static readonly bool[] _allFalseReversed = [false, false, false, false];
        
        /// <summary>
        /// 前后面边反转标志数组（用于前面、后面）
        /// </summary>
        private static readonly bool[] _frontBackReversed = [false, false, true, true];
        
        /// <summary>
        /// 左右面边反转标志数组1（用于后面）
        /// </summary>
        private static readonly bool[] _leftRightReversed1 = [true, false, false, true];
        
        /// <summary>
        /// 左右面边反转标志数组2（用于左面、右面）
        /// </summary>
        private static readonly bool[] _leftRightReversed2 = [true, false, true, true];
        
        /// <summary>
        /// Wedge底面边反转标志数组
        /// </summary>
        private static readonly bool[] _wedgeBottomReversed = [false, true, false, true];
        
        /// <summary>
        /// 创建立方体Brep
        /// <para>★ [2026-06-27修复] 完全重写：以原点为中心，trim环路方向与面法线一致（右手法则CCW）</para>
        /// <para>修复前：CreateBoxFace使用edge原始方向创建trim，4个侧面的边不构成连续环路</para>
        /// <para>         去重后产生7个边界点形成自交Ngon，导致法线计算退化</para>
        /// <para>修复后：使用环路顶点序列（而非edge方向）创建trim，确保CCW连续环路</para>
        /// <para>         每个面去重后精确得到4个边界点，法线计算正确</para>
        /// <para>顶点约定（以原点为中心）：</para>
        /// <para>  底面(YZ-): v0(-hw,-hh,-hd) v1(hw,-hh,-hd) v2(hw,hh,-hd) v3(-hw,hh,-hd)</para>
        /// <para>  顶面(YZ+): v4(-hw,-hh,hd) v5(hw,-hh,hd) v6(hw,hh,hd) v7(-hw,hh,hd)</para>
        /// </summary>
        public static Brep CreateBox(IPrecisionContext precision, double width, double height, double depth)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (width <= 0 || height <= 0 || depth <= 0)
                throw new ArgumentException("立方体尺寸必须为正数");

            Brep brep = new();

            double hw = width / 2.0;
            double hh = height / 2.0;
            double hd = depth / 2.0;

            // 8个顶点：底面4个 + 顶面4个
            BrepVertex v0 = brep.AddVertex(new Point3d(-hw, -hh, -hd));
            BrepVertex v1 = brep.AddVertex(new Point3d(hw, -hh, -hd));
            BrepVertex v2 = brep.AddVertex(new Point3d(hw, hh, -hd));
            BrepVertex v3 = brep.AddVertex(new Point3d(-hw, hh, -hd));
            BrepVertex v4 = brep.AddVertex(new Point3d(-hw, -hh, hd));
            BrepVertex v5 = brep.AddVertex(new Point3d(hw, -hh, hd));
            BrepVertex v6 = brep.AddVertex(new Point3d(hw, hh, hd));
            BrepVertex v7 = brep.AddVertex(new Point3d(-hw, hh, hd));

            // 12条边：底面4 + 顶面4 + 竖直4
            BrepEdge e01 = brep.AddEdge(new LineCurve(v0.Location, v1.Location), v0.VertexIndex, v1.VertexIndex, new Interval(0, 1));
            BrepEdge e12 = brep.AddEdge(new LineCurve(v1.Location, v2.Location), v1.VertexIndex, v2.VertexIndex, new Interval(0, 1));
            BrepEdge e23 = brep.AddEdge(new LineCurve(v2.Location, v3.Location), v2.VertexIndex, v3.VertexIndex, new Interval(0, 1));
            BrepEdge e30 = brep.AddEdge(new LineCurve(v3.Location, v0.Location), v3.VertexIndex, v0.VertexIndex, new Interval(0, 1));
            BrepEdge e45 = brep.AddEdge(new LineCurve(v4.Location, v5.Location), v4.VertexIndex, v5.VertexIndex, new Interval(0, 1));
            BrepEdge e56 = brep.AddEdge(new LineCurve(v5.Location, v6.Location), v5.VertexIndex, v6.VertexIndex, new Interval(0, 1));
            BrepEdge e67 = brep.AddEdge(new LineCurve(v6.Location, v7.Location), v6.VertexIndex, v7.VertexIndex, new Interval(0, 1));
            BrepEdge e74 = brep.AddEdge(new LineCurve(v7.Location, v4.Location), v7.VertexIndex, v4.VertexIndex, new Interval(0, 1));
            BrepEdge e04 = brep.AddEdge(new LineCurve(v0.Location, v4.Location), v0.VertexIndex, v4.VertexIndex, new Interval(0, 1));
            BrepEdge e15 = brep.AddEdge(new LineCurve(v1.Location, v5.Location), v1.VertexIndex, v5.VertexIndex, new Interval(0, 1));
            BrepEdge e26 = brep.AddEdge(new LineCurve(v2.Location, v6.Location), v2.VertexIndex, v6.VertexIndex, new Interval(0, 1));
            BrepEdge e37 = brep.AddEdge(new LineCurve(v3.Location, v7.Location), v3.VertexIndex, v7.VertexIndex, new Interval(0, 1));

            // ★ [2026-06-27修复] 每个面使用环路顶点序列创建trim，确保CCW方向（从外法线方向看）
            // 关键：不再使用edge原始方向，而是根据环路需要决定trim方向（reversed参数）
            // 底面(Z-): v0→v1→v2→v3→v0，法线(0,0,-1)，从下方看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(0, 0, -hd), new Vector3d(0, 0, -1),
                new[] { v0, v1, v2, v3 }, new[] { e01, e12, e23, e30 }, _allFalseReversed);
            // 顶面(Z+): v4→v5→v6→v7→v4，法线(0,0,+1)，从上方看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(0, 0, hd), new Vector3d(0, 0, 1),
                new[] { v4, v5, v6, v7 }, new[] { e45, e56, e67, e74 }, _allFalseReversed);
            // 前面(Y-): v0→v1→v5→v4→v0，法线(0,-1,0)，从-Y方向看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(0, -hh, 0), new Vector3d(0, -1, 0),
                new[] { v0, v1, v5, v4 }, new[] { e01, e15, e45, e04 }, _frontBackReversed);
            // 后面(Y+): v3→v2→v6→v7→v3，法线(0,1,0)，从+Y方向看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(0, hh, 0), new Vector3d(0, 1, 0),
                new[] { v3, v2, v6, v7 }, new[] { e23, e26, e67, e37 }, _leftRightReversed1);
            // 左面(X-): v3→v0→v4→v7→v3，法线(-1,0,0)，从-X方向看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(-hw, 0, 0), new Vector3d(-1, 0, 0),
                new[] { v3, v0, v4, v7 }, new[] { e30, e04, e74, e37 }, _leftRightReversed2);
            // 右面(X+): v1→v2→v6→v5→v1，法线(1,0,0)，从+X方向看CCW
            CreateBoxFaceFromVertices(brep, new Point3d(hw, 0, 0), new Vector3d(1, 0, 0),
                new[] { v1, v2, v6, v5 }, new[] { e12, e26, e56, e15 }, _leftRightReversed2);

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建立方体的一个面（使用环路顶点序列确保CCW方向）
        /// <para>★ [2026-06-27新增] 替代旧CreateBoxFace，解决trim方向不一致导致自交Ngon的问题</para>
        /// <para>关键改进：根据环路顶点序列(v0→v1→v2→v3)和每条边的方向决定trim的reversed参数</para>
        /// <para>当环路方向与edge方向一致时reversed=false，相反时reversed=true</para>
        /// </summary>
        /// <param name="brep">Brep对象</param>
        /// <param name="center">面中心</param>
        /// <param name="normal">面法线（朝外）</param>
        /// <param name="loopVertices">环路顶点序列（CCW方向，从外法线方向看）</param>
        /// <param name="loopEdges">环路对应的边序列</param>
        /// <param name="edgeReversed">每条边是否需要反转方向（环路方向与edge方向是否相反）</param>
        private static void CreateBoxFaceFromVertices(Brep brep, Point3d center, Vector3d normal,
            BrepVertex[] loopVertices, BrepEdge[] loopEdges, bool[] edgeReversed)
        {
            Plane plane = new Plane(center, normal);

            // 计算PlaneSurface的参数域范围
            double minU = double.MaxValue, maxU = double.MinValue;
            double minV = double.MaxValue, maxV = double.MinValue;
            foreach (var vtx in loopVertices)
            {
                var uv = ProjectToPlaneUV(plane, vtx.Location);
                minU = Math.Min(minU, uv.U);
                maxU = Math.Max(maxU, uv.U);
                minV = Math.Min(minV, uv.V);
                maxV = Math.Max(maxV, uv.V);
            }
            double eps = 1e-10;
            var uDomain = new Interval(minU - eps, maxU + eps);
            var vDomain = new Interval(minV - eps, maxV + eps);

            PlaneSurface planeSurface = new PlaneSurface(plane, uDomain, vDomain);
            BrepFace face = brep.AddFace(planeSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            // ★ 关键修复：使用环路顶点序列的UV坐标创建trim，而不是edge的StartVertex/EndVertex
            for (int i = 0; i < loopEdges.Length; i++)
            {
                Point3d start3d = loopVertices[i].Location;
                Point3d end3d = loopVertices[(i + 1) % loopVertices.Length].Location;

                Point2d startUV = ProjectToPlaneUV(plane, start3d);
                Point2d endUV = ProjectToPlaneUV(plane, end3d);

                LineCurve trimCurve2d = new LineCurve(
                    new Point3d(startUV.U, startUV.V, 0),
                    new Point3d(endUV.U, endUV.V, 0)
                );
                brep.AddTrim(loopEdges[i].EdgeIndex, loop.LoopIndex, trimCurve2d, edgeReversed[i]);
            }
        }

        /// <summary>
        /// 将3D点投影到平面的UV参数空间
        /// u = (P - Origin) · XAxis, v = (P - Origin) · YAxis
        /// </summary>
        private static Point2d ProjectToPlaneUV(Plane plane, Point3d point)
        {
            Vector3d offset = point - plane.Origin;
            double u = Vector3d.DotProduct(offset, plane.XAxis);
            double v = Vector3d.DotProduct(offset, plane.YAxis);
            return new Point2d(u, v);
        }

        /// <summary>
        /// 创建球体Brep
        /// <para>★ [2026-06-27重构] 完整重写，参考OCCT BRepPrim_OneAxis + Geom_SphericalSurface</para>
        /// <para>重构原因（原实现存在3个缺陷）：</para>
        /// <para>1. 未设置 IsRational=true，导致 NurbsSurface.IsSphere 返回 false，</para>
        /// <para>   BrepMesher.MeshSphereFace 专用路径无法触发，回退到通用NURBS采样，</para>
        /// <para>   极点处产生退化四边形形成"花瓣/双叶草"轮廓</para>
        /// <para>2. 节点向量内部节点重数为2（C0连续），导致90°弧段之间产生可见折痕</para>
        /// <para>3. 拓扑冗余：每段创建独立退化边（4对南北极退化边共8条），</para>
        /// <para>   应为OCCT标准：1面+1接缝边+2退化边+2极点顶点</para>
        /// <para>重构方案：</para>
        /// <para>· 复用 NurbsSurface.CreateFromSphere（已正确设置IsRational、标准化节点、双有理权重）</para>
        /// <para>· OCCT标准最小拓扑：1 Face + 1 Outer Loop + 4 Trim</para>
        /// <para>· 接缝边共享：U=0 与 U=2π 共享同一条 3D 子午线弧（南极→北极）</para>
        /// <para>· 极点退化边：南北极各1条，整周U共享</para>
        /// <para>参考：</para>
        /// <para>· OCCT BRepPrim_OneAxis::MakeEmptyLateralFace + CompleteSphere</para>
        /// <para>· OCCT Geom_SphericalSurface: U∈[0,2π]闭合周期, V∈[-π/2,+π/2]开放</para>
        /// <para>· The NURBS Book 第7章 球面NURBS表示（双有理张量积）</para>
        /// <para>· GShark NurbsSurface.Revolved (Algorithm A8.1)</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="radius">球体半径</param>
        /// <returns>球体Brep</returns>
        public static Brep CreateSphere(IPrecisionContext precision, double radius)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0)
                throw new ArgumentException("球体半径必须为正数");

            Brep brep = new();

            // 球心在原点（标准数学定义），Brep.CreateFromSphere负责定位
            var sphere = new Sphere(Point3d.Origin, radius);
            var nurbsSurface = NurbsSurface.CreateFromSphere(sphere);

            BrepFace face = brep.AddFace(nurbsSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            // OCCT标准拓扑：2极点顶点 + 1接缝边 + 2退化边
            Point3d northPole = new Point3d(0, 0, radius);
            Point3d southPole = new Point3d(0, 0, -radius);

            BrepVertex vNorth = brep.AddVertex(northPole);
            BrepVertex vSouth = brep.AddVertex(southPole);

            // 接缝边：U=0与U=2π共享，3D曲线为U=0处子午线半圆弧（南极→北极）
            var meridianPlane = new Plane(Point3d.Origin, Vector3d.XAxis, Vector3d.ZAxis);
            var seamArc = new Arc(meridianPlane, radius, new Interval(-Math.PI / 2, Math.PI / 2));
            BrepEdge seamEdge = brep.AddEdge(
                NurbsCurve.CreateFromArc(seamArc),
                vSouth.VertexIndex, vNorth.VertexIndex,
                new Interval(0, 1));

            // 北极退化边：V=0（北极）所有U值收缩到同一点
            BrepEdge northDegenEdge = brep.AddEdge(
                new LineCurve(northPole, northPole),
                vNorth.VertexIndex, vNorth.VertexIndex,
                new Interval(0, 1));

            // 南极退化边：V=1（南极）所有U值收缩到同一点
            BrepEdge southDegenEdge = brep.AddEdge(
                new LineCurve(southPole, southPole),
                vSouth.VertexIndex, vSouth.VertexIndex,
                new Interval(0, 1));

            // Trim环路：UV参数域[0,1]×[0,1]中CCW方向（从外法线方向看）
            // 环路顺序：(0,0)→(1,0)→(1,1)→(0,1)→(0,0)
            // 即 北极退化trim → 接缝U=1侧trim → 南极退化trim → 接缝U=0侧trim

            // 北极退化trim：V=0, U:0→1，对应北极退化边
            brep.AddTrim(northDegenEdge.EdgeIndex, loop.LoopIndex,
                new LineCurve(new Point3d(0, 0, 0), new Point3d(1, 0, 0)), false);

            // 接缝U=1侧trim：U=1, V:0→1，3D方向为北极→南极，与接缝边方向（南极→北极）相反
            brep.AddTrim(seamEdge.EdgeIndex, loop.LoopIndex,
                new LineCurve(new Point3d(1, 0, 0), new Point3d(1, 1, 0)), true);

            // 南极退化trim：V=1, U:1→0，对应南极退化边
            brep.AddTrim(southDegenEdge.EdgeIndex, loop.LoopIndex,
                new LineCurve(new Point3d(1, 1, 0), new Point3d(0, 1, 0)), false);

            // 接缝U=0侧trim：U=0, V:1→0，3D方向为南极→北极，与接缝边方向一致
            brep.AddTrim(seamEdge.EdgeIndex, loop.LoopIndex,
                new LineCurve(new Point3d(0, 1, 0), new Point3d(0, 0, 0)), false);

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建圆柱体Brep
        /// <para>★ [2026-06-27重构] 复用NurbsSurface.CreateFromCylinder，修正NURBS构造bug</para>
        /// <para>使用NURBS曲面精确表示圆柱侧面：U=2有理二次圆，V=1直线（拉伸）</para>
        /// <para>OCCT标准拓扑：1侧面+1外环+3边(底圆+顶圆+seam母线)+4Trim+2封盖</para>
        /// <para>参考The NURBS Book第7章圆柱NURBS表示，对标OCCT BRepPrimAPI_MakeCylinder</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="radius">圆柱半径</param>
        /// <param name="height">圆柱高度</param>
        /// <param name="capBottom">是否创建底面封盖，默认true</param>
        /// <param name="capTop">是否创建顶面封盖，默认true</param>
        /// <returns>圆柱体Brep</returns>
        public static Brep CreateCylinder(IPrecisionContext precision, double radius, double height, bool capBottom = true, bool capTop = true)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0 || height <= 0)
                throw new ArgumentException("圆柱体半径和高度必须为正数");

            Brep brep = new();

            // ★ [2026-06-27修复] 以原点为中心（标准数学定义），Brep.CreateFromCylinder负责定位
            // 底面在Z=-height/2，顶面在Z=+height/2
            double halfHeight = height / 2.0;
            Point3d bottomCenter = new Point3d(0, 0, -halfHeight);
            Point3d topCenter = new Point3d(0, 0, halfHeight);
            Plane bottomPlane = new Plane(bottomCenter, Vector3d.ZAxis);
            Circle bottomCircle = new Circle(bottomPlane, radius);

            // 复用NurbsSurface.CreateFromCylinder生成标准NURBS圆柱面
            // 控制点在切线交点，权重cos(π/4)=√2/2，节点向量[0,1]标准化，IsRational=true
            Cylinder cylinder = new Cylinder(bottomCircle, 0, height);
            NurbsSurface sideSurface = NurbsSurface.CreateFromCylinder(cylinder);

            BrepFace sideFace = brep.AddFace(sideSurface);
            BrepLoop sideLoop = brep.AddLoop(sideFace.FaceIndex);
            sideLoop.LoopType = BrepLoopType.Outer;

            // Seam点：底面圆(1,0)方向点和顶面圆(1,0)方向点
            Point3d seamBottom = new Point3d(radius, 0, -halfHeight);
            Point3d seamTop = new Point3d(radius, 0, halfHeight);
            BrepVertex vBottom = brep.AddVertex(seamBottom);
            BrepVertex vTop = brep.AddVertex(seamTop);

            // 边1：底面整圆（闭合，起点=终点）
            var bottomCircleNurbs = NurbsCurve.CreateFromCircle(bottomCircle);
            BrepEdge eBottom = brep.AddEdge(bottomCircleNurbs, vBottom.VertexIndex, vBottom.VertexIndex, new Interval(0, 1));

            // 边2：顶面整圆（闭合，起点=终点）
            Circle topCircleGeom = new Circle(new Plane(topCenter, Vector3d.ZAxis), radius);
            var topCircleNurbs = NurbsCurve.CreateFromCircle(topCircleGeom);
            BrepEdge eTop = brep.AddEdge(topCircleNurbs, vTop.VertexIndex, vTop.VertexIndex, new Interval(0, 1));

            // 边3：Seam母线（直线，从底seam点到顶seam点）
            BrepEdge eSeam = brep.AddEdge(new LineCurve(seamBottom, seamTop), vBottom.VertexIndex, vTop.VertexIndex, new Interval(0, 1));

            // Trim环路：UV参数域[0,1]×[0,1]中CCW方向（从外法线方向看）
            // 顺序：(0,0)→(1,0) [底圆] → (1,1) [seam右侧] → (0,1) [顶圆反向] → (0,0) [seam左侧]

            // 底圆Trim：V=0, U:0→1，3D方向与底圆NURBS方向(t:0→1)一致
            brep.AddTrim(eBottom.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(0, 0, 0), new Point3d(1, 0, 0)), false);

            // Seam右侧Trim：U=1, V:0→1，3D方向底→顶，与eSeam方向(vBottom→vTop)一致
            brep.AddTrim(eSeam.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(1, 0, 0), new Point3d(1, 1, 0)), false);

            // 顶圆Trim：V=1, U:1→0，3D方向与顶圆NURBS方向(t:1→0即反向)相反
            brep.AddTrim(eTop.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(1, 1, 0), new Point3d(0, 1, 0)), true);

            // Seam左侧Trim：U=0, V:1→0，3D方向顶→底，与eSeam方向(vBottom→vTop)相反
            brep.AddTrim(eSeam.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(0, 1, 0), new Point3d(0, 0, 0)), true);

            if (capBottom)
                CreateDiskFace(brep, -halfHeight, new Vector3d(0, 0, -1), radius);
            if (capTop)
                CreateDiskFace(brep, halfHeight, new Vector3d(0, 0, 1), radius);

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建圆柱体的圆盘面
        /// <para>★ [2026-06-25修复] 使用圆周细分点替代4个正方形顶点</para>
        /// <para>修复前：仅4个trim顶点（0°/90°/180°/270°），BrepMesher采样PlaneSurface整个参数域产生正方形底面</para>
        /// <para>修复后：使用diskSegments个细分点（默认16），trim曲线在UV空间中更精确地近似圆形边界</para>
        /// <para>同时BrepMesher对平面面使用三角扇网格化，直接生成圆形底面</para>
        /// </summary>
        private static void CreateDiskFace(Brep brep, double z, Vector3d normal, double radius, int diskSegments = 16)
        {
            Point3d center = new Point3d(0, 0, z);
            Plane plane = new Plane(center, normal);
            PlaneSurface planeSurface = new PlaneSurface(plane, new Interval(-radius, radius), new Interval(-radius, radius));
            BrepFace face = brep.AddFace(planeSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            // ★ [2026-06-25修复] 使用diskSegments个细分点替代4个正方形顶点
            // 在圆周上均匀分布diskSegments个点，使trim曲线在UV空间中近似圆形
            // 这些点替代原来仅4个的vertices列表，避免正方形底面
            List<int> diskVertices = new(diskSegments);
            for (int i = 0; i < diskSegments; i++)
            {
                double angle = 2.0 * Math.PI * i / diskSegments;
                double x = radius * Math.Cos(angle);
                double y = radius * Math.Sin(angle);
                BrepVertex dv = brep.AddVertex(new Point3d(x, y, z));
                diskVertices.Add(dv.VertexIndex);
            }

            for (int i = 0; i < diskVertices.Count; i++)
            {
                int next = (i + 1) % diskVertices.Count;
                Point3d v0 = brep.Vertices[diskVertices[i]].Location;
                Point3d v1 = brep.Vertices[diskVertices[next]].Location;

                BrepEdge edge = brep.AddEdge(new LineCurve(v0, v1), diskVertices[i], diskVertices[next], new Interval(0, 1));

                Point2d uv0 = ProjectToPlaneUV(plane, v0);
                Point2d uv1 = ProjectToPlaneUV(plane, v1);

                LineCurve trimCurve2d = new LineCurve(
                    new Point3d(uv0.U, uv0.V, 0),
                    new Point3d(uv1.U, uv1.V, 0)
                );
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, trimCurve2d, false);
            }
        }

        /// <summary>
        /// 创建圆锥体Brep
        /// <para>★ [2026-06-27重构] 复用NurbsSurface.CreateFromCone，修正NURBS构造bug</para>
        /// <para>使用NURBS曲面精确表示圆锥侧面：U=2有理二次圆，V=1直线（收敛到锥顶）</para>
        /// <para>OCCT标准拓扑：1侧面+1外环+3边(底圆+seam母线+退化顶边)+4Trim+1封盖</para>
        /// <para>参考The NURBS Book第7章圆锥NURBS表示，对标OCCT BRepPrimAPI_MakeCone</para>
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="radius">底面半径</param>
        /// <param name="height">高度</param>
        /// <param name="capBase">是否创建底面封盖，默认true</param>
        /// <returns>圆锥体Brep</returns>
        public static Brep CreateCone(IPrecisionContext precision, double radius, double height, bool capBase = true)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (radius <= 0 || height <= 0)
                throw new ArgumentException("圆锥体半径和高度必须为正数");

            Brep brep = new();
            // ★ [2026-06-27修复] 以原点为中心（标准数学定义），Brep.CreateFromCone负责定位
            double halfHeight = height / 2.0;
            Point3d apex = new Point3d(0, 0, halfHeight);
            Point3d baseCenter = new Point3d(0, 0, -halfHeight);

            // 复用NurbsSurface.CreateFromCone生成标准NURBS圆锥面
            Plane basePlane = new Plane(baseCenter, Vector3d.ZAxis);
            Cone cone = new Cone(basePlane, height, radius);
            NurbsSurface sideSurface = NurbsSurface.CreateFromCone(cone);

            BrepFace sideFace = brep.AddFace(sideSurface);
            BrepLoop sideLoop = brep.AddLoop(sideFace.FaceIndex);
            sideLoop.LoopType = BrepLoopType.Outer;

            // Seam点：底面圆(1,0)方向点
            Point3d seamBase = new Point3d(radius, 0, -halfHeight);
            BrepVertex vBase = brep.AddVertex(seamBase);
            BrepVertex vApex = brep.AddVertex(apex);

            // 边1：底面整圆（闭合，起点=终点）
            Circle baseCircleGeom = new Circle(new Plane(baseCenter, Vector3d.ZAxis), radius);
            var baseCircleNurbs = NurbsCurve.CreateFromCircle(baseCircleGeom);
            BrepEdge eBase = brep.AddEdge(baseCircleNurbs, vBase.VertexIndex, vBase.VertexIndex, new Interval(0, 1));

            // 边2：Seam母线（直线，从底seam点到锥顶）
            BrepEdge eSeam = brep.AddEdge(new LineCurve(seamBase, apex), vBase.VertexIndex, vApex.VertexIndex, new Interval(0, 1));

            // 边3：锥顶退化边（零长度，V=1处曲面退化为单点）
            BrepEdge eApex = brep.AddEdge(new LineCurve(apex, apex), vApex.VertexIndex, vApex.VertexIndex, new Interval(0, 1));

            // Trim环路：UV参数域[0,1]×[0,1]中CCW方向（从外法线方向看）
            // 顺序：(0,0)→(1,0) [底圆] → (1,1) [seam右侧] → (0,1) [锥顶退化] → (0,0) [seam左侧]

            // 底圆Trim：V=0, U:0→1，3D方向与底圆NURBS方向(t:0→1)一致
            brep.AddTrim(eBase.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(0, 0, 0), new Point3d(1, 0, 0)), false);

            // Seam右侧Trim：U=1, V:0→1，3D方向底→锥顶，与eSeam方向(vBase→vApex)一致
            brep.AddTrim(eSeam.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(1, 0, 0), new Point3d(1, 1, 0)), false);

            // 锥顶退化Trim：V=1, U:1→0，对应锥顶退化边
            brep.AddTrim(eApex.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(1, 1, 0), new Point3d(0, 1, 0)), false);

            // Seam左侧Trim：U=0, V:1→0，3D方向锥顶→底，与eSeam方向(vBase→vApex)相反
            brep.AddTrim(eSeam.EdgeIndex, sideLoop.LoopIndex,
                new LineCurve(new Point3d(0, 1, 0), new Point3d(0, 0, 0)), true);

            if (capBase)
                CreateDiskFace(brep, -halfHeight, new Vector3d(0, 0, -1), radius);

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建圆环体Brep
        /// <para>使用NURBS曲面精确表示圆环面</para>
        /// 参考OCCT BRepPrim_Torus（旋转体架构）和Convert_TorusToBSplineSurface
        /// 完整圆环体拓扑：1面1环，U/V各4段seam边，8个seam顶点
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="majorRadius">主半径（圆环中心轴到管截面中心的距离）</param>
        /// <param name="minorRadius">次半径（管截面半径）</param>
        /// <returns>圆环体Brep</returns>
        public static Brep CreateTorus(IPrecisionContext precision, double majorRadius, double minorRadius)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (majorRadius <= 0)
                throw new ArgumentException("圆环体主半径必须为正数", nameof(majorRadius));
            if (minorRadius <= 0)
                throw new ArgumentException("圆环体次半径必须为正数", nameof(minorRadius));
            if (minorRadius >= majorRadius)
                throw new ArgumentException("圆环体次半径必须小于主半径", nameof(minorRadius));

            Brep brep = new();

            // 使用NurbsSurface.CreateFromTorus创建精确NURBS圆环面
            // ★ [2026-06-27修复] 中心在原点（标准数学定义），Brep.CreateFromTorus负责定位
            // 修复前：torusPlane原点在(0,0,minorRadius)导致位置偏移
            // 修复后：Torus(Plane.WorldXY,...)中心在原点，底部在Z=-minorRadius
            Torus torusValue = new(Plane.WorldXY, majorRadius, minorRadius);
            NurbsSurface nurbsSurface = NurbsSurface.CreateFromTorus(torusValue);

            BrepFace face = brep.AddFace(nurbsSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            // 圆环面的参数域：U [0,1]（绕主轴），V [0,1]（绕管截面）
            // NurbsSurface.CreateFromTorus使用切线交点法，90°弧段重复节点，参数域为[0,1]
            // 4段U seam在 u=0, 0.25, 0.5, 0.75 处
            // 4段V seam在 v=0, 0.25, 0.5, 0.75 处

            int segments = 4;
            double uStep = 1.0 / segments;
            double vStep = 1.0 / segments;

            // 创建seam顶点：U方向4个角度 × V方向4个角度 = 16个顶点
            // 但由于圆环闭合，U=0和U=1共享顶点，V=0和V=1共享顶点
            // 实际独立顶点 = 4(U) × 4(V) = 16个
            int[,] vertexIndices = new int[segments, segments];

            for (int i = 0; i < segments; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    double u = i * uStep;
                    double v = j * vStep;
                    Point3d pt = torusValue.PointAt(u * 2.0 * Math.PI, v * 2.0 * Math.PI);
                    BrepVertex vtx = brep.AddVertex(pt);
                    vertexIndices[i, j] = vtx.VertexIndex;
                }
            }

            // 创建边和修剪曲线
            // 每个面片(i,j)有4条边：底边(U方向)、右边(V方向)、顶边(U方向)、左边(V方向)
            // U方向边连接 (i,j)→(i+1,j)，V方向边连接 (i,j)→(i,j+1)
            // 由于闭合，i+1 mod segments, j+1 mod segments

            // 先创建所有水平边（U方向，沿主圆方向）
            // 使用NURBS圆弧等参线替代直线段，保证边精确贴合圆环面
            // 对标 OCCT BRep_TEdge + Geom_TrimmedCurve(Geom_Circle) 的精确表达
            int[,] uEdgeIndices = new int[segments, segments];
            for (int j = 0; j < segments; j++)
            {
                // U方向等参线所在平面：平行于XY平面，高度z = r*sin(v_j*2π)
                double vAngle = j * vStep * 2.0 * Math.PI;
                double zHeight = minorRadius * Math.Sin(vAngle);
                double ringRadius = majorRadius + minorRadius * Math.Cos(vAngle);
                Plane uPlane = new(new Point3d(0, 0, zHeight), Vector3d.XAxis, Vector3d.YAxis);

                for (int i = 0; i < segments; i++)
                {
                    int nextI = (i + 1) % segments;
                    double uStart = i * uStep * 2.0 * Math.PI;
                    double uEnd = (i + 1) * uStep * 2.0 * Math.PI;

                    // 创建90°圆弧NURBS曲线（主圆方向等参线段）
                    Arc uArc = new(uPlane, ringRadius, new Interval(uStart, uEnd));
                    NurbsCurve uCurve = NurbsCurve.CreateFromArc(uArc);

                    BrepEdge edge = brep.AddEdge(
                        uCurve,
                        vertexIndices[i, j],
                        vertexIndices[nextI, j],
                        uCurve.Domain);
                    uEdgeIndices[i, j] = edge.EdgeIndex;
                }
            }

            // 创建所有垂直边（V方向，沿管截面方向）
            // 使用NURBS圆弧等参线替代直线段，保证边精确贴合圆环面
            int[,] vEdgeIndices = new int[segments, segments];
            for (int i = 0; i < segments; i++)
            {
                // V方向等参线所在平面：包含Z轴和径向方向
                double uAngle = i * uStep * 2.0 * Math.PI;
                Point3d tubeCenter = new(majorRadius * Math.Cos(uAngle), majorRadius * Math.Sin(uAngle), 0);
                Vector3d radialDir = new(Math.Cos(uAngle), Math.Sin(uAngle), 0);
                Plane vPlane = new(tubeCenter, radialDir, Vector3d.ZAxis);

                for (int j = 0; j < segments; j++)
                {
                    int nextJ = (j + 1) % segments;
                    double vStart = j * vStep * 2.0 * Math.PI;
                    double vEnd = (j + 1) * vStep * 2.0 * Math.PI;

                    // 创建90°圆弧NURBS曲线（管截面方向等参线段）
                    Arc vArc = new(vPlane, minorRadius, new Interval(vStart, vEnd));
                    NurbsCurve vCurve = NurbsCurve.CreateFromArc(vArc);

                    BrepEdge edge = brep.AddEdge(
                        vCurve,
                        vertexIndices[i, j],
                        vertexIndices[i, nextJ],
                        vCurve.Domain);
                    vEdgeIndices[i, j] = edge.EdgeIndex;
                }
            }

            // 为每个面片添加4条修剪曲线（2D参数域中的线段）
            for (int i = 0; i < segments; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int nextI = (i + 1) % segments;
                    int nextJ = (j + 1) % segments;

                    double u0 = i * uStep;
                    double u1 = (i + 1) * uStep;
                    double v0 = j * vStep;
                    double v1 = (j + 1) * vStep;

                    // 底边：从(u0,v0)到(u1,v0) — U方向
                    brep.AddTrim(uEdgeIndices[i, j], loop.LoopIndex,
                        new LineCurve(new Point3d(u0, v0, 0), new Point3d(u1, v0, 0)), false);

                    // 右边：从(u1,v0)到(u1,v1) — V方向
                    brep.AddTrim(vEdgeIndices[nextI, j], loop.LoopIndex,
                        new LineCurve(new Point3d(u1, v0, 0), new Point3d(u1, v1, 0)), false);

                    // 顶边：从(u1,v1)到(u0,v1) — U方向（反向）
                    brep.AddTrim(uEdgeIndices[i, nextJ], loop.LoopIndex,
                        new LineCurve(new Point3d(u1, v1, 0), new Point3d(u0, v1, 0)), true);

                    // 左边：从(u0,v1)到(u0,v0) — V方向（反向）
                    brep.AddTrim(vEdgeIndices[i, j], loop.LoopIndex,
                        new LineCurve(new Point3d(u0, v1, 0), new Point3d(u0, v0, 0)), true);
                }
            }

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建楔体Brep（三棱柱）
        /// 对标Rhino Wedge命令
        /// 底面中心在原点，沿X方向宽度、Y方向深度、Z方向高度
        /// 6个顶点、9条边、5个面（底面、前面、后面、左面、斜面）
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="width">宽度（X方向）</param>
        /// <param name="depth">深度（Y方向）</param>
        /// <param name="height">高度（Z方向）</param>
        /// <returns>楔体Brep</returns>
        public static Brep CreateWedge(IPrecisionContext precision, double width, double depth, double height)
        {
            ArgumentNullException.ThrowIfNull(precision);
            if (width <= 0 || depth <= 0 || height <= 0)
                throw new ArgumentException("楔体尺寸必须为正数");

            Brep brep = new();

            double hw = width / 2.0;
            double hd = depth / 2.0;

            // 6个顶点
            // 底面4个顶点
            BrepVertex v0 = brep.AddVertex(new Point3d(-hw, -hd, 0));  // 底面左前
            BrepVertex v1 = brep.AddVertex(new Point3d(hw, -hd, 0));   // 底面右前
            BrepVertex v2 = brep.AddVertex(new Point3d(hw, hd, 0));    // 底面右后
            BrepVertex v3 = brep.AddVertex(new Point3d(-hw, hd, 0));   // 底面左后
            // 顶面2个顶点（左侧）
            BrepVertex v4 = brep.AddVertex(new Point3d(-hw, -hd, height)); // 顶面左前
            BrepVertex v5 = brep.AddVertex(new Point3d(-hw, hd, height));  // 顶面左后

            // 9条边
            // 底面4条边
            BrepEdge e0 = brep.AddEdge(new LineCurve(v0.Location, v1.Location), v0.VertexIndex, v1.VertexIndex, new Interval(0, 1));
            BrepEdge e1 = brep.AddEdge(new LineCurve(v1.Location, v2.Location), v1.VertexIndex, v2.VertexIndex, new Interval(0, 1));
            BrepEdge e2 = brep.AddEdge(new LineCurve(v2.Location, v3.Location), v2.VertexIndex, v3.VertexIndex, new Interval(0, 1));
            BrepEdge e3 = brep.AddEdge(new LineCurve(v3.Location, v0.Location), v3.VertexIndex, v0.VertexIndex, new Interval(0, 1));
            // 左面2条竖边
            BrepEdge e4 = brep.AddEdge(new LineCurve(v0.Location, v4.Location), v0.VertexIndex, v4.VertexIndex, new Interval(0, 1));
            BrepEdge e5 = brep.AddEdge(new LineCurve(v3.Location, v5.Location), v3.VertexIndex, v5.VertexIndex, new Interval(0, 1));
            // 顶面1条边
            BrepEdge e6 = brep.AddEdge(new LineCurve(v4.Location, v5.Location), v4.VertexIndex, v5.VertexIndex, new Interval(0, 1));
            // 斜面2条边
            BrepEdge e7 = brep.AddEdge(new LineCurve(v1.Location, v4.Location), v1.VertexIndex, v4.VertexIndex, new Interval(0, 1));
            BrepEdge e8 = brep.AddEdge(new LineCurve(v2.Location, v5.Location), v2.VertexIndex, v5.VertexIndex, new Interval(0, 1));

            // 5个面
            // 底面 (v0→v1→v2→v3→v0)，法线(0,0,-1)
            CreateBoxFaceFromVertices(brep, new Point3d(0, 0, 0), new Vector3d(0, 0, -1),
                new[] { v0, v1, v2, v3 }, new[] { e0, e1, e2, e3 }, _allFalseReversed);
            // 前面 (v0-v1-v4) 三角形
            CreateWedgeTriangleFace(brep, v0.Location, v1.Location, v4.Location, new[] { e0, e7, e4 });
            // 后面 (v3-v2-v5) 三角形
            CreateWedgeTriangleFace(brep, v3.Location, v2.Location, v5.Location, new[] { e2, e8, e5 });
            // 左面 (v0→v3→v5→v4→v0)，法线(-1,0,0)
            CreateBoxFaceFromVertices(brep, new Point3d(-hw, 0, height / 2), new Vector3d(-1, 0, 0),
                new[] { v0, v3, v5, v4 }, new[] { e3, e5, e6, e4 }, _wedgeBottomReversed);
            // 斜面 (v1-v2-v5-v4) 矩形，e6方向(v4→v5)与斜面方向(v5→v4)相反，使用isReversed
#pragma warning disable CA1861 // 数组参数每次调用时创建，但内容动态变化无法改为static readonly
            CreateWedgeQuadFaceWithReverse(brep, v1.Location, v2.Location, v5.Location, v4.Location,
                new[] { e1, e8, e6, e7 }, new[] { false, false, true, false });
#pragma warning restore CA1861

            ApplyPrecision(brep, precision);
            return brep;
        }

        /// <summary>
        /// 创建楔体的三角形面
        /// </summary>
        private static void CreateWedgeTriangleFace(Brep brep, Point3d p0, Point3d p1, Point3d p2, BrepEdge[] edges)
        {
            Vector3d normal = Vector3d.CrossProduct(p1 - p0, p2 - p0).Normalized;
            Point3d center = new Point3d((p0.X + p1.X + p2.X) / 3, (p0.Y + p1.Y + p2.Y) / 3, (p0.Z + p1.Z + p2.Z) / 3);
            Plane plane = new Plane(center, normal);

            // ★ [2026-06-24修复] 计算修剪曲线的UV范围，使PlaneSurface域匹配实际面尺寸
            // 修复前：硬编码Interval(-1,1)导致BrepMesher只采样2x2单位正方形
            double minU = double.MaxValue, maxU = double.MinValue;
            double minV = double.MaxValue, maxV = double.MinValue;
            foreach (var edge in edges)
            {
                var startPt = brep.Vertices[edge.StartVertex].Location;
                var endPt = brep.Vertices[edge.EndVertex].Location;
                var startUV = ProjectToPlaneUV(plane, startPt);
                var endUV = ProjectToPlaneUV(plane, endPt);
                minU = Math.Min(Math.Min(minU, startUV.U), endUV.U);
                maxU = Math.Max(Math.Max(maxU, startUV.U), endUV.U);
                minV = Math.Min(Math.Min(minV, startUV.V), endUV.V);
                maxV = Math.Max(Math.Max(maxV, startUV.V), endUV.V);
            }
            double eps = 1e-10;
            var uDomain = new Interval(minU - eps, maxU + eps);
            var vDomain = new Interval(minV - eps, maxV + eps);

            PlaneSurface planeSurface = new PlaneSurface(plane, uDomain, vDomain);
            BrepFace face = brep.AddFace(planeSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            foreach (var edge in edges)
            {
                Point3d start3d = brep.Vertices[edge.StartVertex].Location;
                Point3d end3d = brep.Vertices[edge.EndVertex].Location;
                Point2d startUV = ProjectToPlaneUV(plane, start3d);
                Point2d endUV = ProjectToPlaneUV(plane, end3d);
                LineCurve trimCurve2d = new LineCurve(
                    new Point3d(startUV.U, startUV.V, 0),
                    new Point3d(endUV.U, endUV.V, 0));
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, trimCurve2d, false);
            }
        }

        /// <summary>
        /// 创建楔体的四边形面（支持边方向反转）
        /// </summary>
        private static void CreateWedgeQuadFaceWithReverse(Brep brep, Point3d p0, Point3d p1, Point3d p2, Point3d p3, BrepEdge[] edges, bool[] reverses)
        {
            Vector3d normal = Vector3d.CrossProduct(p1 - p0, p3 - p0).Normalized;
            Point3d center = new Point3d((p0.X + p1.X + p2.X + p3.X) / 4, (p0.Y + p1.Y + p2.Y + p3.Y) / 4, (p0.Z + p1.Z + p2.Z + p3.Z) / 4);
            Plane plane = new Plane(center, normal);

            // ★ [2026-06-24修复] 计算修剪曲线的UV范围，使PlaneSurface域匹配实际面尺寸
            double minU = double.MaxValue, maxU = double.MinValue;
            double minV = double.MaxValue, maxV = double.MinValue;
            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i];
                bool isReversed = reverses[i];
                var startPt = isReversed ? brep.Vertices[edge.EndVertex].Location : brep.Vertices[edge.StartVertex].Location;
                var endPt = isReversed ? brep.Vertices[edge.StartVertex].Location : brep.Vertices[edge.EndVertex].Location;
                var startUV = ProjectToPlaneUV(plane, startPt);
                var endUV = ProjectToPlaneUV(plane, endPt);
                minU = Math.Min(Math.Min(minU, startUV.U), endUV.U);
                maxU = Math.Max(Math.Max(maxU, startUV.U), endUV.U);
                minV = Math.Min(Math.Min(minV, startUV.V), endUV.V);
                maxV = Math.Max(Math.Max(maxV, startUV.V), endUV.V);
            }
            double eps = 1e-10;
            var uDomain = new Interval(minU - eps, maxU + eps);
            var vDomain = new Interval(minV - eps, maxV + eps);

            PlaneSurface planeSurface = new PlaneSurface(plane, uDomain, vDomain);
            BrepFace face = brep.AddFace(planeSurface);
            BrepLoop loop = brep.AddLoop(face.FaceIndex);
            loop.LoopType = BrepLoopType.Outer;

            for (int i = 0; i < edges.Length; i++)
            {
                var edge = edges[i];
                bool isReversed = reverses[i];
                Point3d start3d = isReversed ? brep.Vertices[edge.EndVertex].Location : brep.Vertices[edge.StartVertex].Location;
                Point3d end3d = isReversed ? brep.Vertices[edge.StartVertex].Location : brep.Vertices[edge.EndVertex].Location;
                Point2d startUV = ProjectToPlaneUV(plane, start3d);
                Point2d endUV = ProjectToPlaneUV(plane, end3d);
                LineCurve trimCurve2d = new LineCurve(
                    new Point3d(startUV.U, startUV.V, 0),
                    new Point3d(endUV.U, endUV.V, 0));
                brep.AddTrim(edge.EdgeIndex, loop.LoopIndex, trimCurve2d, isReversed);
            }
        }

        /// <summary>
        /// 从曲面创建Brep
        /// </summary>
        /// <param name="precision">精度上下文，用于几何操作的公差控制</param>
        /// <param name="surface">曲面</param>
        /// <returns>Brep</returns>
        public static Brep CreateFromSurface(IPrecisionContext precision, Surface surface)
        {
            ArgumentNullException.ThrowIfNull(precision);
            ArgumentNullException.ThrowIfNull(surface);
            return Brep.CreateFromSurface(surface);
        }

        /// <summary>
        /// 将精度上下文的绝对公差应用到Brep的所有拓扑实体（顶点/边/面）
        /// <para>NURBS几何已是数学精确表达，无需改变弧段数；</para>
        /// <para>此方法仅设置拓扑实体的Tolerance属性，用于后续布尔运算、求交等操作的公差判断。</para>
        /// <para>对标 OCCT BRep_Tool::Tolerance / Rhino BrepVertex.Tolerance 体系。</para>
        /// </summary>
        /// <param name="brep">目标Brep</param>
        /// <param name="precision">精度上下文</param>
        private static void ApplyPrecision(Brep brep, IPrecisionContext precision)
        {
            var tolerance = precision.AbsoluteTolerance;
            foreach (var vertex in brep.Vertices)
                vertex.Tolerance = tolerance;
            foreach (var edge in brep.Edges)
                edge.Tolerance = tolerance;
            foreach (var face in brep.Faces)
                face.Tolerance = tolerance;
        }

        /// <summary>
        /// 2D参数域点（UV坐标）
        /// 用于表示曲面参数空间中的点
        /// </summary>
        private readonly struct Point2d
        {
            public readonly double U;
            public readonly double V;

            public Point2d(double u, double v)
            {
                U = u;
                V = v;
            }
        }
    }
}
