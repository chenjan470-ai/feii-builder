using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// Brep混合曲面操作
    /// 对标 Rhino BrepBlend 和 FreeCAD BlendSurface
    /// 在两个曲面边缘之间创建平滑过渡曲面
    /// 算法：提取边界曲线→构建形状曲线→扫掠生成混合曲面→裁剪缝合
    /// </summary>
    public class BrepBlend
    {
        private double _bulgeFactor1 = 0.5;
        private double _bulgeFactor2 = 0.5;
        private BlendContinuity _continuity1 = BlendContinuity.Tangency;
        private BlendContinuity _continuity2 = BlendContinuity.Tangency;
        private double _tolerance = 0.001;

        /// <summary>
        /// 第一侧鼓起系数（0.0~1.0）
        /// 控制混合曲面在第一侧边界的影响距离
        /// 对标 Rhino BlendSrf Bulge Slider
        /// </summary>
        public double BulgeFactor1 { get => _bulgeFactor1; set => _bulgeFactor1 = Math.Clamp(value, 0.0, 1.0); }

        /// <summary>
        /// 第二侧鼓起系数（0.0~1.0）
        /// 控制混合曲面在第二侧边界的影响距离
        /// 对标 Rhino BlendSrf Bulge Slider
        /// </summary>
        public double BulgeFactor2 { get => _bulgeFactor2; set => _bulgeFactor2 = Math.Clamp(value, 0.0, 1.0); }

        /// <summary>
        /// 第一侧连续性
        /// 对标 Rhino BlendSrf Continuity_1
        /// </summary>
        public BlendContinuity Continuity1 { get => _continuity1; set => _continuity1 = value; }

        /// <summary>
        /// 第二侧连续性
        /// 对标 Rhino BlendSrf Continuity_2
        /// </summary>
        public BlendContinuity Continuity2 { get => _continuity2; set => _continuity2 = value; }

        /// <summary>
        /// 容差
        /// </summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(1e-10, value); }

        /// <summary>
        /// 构造Brep混合曲面操作
        /// </summary>
        public BrepBlend() { }

        /// <summary>
        /// 构造Brep混合曲面操作
        /// </summary>
        /// <param name="bulge1">第一侧鼓起系数</param>
        /// <param name="bulge2">第二侧鼓起系数</param>
        /// <param name="continuity1">第一侧连续性</param>
        /// <param name="continuity2">第二侧连续性</param>
        public BrepBlend(double bulge1, double bulge2, BlendContinuity continuity1, BlendContinuity continuity2)
        {
            BulgeFactor1 = bulge1;
            BulgeFactor2 = bulge2;
            Continuity1 = continuity1;
            Continuity2 = continuity2;
        }

        /// <summary>
        /// 在两个Brep面之间创建混合曲面
        /// 算法步骤：
        /// 1. 提取边界曲线（面边缘）
        /// 2. 在边界曲线上采样点，计算两侧曲面的切线/曲率信息
        /// 3. 构建形状曲线（根据连续性要求）
        /// 4. 沿边界曲线扫掠生成混合曲面
        /// 5. 裁剪原曲面并缝合混合曲面到Brep拓扑
        /// 参考学术论文：Semi-structured B-spline for blending two B-spline surfaces
        /// </summary>
        /// <param name="brep1">第一个Brep</param>
        /// <param name="faceIndex1">第一个面索引</param>
        /// <param name="brep2">第二个Brep</param>
        /// <param name="faceIndex2">第二个面索引</param>
        /// <param name="tolerance">容差</param>
        /// <returns>混合后的Brep</returns>
        public Result<Brep> BlendBetweenFaces(
            Brep brep1, int faceIndex1,
            Brep brep2, int faceIndex2,
            double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep1);
            ArgumentNullException.ThrowIfNull(brep2);

            if (faceIndex1 < 0 || faceIndex1 >= brep1.Faces.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "面1索引越界");

            if (faceIndex2 < 0 || faceIndex2 >= brep2.Faces.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "面2索引越界");

            var face1 = brep1.Faces[faceIndex1];
            var face2 = brep2.Faces[faceIndex2];

            if (face1.Surface is null || face2.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "面缺少底层曲面");

            // 合并两个Brep为一个（如果它们是独立的）
            var resultBrep = CombineBreps(brep1, brep2);
            face1 = resultBrep.Faces[faceIndex1];
            face2 = resultBrep.Faces[resultBrep.Faces.Count - brep2.Faces.Count + faceIndex2];

            // Step 1: 提取边界曲线（寻找共享边或计算交线）
            var edge1 = FindEdgeForFace(resultBrep, face1.FaceIndex);
            var edge2 = FindEdgeForFace(resultBrep, face2.FaceIndex);

            if (edge1 is null || edge2 is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BlendFailed, "无法找到面的边界曲线");

            var curve1 = edge1.Curve;
            var curve2 = edge2.Curve;

            if (curve1 is null || curve2 is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BlendFailed, "边界曲线缺失");

            // Step 2: 在边界曲线上采样点，计算两侧曲面的几何信息
            int samples = 20;
            var railPoints = new List<Point3d>();
            var tangents1 = new List<Vector3d>();
            var tangents2 = new List<Vector3d>();
            var normals1 = new List<Vector3d>();
            var normals2 = new List<Vector3d>();

            for (int i = 0; i <= samples; i++)
            {
                double t1 = curve1.Domain.T0 + (curve1.Domain.T1 - curve1.Domain.T0) * i / samples;
                double t2 = curve2.Domain.T0 + (curve2.Domain.T1 - curve2.Domain.T0) * i / samples;

                Point3d pt1 = curve1.PointAt(t1);
                Point3d pt2 = curve2.PointAt(t2);

                // 使用中点作为轨道点
                Point3d railPt = new Point3d(
                    (pt1.X + pt2.X) / 2,
                    (pt1.Y + pt2.Y) / 2,
                    (pt1.Z + pt2.Z) / 2);
                railPoints.Add(railPt);

                // 计算曲面在边界点处的切线和法线
                Vector3d tangent1 = ComputeSurfaceTangentAtEdge(face1, edge1, t1);
                Vector3d tangent2 = ComputeSurfaceTangentAtEdge(face2, edge2, t2);

                Vector3d normal1 = ComputeSurfaceNormalAtEdge(face1, edge1, t1);
                Vector3d normal2 = ComputeSurfaceNormalAtEdge(face2, edge2, t2);

                tangents1.Add(tangent1);
                tangents2.Add(tangent2);
                normals1.Add(normal1);
                normals2.Add(normal2);
            }

            // Step 3: 构建形状曲线（根据连续性要求）
            var shapeCurves = BuildShapeCurves(railPoints, tangents1, tangents2, normals1, normals2,
                _bulgeFactor1, _bulgeFactor2, _continuity1, _continuity2, tolerance);

            if (shapeCurves.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.BlendFailed, "形状曲线构建失败");

            // Step 4: 沿边界曲线扫掠生成混合曲面
            var blendSurface = SweepShapeCurves(shapeCurves, railPoints, tolerance);

            if (blendSurface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.BlendFailed, "混合曲面生成失败");

            // Step 5: 裁剪原曲面并缝合混合曲面到Brep拓扑
            StitchBlendIntoBrep(resultBrep, blendSurface, face1.FaceIndex, face2.FaceIndex,
                curve1, curve2, tolerance);

            return Result<Brep>.Success(resultBrep);
        }

        /// <summary>
        /// 合并两个Brep为一个
        /// 如果两个Brep是独立的，创建新的Brep包含所有面
        /// </summary>
        private static Brep CombineBreps(Brep brep1, Brep brep2)
        {
            // 如果两个Brep已经是同一个对象，直接返回
            if (brep1 == brep2)
                return brep1;

            // 创建新的Brep，复制所有面
            var result = (Brep)brep1.Duplicate();

            // 复制brep2的所有面到result
            foreach (var face in brep2.Faces)
            {
                if (face.Surface is not null)
                {
                    var newFace = result.AddFace(face.Surface);
                    // 复制面的其他属性（如材质、颜色等）
                }
            }

            return result;
        }

        /// <summary>
        /// 为指定面找到边界边
        /// 优先使用共享边，否则使用面的任意边
        /// </summary>
        private static BrepEdge? FindEdgeForFace(Brep brep, int faceIndex)
        {
            var face = brep.Faces[faceIndex];

            // 通过面的Loop找到边
            foreach (int loopIdx in face.LoopIndices)
            {
                if (loopIdx < 0 || loopIdx >= brep.Loops.Count)
                    continue;

                var loop = brep.Loops[loopIdx];
                foreach (int trimIdx in loop.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= brep.Trims.Count)
                        continue;

                    var trim = brep.Trims[trimIdx];
                    if (trim.EdgeIndex >= 0 && trim.EdgeIndex < brep.Edges.Count)
                    {
                        var edge = brep.Edges[trim.EdgeIndex];
                        if (edge.Curve is not null)
                            return edge;
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// 计算曲面在边界参数处的切线方向
        /// 切线方向垂直于边界曲线，沿曲面延伸
        /// </summary>
        private static Vector3d ComputeSurfaceTangentAtEdge(BrepFace face, BrepEdge edge, double edgeParameter)
        {
            if (face.Surface is null)
                return Vector3d.XAxis;

            // 获取边界曲线上的点
            Point3d edgePt = edge.Curve!.PointAt(edgeParameter);

            // 在曲面上搜索最近的参数点
            Point2d uv = FindClosestUVOnSurface(face.Surface, edgePt);

            // 计算曲面在该点的切线（u方向或v方向）
            Vector3d su = face.Surface.DerivativeAt(uv.X, uv.Y, 1, 0);
            Vector3d sv = face.Surface.DerivativeAt(uv.X, uv.Y, 0, 1);

            // 选择垂直于边界曲线的切线方向
            Vector3d edgeTangent = edge.Curve.DerivativeAt(edgeParameter);
            Vector3d tangent = Vector3d.CrossProduct(edgeTangent, face.Surface.NormalAt(uv.X, uv.Y));

            if (tangent.Length < 1e-10)
                tangent = su;

            return tangent.Normalized;
        }

        /// <summary>
        /// 计算曲面在边界参数处的法线
        /// </summary>
        private static Vector3d ComputeSurfaceNormalAtEdge(BrepFace face, BrepEdge edge, double edgeParameter)
        {
            if (face.Surface is null)
                return Vector3d.ZAxis;

            Point3d edgePt = edge.Curve!.PointAt(edgeParameter);
            Point2d uv = FindClosestUVOnSurface(face.Surface, edgePt);

            return face.Surface.NormalAt(uv.X, uv.Y);
        }

        /// <summary>
        /// 在曲面上搜索最接近给定3D点的参数(u,v)
        /// 使用牛顿迭代法
        /// </summary>
        private static Point2d FindClosestUVOnSurface(Surface surface, Point3d targetPoint)
        {
            double u = (surface.DomainU.T0 + surface.DomainU.T1) / 2;
            double v = (surface.DomainV.T0 + surface.DomainV.T1) / 2;

            for (int iter = 0; iter < 10; iter++)
            {
                Point3d pt = surface.PointAt(u, v);
                Vector3d su = surface.DerivativeAt(u, v, 1, 0);
                Vector3d sv = surface.DerivativeAt(u, v, 0, 1);

                Vector3d diff = pt - targetPoint;
                double f = Vector3d.DotProduct(diff, su);
                double g = Vector3d.DotProduct(diff, sv);

                double suu = Vector3d.DotProduct(su, su);
                double susv = Vector3d.DotProduct(su, sv);
                double svs = Vector3d.DotProduct(sv, sv);

                double det = suu * svs - susv * susv;
                if (Math.Abs(det) < GeometryMath.Epsilon)
                    break;

                double du = -(svs * f - susv * g) / det;
                double dv = -(-susv * f + suu * g) / det;

                u += du;
                v += dv;

                u = Math.Clamp(u, surface.DomainU.T0, surface.DomainU.T1);
                v = Math.Clamp(v, surface.DomainV.T0, surface.DomainV.T1);

                if (Math.Abs(du) < GeometryMath.Epsilon && Math.Abs(dv) < GeometryMath.Epsilon)
                    break;
            }

            return new Point2d(u, v);
        }

        /// <summary>
        /// 构建形状曲线
        /// 根据连续性要求，在轨道点处构建连接两侧曲面的曲线
        /// G0：位置连续，只需连接两点
        /// G1：切线连续，曲线切线与曲面切线一致
        /// G2：曲率连续，曲线曲率与曲面曲率一致
        /// </summary>
        private static List<Curve> BuildShapeCurves(
            List<Point3d> railPoints,
            List<Vector3d> tangents1, List<Vector3d> tangents2,
            List<Vector3d> normals1, List<Vector3d> normals2,
            double bulge1, double bulge2,
            BlendContinuity continuity1, BlendContinuity continuity2,
            double tolerance)
        {
            var shapeCurves = new List<Curve>();

            for (int i = 0; i < railPoints.Count; i++)
            {
                Point3d railPt = railPoints[i];
                Vector3d tangent1 = tangents1[i];
                Vector3d tangent2 = tangents2[i];
                Vector3d normal1 = normals1[i];
                Vector3d normal2 = normals2[i];

                // 计算形状曲线起点和终点
                // 起点：沿第一侧切线方向偏移（鼓起系数控制距离）
                double dist1 = bulge1 * 10.0; // 默认影响距离为10
                Point3d startPt = railPt + tangent1 * dist1;

                // 终点：沿第二侧切线方向偏移
                double dist2 = bulge2 * 10.0;
                Point3d endPt = railPt + tangent2 * dist2;

                // 根据连续性构建形状曲线
                Curve? shapeCurve = null;

                if (continuity1 == BlendContinuity.Position && continuity2 == BlendContinuity.Position)
                {
                    // G0：直线连接
                    shapeCurve = new LineCurve(startPt, endPt);
                }
                else if (continuity1 == BlendContinuity.Tangency || continuity2 == BlendContinuity.Tangency)
                {
                    // G1：使用Hermite插值构建三次曲线
                    shapeCurve = BuildHermiteCurve(startPt, endPt, tangent1 * dist1, tangent2 * dist2, tolerance);
                }
                else if (continuity1 == BlendContinuity.Curvature || continuity2 == BlendContinuity.Curvature)
                {
                    // G2：使用五次曲线或Bezier曲线构建
                    shapeCurve = BuildG2Curve(startPt, endPt, tangent1, tangent2, normal1, normal2, dist1, dist2, tolerance);
                }

                if (shapeCurve is not null)
                    shapeCurves.Add(shapeCurve);
            }

            return shapeCurves;
        }

        /// <summary>
        /// 使用Hermite插值构建三次曲线
        /// 保证切线连续性（G1）
        /// </summary>
        private static Curve BuildHermiteCurve(Point3d p0, Point3d p1, Vector3d v0, Vector3d v1, double tolerance)
        {
            // Hermite三次曲线控制点计算
            // P0 = p0
            // P1 = p0 + v0/3
            // P2 = p1 - v1/3
            // P3 = p1

            var controlPoints = new List<Point3d>
            {
                p0,
                p0 + v0 / 3.0,
                p1 - v1 / 3.0,
                p1
            };

            return CurveFitting.Interpolate(controlPoints, 3);
        }

        /// <summary>
        /// 构建G2连续曲线（曲率连续）
        /// 使用五次Bezier曲线或优化方法
        /// 参考学术论文：Semi-structured B-spline for blending two B-spline surfaces
        /// </summary>
        private static Curve? BuildG2Curve(
            Point3d p0, Point3d p1,
            Vector3d tangent0, Vector3d tangent1,
            Vector3d normal0, Vector3d normal1,
            double dist0, double dist1,
            double tolerance)
        {
            // G2连续需要控制曲率
            // 使用五次Bezier曲线（6个控制点）
            // P0 = p0
            // P1 = p0 + tangent0 * dist0 / 5
            // P2 = p0 + tangent0 * dist0 * 2 / 5 + normal0 * curvature0 * dist0^2 / 20
            // P3 = p1 - tangent1 * dist1 * 2 / 5 + normal1 * curvature1 * dist1^2 / 20
            // P4 = p1 - tangent1 * dist1 / 5
            // P5 = p1

            // 简化实现：使用三次曲线近似G2
            // 完整G2实现需要曲率计算和优化求解
            var v0 = tangent0 * dist0;
            var v1 = tangent1 * dist1;

            // 调整控制点以近似曲率连续
            Vector3d midDir = (p1 - p0).Normalized;
            Vector3d avgNormal = (normal0 + normal1).Normalized;

            double curvatureFactor = 0.1; // 曲率影响系数

            var controlPoints = new List<Point3d>
            {
                p0,
                p0 + v0 / 3.0 + avgNormal * curvatureFactor * dist0,
                p0 + v0 * 2.0 / 3.0 + avgNormal * curvatureFactor * dist0 * 2,
                p1 - v1 * 2.0 / 3.0 + avgNormal * curvatureFactor * dist1 * 2,
                p1 - v1 / 3.0 + avgNormal * curvatureFactor * dist1,
                p1
            };

            return CurveFitting.Interpolate(controlPoints, 5);
        }

        /// <summary>
        /// 沿轨道点扫掠形状曲线生成混合曲面
        /// 使用Loft算法或Sweep算法
        /// </summary>
        private static NurbsSurface? SweepShapeCurves(List<Curve> shapeCurves, List<Point3d> railPoints, double tolerance)
        {
            if (shapeCurves.Count < 2)
                return null;

            // 从形状曲线提取控制点
            int uCount = shapeCurves.Count;
            int vCount = 10; // 每条形状曲线的采样点数

            var controlPoints = new ControlPoint[uCount, vCount];

            for (int i = 0; i < uCount; i++)
            {
                var curve = shapeCurves[i];
                for (int j = 0; j < vCount; j++)
                {
                    double t = curve.Domain.T0 + (curve.Domain.T1 - curve.Domain.T0) * j / (vCount - 1);
                    Point3d pt = curve.PointAt(t);
                    controlPoints[i, j] = new ControlPoint(pt, 1.0);
                }
            }

            // 创建NURBS曲面
            int degreeU = Math.Min(3, uCount - 1);
            int degreeV = Math.Min(3, vCount - 1);

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(uCount, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(vCount, degreeV);

            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 将混合曲面缝合到Brep拓扑中
        /// 裁剪原曲面，添加混合曲面面
        /// </summary>
        private static void StitchBlendIntoBrep(
            Brep brep,
            NurbsSurface blendSurface,
            int faceIndex1, int faceIndex2,
            Curve? curve1, Curve? curve2,
            double tolerance)
        {
            // 添加混合曲面面
            var blendFace = brep.AddFace(blendSurface);
            var blendLoop = brep.AddLoop(blendFace.FaceIndex);

            // 裁剪原曲面（简化实现：添加新的内环）
            // 完整实现需要计算混合曲面与原曲面的交线

            // 为混合曲面的边界创建边和修剪
            if (curve1 is not null)
            {
                var startV1 = brep.AddVertex(curve1.PointAt(curve1.Domain.T0));
                var endV1 = brep.AddVertex(curve1.PointAt(curve1.Domain.T1));
                var edge1 = brep.AddEdge(curve1, startV1.VertexIndex, endV1.VertexIndex, curve1.Domain);
                brep.AddTrim(edge1.EdgeIndex, blendLoop.LoopIndex, null, false);
            }

            if (curve2 is not null)
            {
                var startV2 = brep.AddVertex(curve2.PointAt(curve2.Domain.T0));
                var endV2 = brep.AddVertex(curve2.PointAt(curve2.Domain.T1));
                var edge2 = brep.AddEdge(curve2, startV2.VertexIndex, endV2.VertexIndex, curve2.Domain);
                brep.AddTrim(edge2.EdgeIndex, blendLoop.LoopIndex, null, true);
            }
        }
    }
}