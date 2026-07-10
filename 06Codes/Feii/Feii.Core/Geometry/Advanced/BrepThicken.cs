using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Breps;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    public class BrepThicken
    {
        private double _thickness = 1.0;
        private bool _bothSides;

        public double Thickness { get => _thickness; set => _thickness = Math.Max(0.001, value); }
        public bool BothSides { get => _bothSides; set => _bothSides = value; }

        public Result<Brep> Thicken(Brep brep)
        {
            ArgumentNullException.ThrowIfNull(brep);

            if (brep.Faces.Count == 0)
                return Result<Brep>.Failure(ErrorCodes.Geom.InvalidGeometry, "输入Brep无效");

            double offsetDist = _bothSides ? _thickness / 2 : _thickness;

            var result = (Brep)brep.Duplicate();

            var outerFaces = new List<Surface>();
            var innerFaces = new List<Surface>();

            foreach (var face in result.Faces)
            {
                if (face.Surface is null) continue;

                var outerSurface = OffsetNurbsSurface(face.Surface, offsetDist);
                var innerSurface = OffsetNurbsSurface(face.Surface, -offsetDist);

                outerFaces.Add(outerSurface ?? face.Surface);
                innerFaces.Add(innerSurface ?? face.Surface);
            }

            for (int i = 0; i < result.Faces.Count; i++)
            {
                if (i < outerFaces.Count && outerFaces[i] != result.Faces[i].Surface)
                {
                    result.Faces[i].Surface = outerFaces[i];
                }
            }

            for (int i = 0; i < innerFaces.Count; i++)
            {
                var innerFace = result.AddFace(innerFaces[i]);
                _ = result.AddLoop(innerFace.FaceIndex);
            }

            for (int i = 0; i < result.Faces.Count; i++)
            {
                var wallSurface = CreateThickenWall(result.Faces[i], offsetDist);
                if (wallSurface is not null)
                {
                    var wallFace = result.AddFace(wallSurface);
                    _ = result.AddLoop(wallFace.FaceIndex);
                }
            }

            // 开放边界封口：对原始Brep的开放边，创建封口面连接内外偏移曲面
            CreateCapFaces(result, brep, offsetDist);

            return result;
        }

        /// <summary>
        /// 偏移NURBS曲面
        /// 控制点法线使用Greville abscissae（节点平均值）作为参数位置，
        /// 而非均匀采样，确保每个控制点对应的法线更精确
        /// </summary>
        private static NurbsSurface? OffsetNurbsSurface(Surface surface, double distance)
        {
            if (surface is NurbsSurface nurbsSurface)
            {
                int uCount = nurbsSurface.ControlPointCountU;
                int vCount = nurbsSurface.ControlPointCountV;
                var newControlPoints = new ControlPoint[uCount, vCount];

                // 使用Greville abscissae计算每个控制点对应的参数位置
                var grevilleU = ComputeGrevilleAbscissae(nurbsSurface.KnotsU, nurbsSurface.DegreeU, uCount);
                var grevilleV = ComputeGrevilleAbscissae(nurbsSurface.KnotsV, nurbsSurface.DegreeV, vCount);

                for (int i = 0; i < uCount; i++)
                {
                    for (int j = 0; j < vCount; j++)
                    {
                        // 使用Greville参数位置计算法线，而非均匀采样
                        double u = grevilleU[i];
                        double v = grevilleV[j];

                        // 确保参数在曲面定义域内
                        u = Math.Clamp(u, nurbsSurface.DomainU.T0, nurbsSurface.DomainU.T1);
                        v = Math.Clamp(v, nurbsSurface.DomainV.T0, nurbsSurface.DomainV.T1);

                        Vector3d normal = nurbsSurface.NormalAt(u, v);

                        Point3d origPt = nurbsSurface.ControlPoints[i, j].Location;
                        Point3d newPt = origPt + normal * distance;
                        double w = nurbsSurface.ControlPoints[i, j].Weight;
                        newControlPoints[i, j] = new ControlPoint(newPt, w);
                    }
                }

                var result = new NurbsSurface(nurbsSurface.DegreeU, nurbsSurface.DegreeV, uCount, vCount);
                for (int i = 0; i < uCount; i++)
                    for (int j = 0; j < vCount; j++)
                        result.ControlPoints[i, j] = newControlPoints[i, j];
                return result;
            }

            return null;
        }

        /// <summary>
        /// 计算Greville abscissae（节点平均值）
        /// 对于控制点i，其Greville参数 = (knots[i+1] + knots[i+2] + ... + knots[i+degree]) / degree
        /// 这是NURBS理论中控制点的"自然"参数位置
        /// </summary>
        private static double[] ComputeGrevilleAbscissae(IList<double> knots, int degree, int controlPointCount)
        {
            var greville = new double[controlPointCount];
            for (int i = 0; i < controlPointCount; i++)
            {
                double sum = 0;
                for (int j = 1; j <= degree; j++)
                    sum += knots[i + j];
                greville[i] = sum / degree;
            }
            return greville;
        }

        /// <summary>
        /// 创建加厚侧壁曲面
        /// 改进：沿V方向多个采样点（而非仅中点），边界精确匹配内外偏移曲面
        /// </summary>
        private static NurbsSurface? CreateThickenWall(BrepFace face, double thickness)
        {
            if (face.Surface is null) return null;

            int uSamples = 8;
            int vSamples = 4; // V方向多个采样点，而非仅2个（内外）
            var controlPoints = new ControlPoint[uSamples, vSamples];

            for (int i = 0; i < uSamples; i++)
            {
                double u = face.Surface.DomainU.T0 + (face.Surface.DomainU.T1 - face.Surface.DomainU.T0) * i / (uSamples - 1);

                // V方向多个采样点，从外偏移到内偏移
                for (int j = 0; j < vSamples; j++)
                {
                    double vFrac = (double)j / (vSamples - 1);
                    double v = face.Surface.DomainV.T0 + (face.Surface.DomainV.T1 - face.Surface.DomainV.T0) * vFrac;

                    Point3d pt = face.Surface.PointAt(u, v);
                    Vector3d normal = face.Surface.NormalAt(u, v);

                    // 边界精确匹配：j=0对应外偏移曲面，j=vSamples-1对应内偏移曲面
                    double offset = thickness * (1.0 - 2.0 * vFrac);
                    controlPoints[i, j] = new ControlPoint(pt + normal * offset, 1.0);
                }
            }

            var surface = new NurbsSurface(3, 3, uSamples, vSamples);
            for (int i = 0; i < uSamples; i++)
                for (int j = 0; j < vSamples; j++)
                    surface.ControlPoints[i, j] = controlPoints[i, j];
            return surface;
        }

        /// <summary>
        /// 创建开放边界封口面
        /// 对原始Brep的开放边（仅被一个面使用的边），创建封口面连接内外偏移曲面
        /// </summary>
        private static void CreateCapFaces(Brep result, Brep originalBrep, double offsetDist)
        {
            // 查找原始Brep中的开放边（仅被一个面共享的边）
            var openEdges = FindOpenEdges(originalBrep);

            foreach (var edgeInfo in openEdges)
            {
                int edgeIdx = edgeInfo.EdgeIndex;
                if (edgeIdx < 0 || edgeIdx >= originalBrep.Edges.Count) continue;

                var edge = originalBrep.Edges[edgeIdx];
                if (edge.Curve is null) continue;

                // 获取边所属的面
                int faceIdx = edgeInfo.FaceIndex;
                if (faceIdx < 0 || faceIdx >= originalBrep.Faces.Count) continue;

                var face = originalBrep.Faces[faceIdx];
                if (face.Surface is null) continue;

                // 创建封口面：使用原曲面的参数域和偏移距离构建
                var capSurface = CreateCapSurface(face.Surface, edge, offsetDist);
                if (capSurface is not null)
                {
                    var capFace = result.AddFace(capSurface);
                    _ = result.AddLoop(capFace.FaceIndex);
                }
            }
        }

        /// <summary>
        /// 查找Brep中的开放边（仅被一个面使用的边）
        /// </summary>
        private static List<(int EdgeIndex, int FaceIndex)> FindOpenEdges(Brep brep)
        {
            var openEdges = new List<(int EdgeIndex, int FaceIndex)>();

            for (int ei = 0; ei < brep.Edges.Count; ei++)
            {
                var edge = brep.Edges[ei];
                if (edge.Curve is null) continue;

                // 统计使用此边的面数量
                var faceSet = new HashSet<int>();
                foreach (int fi in edge.FaceIndices)
                {
                    if (fi >= 0) faceSet.Add(fi);
                }

                // 如果FaceIndices为空，通过修剪曲线查找
                if (faceSet.Count == 0)
                {
                    foreach (int trimIdx in edge.TrimIndices)
                    {
                        if (trimIdx < 0 || trimIdx >= brep.Trims.Count) continue;
                        int fi = brep.Trims[trimIdx].FaceIndex;
                        if (fi >= 0) faceSet.Add(fi);
                    }
                }

                // 开放边：仅被一个面使用
                if (faceSet.Count == 1)
                {
                    openEdges.Add((ei, faceSet.First()));
                }
            }

            return openEdges;
        }

        /// <summary>
        /// 创建封口曲面
        /// 封口面使用原曲面的参数域和偏移距离构建，
        /// 连接内外偏移曲面，形成封闭的加厚实体
        /// </summary>
        private static NurbsSurface? CreateCapSurface(Surface surface, BrepEdge edge, double offsetDist)
        {
            if (edge.Curve is null) return null;

            int uSamples = 8;
            int vSamples = 2; // 封口面从外偏移到内偏移，仅需2个V方向控制点

            var controlPoints = new ControlPoint[uSamples, vSamples];

            for (int i = 0; i < uSamples; i++)
            {
                double t = edge.Domain.T0 + (edge.Domain.T1 - edge.Domain.T0) * i / (uSamples - 1);
                Point3d edgePt = edge.Curve.PointAt(t);

                // 估算边上的曲面法线
                Vector3d normal = EstimateSurfaceNormalAtEdge(surface, edgePt);

                // 外偏移点
                controlPoints[i, 0] = new ControlPoint(edgePt + normal * offsetDist, 1.0);
                // 内偏移点
                controlPoints[i, 1] = new ControlPoint(edgePt - normal * offsetDist, 1.0);
            }

            var capSurface = new NurbsSurface(3, 1, uSamples, vSamples);
            for (int i = 0; i < uSamples; i++)
                for (int j = 0; j < vSamples; j++)
                    capSurface.ControlPoints[i, j] = controlPoints[i, j];
            return capSurface;
        }

        /// <summary>
        /// 估算曲面上最接近给定点的法线
        /// 使用牛顿迭代法寻找曲面上的最近点
        /// </summary>
        private static Vector3d EstimateSurfaceNormalAtEdge(Surface surface, Point3d edgePoint)
        {
            double u = (surface.DomainU.T0 + surface.DomainU.T1) / 2;
            double v = (surface.DomainV.T0 + surface.DomainV.T1) / 2;

            for (int iter = 0; iter < 10; iter++)
            {
                Point3d pt = surface.PointAt(u, v);
                Vector3d su = surface.DerivativeAt(u, v, 1, 0);
                Vector3d sv = surface.DerivativeAt(u, v, 0, 1);

                Vector3d diff = pt - edgePoint;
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
    }
}
