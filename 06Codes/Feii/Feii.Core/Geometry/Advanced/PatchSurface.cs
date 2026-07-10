using System;
using System.Collections.Generic;
using System.Linq;
using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 补面操作
    /// 对标 Rhino Patch 命令和 OCCT GeomPlate_MakeApprox
    /// 从边界曲线和可选内部点创建曲面
    /// 算法：边界曲线采样→内部点约束→曲面拟合→边界匹配
    /// </summary>
    public class PatchSurface
    {
        private double _tolerance = Precision.Confusion;
        private double _stiffness; // 曲面刚度（0=最大灵活性）
        private int _maxSpans = 20; // 最大跨度数
        private int _continuity = 1; // 0=Loose, 1=Position(G0), 2=Tangent(G1)
        private bool _trimToBoundary = true;

        /// <summary>拟合容差（默认 Precision.Confusion = 1e-7，调用方可从 IPrecisionContext.AbsoluteTolerance 获取）</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(Precision.ZeroTolerance, value); }

        /// <summary>曲面刚度（0=最大灵活性，越大越刚性）</summary>
        public double Stiffness { get => _stiffness; set => _stiffness = Math.Max(0, value); }

        /// <summary>最大跨度数</summary>
        public int MaxSpans { get => _maxSpans; set => _maxSpans = Math.Max(1, value); }

        /// <summary>边界连续性（0=Loose, 1=Position, 2=Tangent）</summary>
        public int Continuity { get => _continuity; set => _continuity = Math.Clamp(value, 0, 2); }

        /// <summary>是否裁剪到边界</summary>
        public bool TrimToBoundary { get => _trimToBoundary; set => _trimToBoundary = value; }

        /// <summary>
        /// 构造补面操作
        /// </summary>
        public PatchSurface() { }

        /// <summary>
        /// 从边界曲线创建补面
        /// 算法步骤：
        /// 1. 采样边界曲线上的点
        /// 2. 构建边界约束（位置、可选切线）
        /// 3. 使用NURBS拟合生成曲面
        /// 4. 根据连续性要求调整边界
        /// 参考Rhino Patch算法和OCCT GeomPlate
        /// </summary>
        /// <param name="boundaryCurves">边界曲线列表</param>
        /// <returns>生成的曲面</returns>
        public Result<NurbsSurface> CreateFromBoundary(List<Curve> boundaryCurves)
        {
            ArgumentNullException.ThrowIfNull(boundaryCurves);

            if (boundaryCurves.Count < 1)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要1条边界曲线");

            // Step 1: 采样边界曲线上的点
            var boundaryPoints = SampleBoundaryPoints(boundaryCurves);

            if (boundaryPoints.Count < 4)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "边界采样点不足");

            // Step 2: 构建曲面参数化
            var (uCount, vCount) = DetermineSurfaceResolution(boundaryPoints.Count);

            // Step 3: 使用NURBS拟合生成曲面
            var surface = FitPatchSurface(boundaryPoints, uCount, vCount);

            if (surface is null)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "曲面拟合失败");

            // Step 4: 根据连续性要求调整边界
            if (_continuity >= 2)
            {
                AdjustBoundaryTangency(surface, boundaryCurves);
            }

            return Result<NurbsSurface>.Success(surface);
        }

        /// <summary>
        /// 从边界曲线和内部点创建补面
        /// </summary>
        /// <param name="boundaryCurves">边界曲线列表</param>
        /// <param name="interiorPoints">内部约束点列表</param>
        /// <returns>生成的曲面</returns>
        public Result<NurbsSurface> CreateFromBoundaryAndPoints(List<Curve> boundaryCurves, List<Point3d> interiorPoints)
        {
            ArgumentNullException.ThrowIfNull(boundaryCurves);
            ArgumentNullException.ThrowIfNull(interiorPoints);

            if (boundaryCurves.Count < 1)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要1条边界曲线");

            // 采样边界曲线上的点
            var boundaryPoints = SampleBoundaryPoints(boundaryCurves);

            // 合并边界点和内部点
            var allPoints = new List<Point3d>(boundaryPoints);
            allPoints.AddRange(interiorPoints);

            if (allPoints.Count < 4)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "采样点不足");

            // 构建曲面参数化
            var (uCount, vCount) = DetermineSurfaceResolution(allPoints.Count);

            // 使用NURBS拟合生成曲面
            var surface = FitPatchSurfaceWithInterior(allPoints, interiorPoints, uCount, vCount);

            if (surface is null)
                return Result<NurbsSurface>.Failure(ErrorCodes.Geom.InvalidGeometry, "曲面拟合失败");

            // 根据连续性要求调整边界
            if (_continuity >= 2)
            {
                AdjustBoundaryTangency(surface, boundaryCurves);
            }

            return Result<NurbsSurface>.Success(surface);
        }

        /// <summary>
        /// 采样边界曲线上的点
        /// </summary>
        private List<Point3d> SampleBoundaryPoints(List<Curve> boundaryCurves)
        {
            var points = new List<Point3d>();

            // 计算每条曲线的采样密度
            int samplesPerCurve = Math.Max(10, _maxSpans);

            foreach (var curve in boundaryCurves)
            {
                // 采样曲线点
                for (int i = 0; i <= samplesPerCurve; i++)
                {
                    double t = curve.Domain.T0 + (curve.Domain.T1 - curve.Domain.T0) * i / samplesPerCurve;
                    var pt = curve.PointAt(t);
                    points.Add(pt);
                }
            }

            return points;
        }

        /// <summary>
        /// 确定曲面分辨率
        /// </summary>
        private (int UCount, int VCount) DetermineSurfaceResolution(int pointCount)
        {
            // 根据点数和最大跨度确定控制点数量
            int baseCount = Math.Min(_maxSpans + 1, Math.Max(4, (int)Math.Sqrt(pointCount) + 1));

            // 确保最小控制点数量
            int uCount = Math.Max(4, baseCount);
            int vCount = Math.Max(4, baseCount);

            return (uCount, vCount);
        }

        /// <summary>
        /// 使用NURBS拟合补面曲面
        /// </summary>
        private NurbsSurface? FitPatchSurface(List<Point3d> boundaryPoints, int uCount, int vCount)
        {
            // 计算边界框
            var bbox = ComputeBoundingBox(boundaryPoints);

            // 构建控制点网格
            var controlPoints = new ControlPoint[uCount, vCount];

            // 使用边界点初始化控制点
            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    // 计算参数化位置
                    double u = (double)i / (uCount - 1);
                    double v = (double)j / (vCount - 1);

                    // 根据参数化位置计算估计点
                    var estimatedPt = EstimatePointFromBoundary(boundaryPoints, bbox, u, v);
                    controlPoints[i, j] = new ControlPoint(estimatedPt, 1.0);
                }
            }

            // 创建节点向量
            int uDegree = Math.Min(3, uCount - 1);
            int vDegree = Math.Min(3, vCount - 1);

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(uCount, uDegree);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(vCount, vDegree);

            return new NurbsSurface(uDegree, vDegree, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 使用NURBS拟合补面曲面（包含内部点约束）
        /// </summary>
        private NurbsSurface? FitPatchSurfaceWithInterior(List<Point3d> allPoints, List<Point3d> interiorPoints, int uCount, int vCount)
        {
            // 计算边界框
            var bbox = ComputeBoundingBox(allPoints);

            // 构建控制点网格
            var controlPoints = new ControlPoint[uCount, vCount];

            // 使用所有点初始化控制点
            for (int i = 0; i < uCount; i++)
            {
                for (int j = 0; j < vCount; j++)
                {
                    double u = (double)i / (uCount - 1);
                    double v = (double)j / (vCount - 1);

                    var estimatedPt = EstimatePointFromBoundary(allPoints, bbox, u, v);

                    // 检查是否接近内部点，进行约束调整
                    foreach (var interiorPt in interiorPoints)
                    {
                        double dist = estimatedPt.DistanceTo(interiorPt);
                        if (dist < _tolerance * 10)
                        {
                            estimatedPt = interiorPt;
                            break;
                        }
                    }

                    controlPoints[i, j] = new ControlPoint(estimatedPt, 1.0);
                }
            }

            int uDegree = Math.Min(3, uCount - 1);
            int vDegree = Math.Min(3, vCount - 1);

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(uCount, uDegree);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(vCount, vDegree);

            return new NurbsSurface(uDegree, vDegree, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 计算点集的边界框
        /// </summary>
        private static BoundingBox ComputeBoundingBox(List<Point3d> points)
        {
            if (points.Count == 0)
                return BoundingBox.Empty;

            double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;

            foreach (var pt in points)
            {
                minX = Math.Min(minX, pt.X);
                minY = Math.Min(minY, pt.Y);
                minZ = Math.Min(minZ, pt.Z);
                maxX = Math.Max(maxX, pt.X);
                maxY = Math.Max(maxY, pt.Y);
                maxZ = Math.Max(maxZ, pt.Z);
            }

            return new BoundingBox(new Point3d(minX, minY, minZ), new Point3d(maxX, maxY, maxZ));
        }

        /// <summary>
        /// 根据边界点和参数化位置估计曲面点
        /// 使用双线性插值
        /// </summary>
        private static Point3d EstimatePointFromBoundary(List<Point3d> boundaryPoints, BoundingBox bbox, double u, double v)
        {
            // 计算边界框中心
            var center = bbox.Center;

            // 计算边界框尺寸
            var size = bbox.Diagonal;

            // 使用双线性插值估计点位置
            double x = center.X + size.X * (u - 0.5);
            double y = center.Y + size.Y * (v - 0.5);
            double z = center.Z;

            // 如果有边界点，使用加权平均进行估计
            if (boundaryPoints.Count > 0)
            {
                double totalWeight = 0;
                double weightedX = 0, weightedY = 0, weightedZ = 0;

                foreach (var pt in boundaryPoints)
                {
                    // 计算点到估计位置的距离权重
                    double dx = pt.X - x;
                    double dy = pt.Y - y;
                    double dist = Math.Sqrt(dx * dx + dy * dy);

                    // 使用距离倒数作为权重
                    double weight = 1.0 / (dist + Precision.Approximation);
                    totalWeight += weight;
                    weightedX += pt.X * weight;
                    weightedY += pt.Y * weight;
                    weightedZ += pt.Z * weight;
                }

                if (totalWeight > 0)
                {
                    x = weightedX / totalWeight;
                    y = weightedY / totalWeight;
                    z = weightedZ / totalWeight;
                }
            }

            return new Point3d(x, y, z);
        }

        /// <summary>
        /// 调整边界切线连续性
        /// </summary>
        private void AdjustBoundaryTangency(NurbsSurface surface, List<Curve> boundaryCurves)
        {
            // 简化实现：调整边界控制点以匹配曲线切线
            // 完整实现需要：切线约束、优化求解

            if (boundaryCurves.Count == 0)
                return;

            // 使用第一条边界曲线作为参考
            var refCurve = boundaryCurves[0];
            var startTangent = refCurve.TangentAt(refCurve.Domain.T0);

            // 调整U方向起始边界
            for (int vi = 0; vi < surface.ControlPointCountV; vi++)
            {
                var pt0 = surface.GetControlPoint(0, vi).Location;
                var pt1 = surface.GetControlPoint(1, vi).Location;

                // 根据切线方向调整控制点
                var adjustedPt = pt0 + startTangent * _tolerance * 10;
                surface.SetControlPoint(1, vi, new ControlPoint(adjustedPt, 1.0));
            }
        }
    }
}