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
    public class BrepFillet : IFilletOperator
    {
        private double _defaultRadius = 1.0;

        public double DefaultRadius { get => _defaultRadius; set => _defaultRadius = Math.Max(0, value); }

        public Result<Curve> FilletCurve(Curve curve0, Curve curve1, double radius, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(curve0);
            ArgumentNullException.ThrowIfNull(curve1);

            if (radius <= 0)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "圆角半径必须大于0");

            Point3d p0 = curve0.PointAt(curve0.Domain.T0);
            Point3d p1 = curve1.PointAt(curve1.Domain.T0);
            Point3d p0End = curve0.PointAt(curve0.Domain.T1);
            Point3d p1End = curve1.PointAt(curve1.Domain.T1);

            double dist00 = p0.DistanceTo(p1);
            double dist01 = p0.DistanceTo(p1End);
            double dist10 = p0End.DistanceTo(p1);
            double dist11 = p0End.DistanceTo(p1End);

            double minDist = Math.Min(Math.Min(dist00, dist01), Math.Min(dist10, dist11));

            Point3d curve0Pt, curve1Pt;
            double t0, t1;

            if (minDist == dist00) { curve0Pt = p0; curve1Pt = p1; t0 = curve0.Domain.T0; t1 = curve1.Domain.T0; }
            else if (minDist == dist01) { curve0Pt = p0; curve1Pt = p1End; t0 = curve0.Domain.T0; t1 = curve1.Domain.T1; }
            else if (minDist == dist10) { curve0Pt = p0End; curve1Pt = p1; t0 = curve0.Domain.T1; t1 = curve1.Domain.T0; }
            else { curve0Pt = p0End; curve1Pt = p1End; t0 = curve0.Domain.T1; t1 = curve1.Domain.T1; }

            Vector3d dir0 = curve0.DerivativeAt(t0);
            Vector3d dir1 = curve1.DerivativeAt(t1);
            if (dir0.Length < 1e-15 || dir1.Length < 1e-15)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "曲线切线为零向量");
            dir0 = dir0.Normalized;
            dir1 = dir1.Normalized;

            double cosAngle = Vector3d.DotProduct(dir0, dir1);
            double halfAngle = GeometryMath.SafeAcos(cosAngle) / 2;

            if (Math.Abs(Math.Sin(halfAngle)) < 1e-10)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "曲线平行无法创建圆弧");

            double tangentLength = radius / Math.Tan(halfAngle);

            Point3d arcStart = curve0Pt + dir0 * tangentLength;
            Point3d arcEnd = curve1Pt + dir1 * tangentLength;

            Vector3d bisector = (dir0 + dir1).Normalized;
            double centerDist = radius / Math.Sin(halfAngle);
            Point3d center = curve0Pt + bisector * centerDist;

            Vector3d vStart = arcStart - center;
            Vector3d vEnd = arcEnd - center;

            if (vStart.Length < tolerance || vEnd.Length < tolerance)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "圆弧半径为零");

            Vector3d normal = Vector3d.CrossProduct(vStart, vEnd);
            if (normal.Length < 1e-15)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "无法确定圆弧平面");

            normal = normal.Normalized;

            Vector3d radStart = vStart.Normalized;
            Vector3d radEnd = vEnd.Normalized;
            double totalAngle = GeometryMath.SafeAcos(Vector3d.DotProduct(radStart, radEnd));

            if (Vector3d.DotProduct(Vector3d.CrossProduct(radStart, radEnd), normal) < 0)
                totalAngle = 2 * Math.PI - totalAngle;

            var arcPoints = new List<Point3d>();
            int arcSamples = 16;

            for (int i = 0; i <= arcSamples; i++)
            {
                double t = (double)i / arcSamples;
                double angle = t * totalAngle;
                Vector3d rotatedDir = RotateVectorAroundAxis(radStart, normal, angle);
                Point3d pt = center + rotatedDir * radius;
                arcPoints.Add(pt);
            }

            var filletCurve = CurveFitting.Interpolate(arcPoints, 3);
            return Result<Curve>.Success(filletCurve);
        }

        /// <summary>
        /// 两曲线间倒角
        /// 在两条曲线最近端点处，沿各自切线方向截取指定距离，连接截取点形成倒角线段
        /// </summary>
        public Result<Curve> ChamferCurve(Curve curve0, Curve curve1, double distance, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(curve0);
            ArgumentNullException.ThrowIfNull(curve1);

            if (distance <= 0)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "倒角距离必须大于0");

            // 找到两条曲线最近的端点对
            Point3d p0 = curve0.PointAt(curve0.Domain.T0);
            Point3d p1 = curve1.PointAt(curve1.Domain.T0);
            Point3d p0End = curve0.PointAt(curve0.Domain.T1);
            Point3d p1End = curve1.PointAt(curve1.Domain.T1);

            double dist00 = p0.DistanceTo(p1);
            double dist01 = p0.DistanceTo(p1End);
            double dist10 = p0End.DistanceTo(p1);
            double dist11 = p0End.DistanceTo(p1End);

            double minDist = Math.Min(Math.Min(dist00, dist01), Math.Min(dist10, dist11));

            double t0, t1;
            if (minDist == dist00) { t0 = curve0.Domain.T0; t1 = curve1.Domain.T0; }
            else if (minDist == dist01) { t0 = curve0.Domain.T0; t1 = curve1.Domain.T1; }
            else if (minDist == dist10) { t0 = curve0.Domain.T1; t1 = curve1.Domain.T0; }
            else { t0 = curve0.Domain.T1; t1 = curve1.Domain.T1; }

            Point3d curve0Pt = curve0.PointAt(t0);
            Point3d curve1Pt = curve1.PointAt(t1);

            // 获取切线方向
            Vector3d dir0 = curve0.DerivativeAt(t0);
            Vector3d dir1 = curve1.DerivativeAt(t1);
            if (dir0.Length < 1e-15 || dir1.Length < 1e-15)
                return Result<Curve>.Failure(ErrorCodes.Geom.FilletFailed, "曲线切线为零向量");

            dir0 = dir0.Normalized;
            dir1 = dir1.Normalized;

            // 沿切线方向截取指定距离
            Point3d chamferStart = curve0Pt + dir0 * distance;
            Point3d chamferEnd = curve1Pt + dir1 * distance;

            // 创建倒角线段
            var chamferLine = new LineCurve(chamferStart, chamferEnd);
            return Result<Curve>.Success(chamferLine);
        }

        private static Vector3d RotateVectorAroundAxis(Vector3d v, Vector3d axis, double angle)
        {
            double cosA = Math.Cos(angle);
            double sinA = Math.Sin(angle);
            Vector3d cross = Vector3d.CrossProduct(axis, v);
            double dot = Vector3d.DotProduct(axis, v);
            return v * cosA + cross * sinA + axis * dot * (1 - cosA);
        }

        public Result<Brep> FilletEdge(Brep brep, int edgeIndex, double radius, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (edgeIndex < 0 || edgeIndex >= brep.Edges.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边索引越界");

            if (radius <= 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "圆角半径必须大于0");

            var edge = brep.Edges[edgeIndex];
            if (edge.Curve is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少3D曲线");

            var result = (Brep)brep.Duplicate();

            // 精确的边-面法线追踪：获取边两侧的面
            var adjacentFaces = GetEdgeAdjacentFaces(result, edgeIndex);
            if (adjacentFaces.Count < 2)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少两侧相邻面，无法创建圆角");

            int faceIdx0 = adjacentFaces[0];
            int faceIdx1 = adjacentFaces[1];
            var face0 = result.Faces[faceIdx0];
            var face1 = result.Faces[faceIdx1];

            if (face0.Surface is null || face1.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "相邻面缺少底层曲面");

            // 查找边在每个面上对应的修剪曲线（2D参数域曲线）
            var trim0 = FindTrimForEdge(result, edgeIndex, faceIdx0);
            var trim1 = FindTrimForEdge(result, edgeIndex, faceIdx1);

            // 参数化采样：在边的参数域内均匀采样
            int samples = 10;
            var railPoints = new List<Point3d>();
            var railNormals0 = new List<Vector3d>();
            var railNormals1 = new List<Vector3d>();

            for (int i = 0; i <= samples; i++)
            {
                double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * i / samples;
                Point3d edgePt = edge.Curve.PointAt(t);
                railPoints.Add(edgePt);

                // 对每个面，在边上的采样点处计算精确法线
                Vector3d normal0 = ComputeFaceNormalAtEdgeParameter(face0, trim0, edge, t);
                Vector3d normal1 = ComputeFaceNormalAtEdgeParameter(face1, trim1, edge, t);

                railNormals0.Add(normal0);
                railNormals1.Add(normal1);
            }

            var filletSurface = CreateFilletSurface(railPoints, railNormals0, railNormals1, radius);
            if (filletSurface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "圆角曲面创建失败");

            // 圆角曲面与原曲面的裁剪和缝合
            var filletFace = StitchFilletIntoBrep(result, filletSurface, faceIdx0, faceIdx1,
                railPoints, railNormals0, railNormals1, radius);

            return Result<Brep>.Success(result);
        }

        public Result<Brep> ChamferEdge(Brep brep, int edgeIndex, double distance, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (edgeIndex < 0 || edgeIndex >= brep.Edges.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边索引越界");

            if (distance <= 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "倒角距离必须大于0");

            var edge = brep.Edges[edgeIndex];
            if (edge.Curve is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少3D曲线");

            var result = (Brep)brep.Duplicate();

            // 精确的边-面法线追踪：获取边两侧的面
            var adjacentFaces = GetEdgeAdjacentFaces(result, edgeIndex);
            if (adjacentFaces.Count < 2)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少两侧相邻面，无法创建倒角");

            int faceIdx0 = adjacentFaces[0];
            int faceIdx1 = adjacentFaces[1];
            var face0 = result.Faces[faceIdx0];
            var face1 = result.Faces[faceIdx1];

            if (face0.Surface is null || face1.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "相邻面缺少底层曲面");

            // 查找边在每个面上对应的修剪曲线
            var trim0 = FindTrimForEdge(result, edgeIndex, faceIdx0);
            var trim1 = FindTrimForEdge(result, edgeIndex, faceIdx1);

            // 参数化采样：在边的参数域内均匀采样
            int samples = 10;
            var chamferPoints0 = new List<Point3d>();
            var chamferPoints1 = new List<Point3d>();

            for (int i = 0; i <= samples; i++)
            {
                double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * i / samples;
                Point3d edgePt = edge.Curve.PointAt(t);

                // 对每个面，在边上的采样点处计算精确法线
                Vector3d normal0 = ComputeFaceNormalAtEdgeParameter(face0, trim0, edge, t);
                Vector3d normal1 = ComputeFaceNormalAtEdgeParameter(face1, trim1, edge, t);

                chamferPoints0.Add(edgePt + normal0 * distance);
                chamferPoints1.Add(edgePt + normal1 * distance);
            }

            var allPoints = new List<Point3d>();
            allPoints.AddRange(chamferPoints0);
            chamferPoints1.Reverse();
            allPoints.AddRange(chamferPoints1);

            var chamferSurface = CreateLoftedSurface(allPoints, samples + 1);
            if (chamferSurface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "倒角曲面创建失败");

            var chamferFace = result.AddFace(chamferSurface);
            _ = result.AddLoop(chamferFace.FaceIndex);

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 变半径边倒圆
        /// 沿边按指定参数位置设置不同半径值，相邻点之间线性插值
        /// 对标 OCCT BRepFilletAPI_MakeFillet 变半径模式和 RhinoCommon FilletEdge.RadiusList
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="radiusPoints">半径控制点列表（至少2个点，参数范围[0,1]）</param>
        /// <param name="tolerance">容差</param>
        /// <returns>倒角后的Brep，失败返回null</returns>
        public Result<Brep> FilletEdgeVariableRadius(Brep brep, int edgeIndex, List<FilletRadiusPoint> radiusPoints, double tolerance = 1e-6)
        {
            ArgumentNullException.ThrowIfNull(brep);
            ArgumentNullException.ThrowIfNull(radiusPoints);

            if (edgeIndex < 0 || edgeIndex >= brep.Edges.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边索引越界");

            if (radiusPoints.Count < 2)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "变半径倒角至少需要2个半径控制点");

            // 验证所有半径控制点有效
            if (radiusPoints.Any(rp => rp.Radius <= 0))
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "圆角半径必须大于0");

            // 按参数排序并检查参数范围
            var sortedPoints = radiusPoints.OrderBy(rp => rp.Parameter).ToList();
            if (sortedPoints[0].Parameter < 0.0 || sortedPoints[^1].Parameter > 1.0)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "半径控制点参数必须在[0,1]范围内");

            var edge = brep.Edges[edgeIndex];
            if (edge.Curve is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少3D曲线");

            var result = (Brep)brep.Duplicate();

            // 获取边两侧相邻面
            var adjacentFaces = GetEdgeAdjacentFaces(result, edgeIndex);
            if (adjacentFaces.Count < 2)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "边缺少两侧相邻面，无法创建圆角");

            int faceIdx0 = adjacentFaces[0];
            int faceIdx1 = adjacentFaces[1];
            var face0 = result.Faces[faceIdx0];
            var face1 = result.Faces[faceIdx1];

            if (face0.Surface is null || face1.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "相邻面缺少底层曲面");

            // 查找边在每个面上对应的修剪曲线
            var trim0 = FindTrimForEdge(result, edgeIndex, faceIdx0);
            var trim1 = FindTrimForEdge(result, edgeIndex, faceIdx1);

            // 参数化采样：在边的参数域内均匀采样，比固定半径使用更多采样点以捕捉半径变化
            int samples = 20;
            var railPoints = new List<Point3d>();
            var railNormals0 = new List<Vector3d>();
            var railNormals1 = new List<Vector3d>();
            var railRadii = new List<double>();

            for (int i = 0; i <= samples; i++)
            {
                double normalizedT = (double)i / samples;
                double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * normalizedT;
                Point3d edgePt = edge.Curve.PointAt(t);
                railPoints.Add(edgePt);

                // 对每个面，在边上的采样点处计算精确法线
                Vector3d normal0 = ComputeFaceNormalAtEdgeParameter(face0, trim0, edge, t);
                Vector3d normal1 = ComputeFaceNormalAtEdgeParameter(face1, trim1, edge, t);

                railNormals0.Add(normal0);
                railNormals1.Add(normal1);

                // 在当前参数位置插值计算半径
                double radius = InterpolateRadius(sortedPoints, normalizedT);
                railRadii.Add(radius);
            }

            var filletSurface = CreateVariableFilletSurface(railPoints, railNormals0, railNormals1, railRadii);
            if (filletSurface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "变半径圆角曲面创建失败");

            // 圆角曲面与原曲面的裁剪和缝合
            StitchVariableFilletIntoBrep(result, filletSurface, faceIdx0, faceIdx1,
                railPoints, railNormals0, railNormals1, railRadii);

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 线性变半径边倒圆
        /// 从边起点到终点半径线性变化
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="edgeIndex">边索引</param>
        /// <param name="startRadius">起点半径</param>
        /// <param name="endRadius">终点半径</param>
        /// <param name="tolerance">容差</param>
        /// <returns>倒角后的Brep</returns>
        public Result<Brep> FilletEdgeLinearRadius(Brep brep, int edgeIndex, double startRadius, double endRadius, double tolerance = 1e-6)
        {
            return FilletEdgeVariableRadius(brep, edgeIndex,
            [
                new FilletRadiusPoint(0.0, startRadius),
                new FilletRadiusPoint(1.0, endRadius)
            ], tolerance);
        }

        /// <summary>
        /// 面-面倒圆角
        /// 在两个面之间创建等半径圆角曲面
        /// 参考OCCT ChFi3d算法：
        /// 1. 计算两面交线作为轨道曲线（优先使用共享边，否则计算曲面交线）
        /// 2. 在轨道上采样点，计算两面在各采样点处的法线
        /// 3. 在法线构成的平面内构建圆弧截面
        /// 4. 沿轨道扫掠生成圆角曲面
        /// 5. 裁剪原曲面并缝合圆角面到Brep拓扑
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="faceIndexA">面A索引</param>
        /// <param name="faceIndexB">面B索引</param>
        /// <param name="radius">圆角半径</param>
        /// <param name="tolerance">容差</param>
        /// <returns>倒角后的Brep</returns>
        public Result<Brep> FilletFace(Brep brep, int faceIndexA, int faceIndexB, double radius, double tolerance)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (faceIndexA < 0 || faceIndexA >= brep.Faces.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面A索引越界");

            if (faceIndexB < 0 || faceIndexB >= brep.Faces.Count)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面B索引越界");

            if (faceIndexA == faceIndexB)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "两个面索引不能相同");

            if (radius <= 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "圆角半径必须大于0");

            var faceA = brep.Faces[faceIndexA];
            var faceB = brep.Faces[faceIndexB];

            if (faceA.Surface is null || faceB.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面缺少底层曲面");

            var result = (Brep)brep.Duplicate();

            // 重新获取复制后的面引用
            faceA = result.Faces[faceIndexA];
            faceB = result.Faces[faceIndexB];

            if (faceA.Surface is null || faceB.Surface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面缺少底层曲面");

            // Step 1: 查找两面之间的轨道曲线
            // 优先使用共享边的曲线（更精确），若无共享边则计算曲面交线
            var railCurve = FindRailCurveBetweenFaces(result, faceIndexA, faceIndexB, tolerance);

            if (railCurve is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "两面无交线，无法创建面-面圆角");

            // Step 2: 在轨道曲线上采样点，并计算两面法线
            int samples = 20;
            var railPoints = new List<Point3d>();
            var railNormalsA = new List<Vector3d>();
            var railNormalsB = new List<Vector3d>();

            for (int i = 0; i <= samples; i++)
            {
                double t = railCurve.Domain.T0 + (railCurve.Domain.T1 - railCurve.Domain.T0) * i / samples;
                Point3d railPt = railCurve.PointAt(t);
                railPoints.Add(railPt);

                // 在每个采样点处计算两面法线
                Vector3d normalA = EstimateNormalAtPoint(faceA.Surface, railPt);
                Vector3d normalB = EstimateNormalAtPoint(faceB.Surface, railPt);
                railNormalsA.Add(normalA);
                railNormalsB.Add(normalB);
            }

            // Step 3: 验证法线有效性——两面法线不能平行或反向
            for (int i = 0; i < railNormalsA.Count; i++)
            {
                Vector3d nA = railNormalsA[i];
                Vector3d nB = railNormalsB[i];
                if (nA.Length < tolerance || nB.Length < tolerance)
                    return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面法线为零向量，无法创建圆角");

                double cosAngle = Vector3d.DotProduct(nA.Normalized, nB.Normalized);
                double halfAngle = GeometryMath.SafeAcos(cosAngle) / 2;
                if (Math.Abs(Math.Sin(halfAngle)) < tolerance)
                    return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "两面法线平行，无法创建圆角");
            }

            // Step 4: 创建圆角曲面
            var filletSurface = CreateFilletSurface(railPoints, railNormalsA, railNormalsB, radius);
            if (filletSurface is null)
                return Result<Brep>.Failure(ErrorCodes.Geom.FilletFailed, "面-面圆角曲面创建失败");

            // Step 5: 裁剪原曲面并缝合圆角面到Brep拓扑
            StitchFilletIntoBrep(result, filletSurface, faceIndexA, faceIndexB,
                railPoints, railNormalsA, railNormalsB, radius);

            return Result<Brep>.Success(result);
        }

        /// <summary>
        /// 查找两面之间的轨道曲线
        /// 优先使用共享边的曲线（拓扑精确），若无共享边则计算曲面交线（几何近似）
        /// 对标OCCT ChFi3d的轨道曲线确定策略
        /// </summary>
        /// <param name="brep">Brep几何体</param>
        /// <param name="faceIndexA">面A索引</param>
        /// <param name="faceIndexB">面B索引</param>
        /// <param name="tolerance">容差</param>
        /// <returns>轨道曲线，未找到返回null</returns>
        private static Curve? FindRailCurveBetweenFaces(Brep brep, int faceIndexA, int faceIndexB, double tolerance)
        {
            // 优先检查共享边：拓扑精确，无需额外计算
            for (int ei = 0; ei < brep.Edges.Count; ei++)
            {
                var edge = brep.Edges[ei];
                if (edge.Curve is null) continue;

                var adjacentFaces = GetEdgeAdjacentFaces(brep, ei);
                if (adjacentFaces.Contains(faceIndexA) && adjacentFaces.Contains(faceIndexB))
                    return edge.Curve;
            }

            // 无共享边：计算曲面-曲面交线
            var surfaceA = brep.Faces[faceIndexA].Surface;
            var surfaceB = brep.Faces[faceIndexB].Surface;

            if (surfaceA is null || surfaceB is null)
                return null;

            var intersectionCurves = BrepIntersectionCalculator.ComputeSurfaceSurfaceIntersectionCurves(
                surfaceA, surfaceB, tolerance);

            if (intersectionCurves is null || intersectionCurves.Count == 0)
                return null;

            // 返回第一条交线（最长的交线通常是最相关的）
            return intersectionCurves[0];
        }

        /// <summary>
        /// 获取边两侧相邻面的索引列表
        /// </summary>
        private static List<int> GetEdgeAdjacentFaces(Brep brep, int edgeIndex)
        {
            var faceIndices = new List<int>();
            var edge = brep.Edges[edgeIndex];

            // 通过边的FaceIndices获取相邻面
            foreach (int fi in edge.FaceIndices)
            {
                if (fi >= 0 && fi < brep.Faces.Count && !faceIndices.Contains(fi))
                    faceIndices.Add(fi);
            }

            // 如果FaceIndices为空，通过修剪曲线反向查找
            if (faceIndices.Count < 2)
            {
                foreach (int trimIdx in edge.TrimIndices)
                {
                    if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                    var trim = brep.Trims[trimIdx];
                    int fi = trim.FaceIndex;
                    if (fi >= 0 && fi < brep.Faces.Count && !faceIndices.Contains(fi))
                        faceIndices.Add(fi);
                }
            }

            return faceIndices;
        }

        /// <summary>
        /// 查找边在指定面上对应的修剪曲线
        /// </summary>
        private static BrepTrim? FindTrimForEdge(Brep brep, int edgeIndex, int faceIndex)
        {
            var edge = brep.Edges[edgeIndex];
            foreach (int trimIdx in edge.TrimIndices)
            {
                if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                var trim = brep.Trims[trimIdx];
                if (trim.FaceIndex == faceIndex)
                    return trim;
            }
            return null;
        }

        /// <summary>
        /// 在边上的指定参数位置，计算面的精确法线
        /// 使用修剪曲线的2D参数域曲线获取精确的(u,v)参数，而非面中心近似
        /// </summary>
        private static Vector3d ComputeFaceNormalAtEdgeParameter(BrepFace face, BrepTrim? trim,
            BrepEdge edge, double edgeParameter)
        {
            if (face.Surface is null)
                return Vector3d.ZAxis;

            // 如果有2D修剪曲线，使用它获取精确的(u,v)参数
            if (trim?.TrimCurve2d is not null)
            {
                // 将边参数映射到修剪曲线参数
                double trimT = MapEdgeParameterToTrimParameter(edge, trim, edgeParameter);
                trimT = Math.Clamp(trimT, trim.TrimCurve2d.Domain.T0, trim.TrimCurve2d.Domain.T1);

                // 从2D曲线获取面上的(u,v)参数
                Point3d uv = trim.TrimCurve2d.PointAt(trimT);
                double u = uv.X;
                double v = uv.Y;

                // 确保参数在曲面定义域内
                u = Math.Clamp(u, face.Surface.DomainU.T0, face.Surface.DomainU.T1);
                v = Math.Clamp(v, face.Surface.DomainV.T0, face.Surface.DomainV.T1);

                return face.NormalAt(u, v);
            }

            // 回退：在边上的采样点附近搜索曲面上最近的(u,v)参数
            Point3d edgePt = edge.Curve!.PointAt(edgeParameter);
            return EstimateNormalAtPoint(face.Surface, edgePt);
        }

        /// <summary>
        /// 将边的参数映射到修剪曲线的参数
        /// 修剪曲线和边曲线共享相同的参数域方向（或反向）
        /// </summary>
        private static double MapEdgeParameterToTrimParameter(BrepEdge edge, BrepTrim trim, double edgeParameter)
        {
            if (trim.TrimCurve2d is null)
                return edgeParameter;

            // 将边参数归一化到[0,1]
            double edgeLength = edge.Domain.T1 - edge.Domain.T0;
            if (edgeLength < GeometryMath.Epsilon)
                return trim.TrimCurve2d.Domain.T0;

            double normalized = (edgeParameter - edge.Domain.T0) / edgeLength;

            // 如果修剪方向与边方向相反，反转参数
            if (trim.IsReversed)
                normalized = 1.0 - normalized;

            // 映射到修剪曲线参数域
            double trimLength = trim.TrimCurve2d.Domain.T1 - trim.TrimCurve2d.Domain.T0;
            return trim.TrimCurve2d.Domain.T0 + normalized * trimLength;
        }

        /// <summary>
        /// 在曲面上估计最接近给定3D点的法线
        /// 使用牛顿迭代法寻找最近点，然后计算法线
        /// </summary>
        private static Vector3d EstimateNormalAtPoint(Surface surface, Point3d targetPoint)
        {
            // 初始猜测：曲面参数域中心
            double u = (surface.DomainU.T0 + surface.DomainU.T1) / 2;
            double v = (surface.DomainV.T0 + surface.DomainV.T1) / 2;

            // 简单的牛顿迭代搜索最近点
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

            return surface.NormalAt(u, v);
        }

        /// <summary>
        /// 将圆角曲面裁剪并缝合到Brep拓扑中
        /// 计算圆角曲面与原曲面的交线，裁剪原曲面，将圆角曲面缝入Brep
        /// </summary>
        private static BrepFace StitchFilletIntoBrep(Brep brep, NurbsSurface filletSurface,
            int faceIdx0, int faceIdx1,
            List<Point3d> railPoints, List<Vector3d> normals0, List<Vector3d> normals1, double radius)
        {
            // 计算圆角曲面与原曲面的交线（近似为圆角曲面的边界曲线）
            // 圆角曲面v=0边界对应面0的裁剪线，v=vMax边界对应面1的裁剪线
            var intersectionCurve0 = ComputeFilletBoundaryCurve(railPoints, normals0, radius);
            var intersectionCurve1 = ComputeFilletBoundaryCurve(railPoints, normals1, radius);

            // 裁剪原曲面：在原面上添加新的修剪曲线
            TrimOriginalFace(brep, faceIdx0, intersectionCurve0);
            TrimOriginalFace(brep, faceIdx1, intersectionCurve1);

            // 将圆角曲面缝入Brep拓扑
            var filletFace = brep.AddFace(filletSurface);
            var filletLoop = brep.AddLoop(filletFace.FaceIndex);

            // 为圆角面的边界创建边和修剪
            if (intersectionCurve0 is not null)
            {
                var startV0 = brep.AddVertex(intersectionCurve0.PointAt(intersectionCurve0.Domain.T0));
                var endV0 = brep.AddVertex(intersectionCurve0.PointAt(intersectionCurve0.Domain.T1));
                var edge0 = brep.AddEdge(intersectionCurve0, startV0.VertexIndex, endV0.VertexIndex, intersectionCurve0.Domain);
                brep.AddTrim(edge0.EdgeIndex, filletLoop.LoopIndex, null, false);
            }

            if (intersectionCurve1 is not null)
            {
                var startV1 = brep.AddVertex(intersectionCurve1.PointAt(intersectionCurve1.Domain.T0));
                var endV1 = brep.AddVertex(intersectionCurve1.PointAt(intersectionCurve1.Domain.T1));
                var edge1 = brep.AddEdge(intersectionCurve1, startV1.VertexIndex, endV1.VertexIndex, intersectionCurve1.Domain);
                brep.AddTrim(edge1.EdgeIndex, filletLoop.LoopIndex, null, true);
            }

            return filletFace;
        }

        /// <summary>
        /// 计算圆角曲面的边界曲线（圆角与原曲面的交线近似）
        /// </summary>
        /// <param name="railPoints">轨道采样点</param>
        /// <param name="normals">面法线采样</param>
        /// <param name="radius">圆角半径</param>
        private static Curve? ComputeFilletBoundaryCurve(List<Point3d> railPoints, List<Vector3d> normals,
            double radius)
        {
            if (railPoints.Count < 2)
                return null;

            var boundaryPoints = new List<Point3d>();

            for (int i = 0; i < railPoints.Count; i++)
            {
                // 圆角曲面在v=0处偏移方向为normals0，在v=vMax处偏移方向为normals1
                // 边界点 = 轨道点 + 法线 * 半径
                Point3d pt = railPoints[i] + normals[i] * radius;
                boundaryPoints.Add(pt);
            }

            return CurveFitting.Interpolate(boundaryPoints, 3);
        }

        /// <summary>
        /// 裁剪原始面：在面上添加新的内环修剪曲线
        /// </summary>
        private static void TrimOriginalFace(Brep brep, int faceIndex, Curve? trimCurve)
        {
            if (trimCurve is null || faceIndex < 0 || faceIndex >= brep.Faces.Count)
                return;

            var face = brep.Faces[faceIndex];

            // 创建新的内环
            var innerLoop = brep.AddLoop(faceIndex);
            innerLoop.LoopType = BrepLoopType.Inner;

            // 创建修剪边
            var startV = brep.AddVertex(trimCurve.PointAt(trimCurve.Domain.T0));
            var endV = brep.AddVertex(trimCurve.PointAt(trimCurve.Domain.T1));
            var edge = brep.AddEdge(trimCurve, startV.VertexIndex, endV.VertexIndex, trimCurve.Domain);

            // 添加修剪
            brep.AddTrim(edge.EdgeIndex, innerLoop.LoopIndex, null, false);
        }

        private static NurbsSurface? CreateFilletSurface(List<Point3d> railPoints, List<Vector3d> normals0,
            List<Vector3d> normals1, double radius)
        {
            int uCount = railPoints.Count;
            int vCount = 8;
            var controlPoints = new ControlPoint[uCount, vCount];

            for (int i = 0; i < uCount; i++)
            {
                Vector3d bisector = (normals0[i] + normals1[i]);
                if (bisector.Length < 1e-15) bisector = normals0[i];
                bisector = bisector.Normalized;

                Vector3d axis = Vector3d.CrossProduct(normals0[i], normals1[i]);
                if (axis.Length < 1e-15) axis = Vector3d.CrossProduct(normals0[i], bisector);
                if (axis.Length < 1e-15) continue;
                axis = axis.Normalized;

                for (int j = 0; j < vCount; j++)
                {
                    double angle = Math.PI * j / (vCount - 1);
                    double cosA = Math.Cos(angle);
                    double sinA = Math.Sin(angle);

                    Vector3d offset = normals0[i] * cosA * radius + Vector3d.CrossProduct(axis, normals0[i]).Normalized * sinA * radius;
                    Point3d pt = railPoints[i] + offset;
                    controlPoints[i, j] = new ControlPoint(pt, 1.0);
                }
            }

            var surface = new NurbsSurface(3, 3, uCount, vCount);
            for (int i = 0; i < uCount; i++)
                for (int j = 0; j < vCount; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        private static NurbsSurface? CreateLoftedSurface(List<Point3d> points, int uCount)
        {
            int vCount = points.Count / uCount;
            if (vCount < 2) return null;

            var controlPoints = new ControlPoint[uCount, vCount];
            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    int idx = i + j * uCount;
                    if (idx < points.Count)
                        controlPoints[i, j] = new ControlPoint(points[idx], 1.0);
                }
            }

            var surface = new NurbsSurface(3, 3, uCount, vCount);
            for (int i = 0; i < uCount; i++)
                for (int j = 0; j < vCount; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        /// <summary>
        /// 在半径控制点列表中进行线性插值，计算指定参数位置的半径值
        /// </summary>
        /// <param name="radiusPoints">已按参数排序的半径控制点列表</param>
        /// <param name="parameter">插值参数 [0,1]</param>
        /// <returns>插值后的半径值</returns>
        private static double InterpolateRadius(List<FilletRadiusPoint> radiusPoints, double parameter)
        {
            // 参数在第一个控制点之前，使用第一个半径
            if (parameter <= radiusPoints[0].Parameter)
                return radiusPoints[0].Radius;

            // 参数在最后一个控制点之后，使用最后一个半径
            if (parameter >= radiusPoints[^1].Parameter)
                return radiusPoints[^1].Radius;

            // 查找参数所在区间并线性插值
            for (int i = 0; i < radiusPoints.Count - 1; i++)
            {
                if (parameter >= radiusPoints[i].Parameter && parameter <= radiusPoints[i + 1].Parameter)
                {
                    double intervalLength = radiusPoints[i + 1].Parameter - radiusPoints[i].Parameter;
                    if (intervalLength < GeometryMath.Epsilon)
                        return radiusPoints[i].Radius;

                    double t = (parameter - radiusPoints[i].Parameter) / intervalLength;
                    return radiusPoints[i].Radius + t * (radiusPoints[i + 1].Radius - radiusPoints[i].Radius);
                }
            }

            return radiusPoints[^1].Radius;
        }

        /// <summary>
        /// 创建变半径圆角曲面
        /// 与固定半径版本不同，每个截面沿边方向具有不同的半径值
        /// 通过在每个采样点使用对应的插值半径来构建截面弧线
        /// </summary>
        /// <param name="railPoints">轨道采样点</param>
        /// <param name="normals0">面0法线采样</param>
        /// <param name="normals1">面1法线采样</param>
        /// <param name="radii">每个采样点对应的半径值</param>
        /// <returns>变半径圆角NurbsSurface，失败返回null</returns>
        private static NurbsSurface? CreateVariableFilletSurface(List<Point3d> railPoints, List<Vector3d> normals0,
            List<Vector3d> normals1, List<double> radii)
        {
            int uCount = railPoints.Count;
            int vCount = 8;
            var controlPoints = new ControlPoint[uCount, vCount];

            for (int i = 0; i < uCount; i++)
            {
                double radius = radii[i];

                Vector3d bisector = normals0[i] + normals1[i];
                if (bisector.Length < 1e-15) bisector = normals0[i];
                bisector = bisector.Normalized;

                Vector3d axis = Vector3d.CrossProduct(normals0[i], normals1[i]);
                if (axis.Length < 1e-15) axis = Vector3d.CrossProduct(normals0[i], bisector);
                if (axis.Length < 1e-15) continue;
                axis = axis.Normalized;

                // 计算旋转起始方向：从面0法线方向开始旋转
                Vector3d rotStart = normals0[i].Normalized;
                // 旋转轴的垂直方向，用于计算弧线上的点
                Vector3d rotPerp = Vector3d.CrossProduct(axis, rotStart);
                if (rotPerp.Length < 1e-15)
                {
                    rotPerp = Vector3d.CrossProduct(normals0[i], bisector);
                    if (rotPerp.Length < 1e-15) continue;
                }
                rotPerp = rotPerp.Normalized;

                for (int j = 0; j < vCount; j++)
                {
                    double angle = Math.PI * j / (vCount - 1);
                    double cosA = Math.Cos(angle);
                    double sinA = Math.Sin(angle);

                    // 在法线0和法线1之间旋转，使用当前采样点的半径
                    Vector3d offset = rotStart * cosA * radius + rotPerp * sinA * radius;
                    Point3d pt = railPoints[i] + offset;
                    controlPoints[i, j] = new ControlPoint(pt, 1.0);
                }
            }

            var surface = new NurbsSurface(3, 3, uCount, vCount);
            for (int i = 0; i < uCount; i++)
                for (int j = 0; j < vCount; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        /// <summary>
        /// 计算变半径圆角曲面的边界曲线
        /// 每个采样点使用对应的插值半径来计算边界偏移
        /// </summary>
        /// <param name="railPoints">轨道采样点</param>
        /// <param name="normals">面法线采样</param>
        /// <param name="radii">每个采样点对应的半径值</param>
        /// <returns>边界曲线，失败返回null</returns>
        private static Curve? ComputeVariableFilletBoundaryCurve(List<Point3d> railPoints, List<Vector3d> normals,
            List<double> radii)
        {
            if (railPoints.Count < 2)
                return null;

            var boundaryPoints = new List<Point3d>();

            for (int i = 0; i < railPoints.Count; i++)
            {
                // 边界点 = 轨道点 + 法线 * 当前位置的半径
                Point3d pt = railPoints[i] + normals[i] * radii[i];
                boundaryPoints.Add(pt);
            }

            return CurveFitting.Interpolate(boundaryPoints, 3);
        }

        /// <summary>
        /// 将变半径圆角曲面裁剪并缝合到Brep拓扑中
        /// 与固定半径版本逻辑相同，但使用逐点变化的半径计算边界曲线
        /// </summary>
        private static BrepFace StitchVariableFilletIntoBrep(Brep brep, NurbsSurface filletSurface,
            int faceIdx0, int faceIdx1,
            List<Point3d> railPoints, List<Vector3d> normals0, List<Vector3d> normals1, List<double> radii)
        {
            // 计算变半径圆角曲面与原曲面的交线
            var intersectionCurve0 = ComputeVariableFilletBoundaryCurve(railPoints, normals0, radii);
            var intersectionCurve1 = ComputeVariableFilletBoundaryCurve(railPoints, normals1, radii);

            // 裁剪原曲面
            TrimOriginalFace(brep, faceIdx0, intersectionCurve0);
            TrimOriginalFace(brep, faceIdx1, intersectionCurve1);

            // 将圆角曲面缝入Brep拓扑
            var filletFace = brep.AddFace(filletSurface);
            var filletLoop = brep.AddLoop(filletFace.FaceIndex);

            // 为圆角面的边界创建边和修剪
            if (intersectionCurve0 is not null)
            {
                var startV0 = brep.AddVertex(intersectionCurve0.PointAt(intersectionCurve0.Domain.T0));
                var endV0 = brep.AddVertex(intersectionCurve0.PointAt(intersectionCurve0.Domain.T1));
                var edge0 = brep.AddEdge(intersectionCurve0, startV0.VertexIndex, endV0.VertexIndex, intersectionCurve0.Domain);
                brep.AddTrim(edge0.EdgeIndex, filletLoop.LoopIndex, null, false);
            }

            if (intersectionCurve1 is not null)
            {
                var startV1 = brep.AddVertex(intersectionCurve1.PointAt(intersectionCurve1.Domain.T0));
                var endV1 = brep.AddVertex(intersectionCurve1.PointAt(intersectionCurve1.Domain.T1));
                var edge1 = brep.AddEdge(intersectionCurve1, startV1.VertexIndex, endV1.VertexIndex, intersectionCurve1.Domain);
                brep.AddTrim(edge1.EdgeIndex, filletLoop.LoopIndex, null, true);
            }

            return filletFace;
        }
    }
}
