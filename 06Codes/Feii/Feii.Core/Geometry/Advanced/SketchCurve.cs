using System;
using System.Collections.Generic;
using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Advanced
{
    /// <summary>
    /// 手绘曲线
    /// 对标 Rhino.Geometry.SketchCurve 和 FreeCAD Sketcher
    /// 从用户输入的点序列创建平滑曲线
    /// 算法：点采样→平滑处理→NURBS拟合
    /// </summary>
    public class SketchCurve
    {
        private List<Point3d> _inputPoints = new();
        private int _degree = 3;
        private double _tolerance = 0.001;
        private bool _closed;
        private double _smoothFactor = 0.5;

        /// <summary>输入点序列</summary>
        public List<Point3d> InputPoints { get => _inputPoints; set => _inputPoints = value ?? new(); }

        /// <summary>曲线度数（默认3）</summary>
        public int Degree { get => _degree; set => _degree = Math.Clamp(value, 1, 5); }

        /// <summary>拟合容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = Math.Max(1e-10, value); }

        /// <summary>是否闭合曲线</summary>
        public bool Closed { get => _closed; set => _closed = value; }

        /// <summary>平滑因子（0=无平滑，1=最大平滑）</summary>
        public double SmoothFactor { get => _smoothFactor; set => _smoothFactor = Math.Clamp(value, 0.0, 1.0); }

        /// <summary>
        /// 构造手绘曲线
        /// </summary>
        public SketchCurve() { }

        /// <summary>
        /// 构造手绘曲线
        /// </summary>
        /// <param name="points">输入点序列</param>
        public SketchCurve(List<Point3d> points)
        {
            _inputPoints = points ?? new();
        }

        /// <summary>
        /// 添加一个点到输入序列
        /// </summary>
        /// <param name="point">要添加的点</param>
        public void AddPoint(Point3d point)
        {
            _inputPoints.Add(point);
        }

        /// <summary>
        /// 清空输入点序列
        /// </summary>
        public void ClearPoints()
        {
            _inputPoints.Clear();
        }

        /// <summary>
        /// 从输入点序列创建NURBS曲线
        /// </summary>
        /// <returns>生成的NURBS曲线</returns>
        public Result<NurbsCurve> CreateCurve()
        {
            if (_inputPoints.Count < 2)
                return Result<NurbsCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要2个点");

            // Step 1: 预处理点序列（去除重复点、平滑）
            var processedPoints = PreprocessPoints(_inputPoints);

            if (processedPoints.Count < 2)
                return Result<NurbsCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "预处理后点数不足");

            // Step 2: 根据点数选择拟合方法
            NurbsCurve curve;

            if (processedPoints.Count <= _degree + 1)
            {
                // 点数较少，使用低阶插值
                int actualDegree = Math.Max(1, processedPoints.Count - 1);
                curve = CurveFitting.Interpolate(processedPoints, actualDegree);
            }
            else if (_smoothFactor > 0.7)
            {
                // 高平滑度，使用逼近拟合
                int controlPointCount = Math.Max(_degree + 1, processedPoints.Count / 3);
                curve = CurveFitting.Approximate(processedPoints, _degree, controlPointCount);
            }
            else
            {
                // 默认使用插值拟合
                curve = CurveFitting.Interpolate(processedPoints, _degree);
            }

            // Step 3: 如果是闭合曲线，处理闭合
            if (_closed && processedPoints.Count >= 3)
            {
                curve = MakeClosedCurve(curve, processedPoints);
            }

            return Result<NurbsCurve>.Success(curve);
        }

        /// <summary>
        /// 预处理点序列
        /// 去除重复点、应用平滑滤波
        /// </summary>
        private List<Point3d> PreprocessPoints(List<Point3d> points)
        {
            if (points.Count < 2)
                return points;

            var result = new List<Point3d>();

            // Step 1: 去除距离过近的点
            result.Add(points[0]);
            for (int i = 1; i < points.Count; i++)
            {
                double dist = points[i].DistanceTo(result[result.Count - 1]);
                if (dist > _tolerance)
                {
                    result.Add(points[i]);
                }
            }

            // Step 2: 应用平滑滤波（如果平滑因子>0）
            if (_smoothFactor > 0 && result.Count >= 3)
            {
                result = ApplySmoothing(result, _smoothFactor);
            }

            return result;
        }

        /// <summary>
        /// 应用平滑滤波
        /// 使用移动平均滤波
        /// </summary>
        private List<Point3d> ApplySmoothing(List<Point3d> points, double factor)
        {
            if (points.Count < 3)
                return points;

            var smoothed = new List<Point3d>();
            int windowSize = (int)(3 + factor * 5); // 窗口大小随平滑因子增加

            // 保持第一个点不变
            smoothed.Add(points[0]);

            // 对中间点应用加权平均
            for (int i = 1; i < points.Count - 1; i++)
            {
                double totalWeight = 0;
                double weightedX = 0, weightedY = 0, weightedZ = 0;

                int start = Math.Max(0, i - windowSize / 2);
                int end = Math.Min(points.Count - 1, i + windowSize / 2);

                for (int j = start; j <= end; j++)
                {
                    double weight = 1.0 - Math.Abs(j - i) * factor / windowSize;
                    weight = Math.Max(0.1, weight);

                    totalWeight += weight;
                    weightedX += points[j].X * weight;
                    weightedY += points[j].Y * weight;
                    weightedZ += points[j].Z * weight;
                }

                smoothed.Add(new Point3d(
                    weightedX / totalWeight,
                    weightedY / totalWeight,
                    weightedZ / totalWeight));
            }

            // 保持最后一个点不变
            smoothed.Add(points[points.Count - 1]);

            return smoothed;
        }

        /// <summary>
        /// 将曲线转换为闭合曲线
        /// </summary>
        private NurbsCurve MakeClosedCurve(NurbsCurve curve, List<Point3d> points)
        {
            // 简化实现：确保起点和终点连接
            // 完整实现需要：周期性节点向量、控制点复制

            // 如果起点和终点距离很近，认为已经闭合
            double dist = points[0].DistanceTo(points[points.Count - 1]);
            if (dist < _tolerance * 10)
            {
                return curve; // 已经闭合
            }

            // 否则，添加一个额外的点连接起点和终点
            var closedPoints = new List<Point3d>(points);
            closedPoints.Add(points[0]); // 添加起点作为终点

            return CurveFitting.Interpolate(closedPoints, _degree);
        }

        /// <summary>
        /// 简化曲线（减少控制点数量）
        /// </summary>
        /// <param name="tolerance">简化容差</param>
        /// <returns>简化后的曲线</returns>
        public Result<NurbsCurve> Simplify(double tolerance)
        {
            if (_inputPoints.Count < 2)
                return Result<NurbsCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "至少需要2个点");

            // 使用Douglas-Peucker算法简化点序列
            var simplifiedPoints = DouglasPeucker(_inputPoints, tolerance);

            if (simplifiedPoints.Count < 2)
                return Result<NurbsCurve>.Failure(ErrorCodes.Geom.InvalidGeometry, "简化后点数不足");

            // 使用简化后的点创建曲线
            var curve = CurveFitting.Interpolate(simplifiedPoints, _degree);

            return Result<NurbsCurve>.Success(curve);
        }

        /// <summary>
        /// Douglas-Peucker算法简化点序列
        /// </summary>
        private List<Point3d> DouglasPeucker(List<Point3d> points, double tolerance)
        {
            if (points.Count <= 2)
                return points;

            // 找到距离起点-终点连线最远的点
            double maxDist = 0;
            int maxIndex = 0;

            var line = new Line(points[0], points[points.Count - 1]);

            for (int i = 1; i < points.Count - 1; i++)
            {
                double dist = DistanceToLine(points[i], line);
                if (dist > maxDist)
                {
                    maxDist = dist;
                    maxIndex = i;
                }
            }

            // 如果最大距离大于容差，递归简化
            if (maxDist > tolerance)
            {
                var left = DouglasPeucker(points.Take(maxIndex + 1).ToList(), tolerance);
                var right = DouglasPeucker(points.Skip(maxIndex).ToList(), tolerance);

                var result = new List<Point3d>(left);
                result.AddRange(right.Skip(1)); // 避免重复中间点
                return result;
            }
            else
            {
                // 所有中间点都可以省略
                return new List<Point3d> { points[0], points[points.Count - 1] };
            }
        }

        /// <summary>
        /// 计算点到直线的距离
        /// </summary>
        private static double DistanceToLine(Point3d point, Line line)
        {
            var v = line.Direction;
            var w = point - line.From;

            // 投影长度
            double proj = w.Dot(v);

            // 垂直距离
            var perpendicular = w - v * proj;
            return perpendicular.Length;
        }
    }
}