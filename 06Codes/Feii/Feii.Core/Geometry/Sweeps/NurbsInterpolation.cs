using Feii.Core.Geometry.Curves;
using Feii.Core.Geometry.Surfaces;

namespace Feii.Core.Geometry.Sweeps
{
    /// <summary>
    /// NURBS插值数学工具
    /// 提供曲线/曲面插值的通用计算方法，供SweepOneRail/SweepTwoRail等共享使用
    /// 遵循唯一实现原则，避免在多个类中重复相同的NURBS数学代码
    /// </summary>
    internal static class NurbsInterpolation
    {
        /// <summary>
        /// 从采样点列表创建NurbsSurface
        /// 先沿V方向插值每个截面，再沿U方向插值控制点列
        /// <param name="sections">截面采样点列表</param>
        /// <param name="refitTolerance">拟合容差：相邻采样点距离小于此值视为退化，跳过以避免奇异矩阵</param>
        /// </summary>
        public static NurbsSurface CreateNurbsSurfaceFromSections(List<List<Point3d>> sections, double refitTolerance)
        {
            int uCount = sections.Count;
            int vCount = sections[0].Count;
            int degreeU = Math.Min(3, uCount - 1);
            int degreeV = Math.Min(3, vCount - 1);

            // 退化点过滤：移除距离前一点小于 refitTolerance 的采样点，避免线性系统奇异
            // 参考 OCCT GeomAPI_PointsToBSpline 的退化点处理
            double tol = refitTolerance > 0 ? refitTolerance : Precision.Confusion;
            var filteredSections = new List<List<Point3d>>(uCount);
            foreach (var section in sections)
            {
                var filtered = new List<Point3d>(section.Count);
                foreach (var pt in section)
                {
                    if (filtered.Count == 0 || filtered[^1].DistanceTo(pt) >= tol)
                        filtered.Add(pt);
                }
                // 保证至少2个点
                if (filtered.Count < 2 && section.Count > 0)
                    filtered.Add(section[^1]);
                filteredSections.Add(filtered);
            }

            var interpolatedV = new List<List<Point3d>>();
            for (int i = 0; i < uCount; i++)
            {
                var controlPointsV = InterpolateCurvePoints(filteredSections[i], degreeV);
                interpolatedV.Add(controlPointsV);
            }

            int cpV = interpolatedV[0].Count;

            var controlPointsGrid = new List<List<Point3d>>();
            for (int j = 0; j < cpV; j++)
            {
                var column = new List<Point3d>();
                for (int i = 0; i < uCount; i++)
                {
                    column.Add(interpolatedV[i][j]);
                }
                var controlPointsU = InterpolateCurvePoints(column, degreeU);
                controlPointsGrid.Add(controlPointsU);
            }

            int cpU = controlPointsGrid[0].Count;

            var controlPoints = new ControlPoint[cpU, cpV];
            for (int i = 0; i < cpU; i++)
            {
                for (int j = 0; j < cpV; j++)
                {
                    controlPoints[i, j] = new ControlPoint(controlPointsGrid[j][i]);
                }
            }

            var knotsU = GeometryMath.CreateClampedUniformKnotVector(cpU, degreeU);
            var knotsV = GeometryMath.CreateClampedUniformKnotVector(cpV, degreeV);

            return new NurbsSurface(degreeU, degreeV, knotsU, knotsV, controlPoints);
        }

        /// <summary>
        /// 通过采样点插值NURBS曲线控制点
        /// 使用弦长参数化 + B样条基矩阵 + 高斯消元求解
        /// </summary>
        public static List<Point3d> InterpolateCurvePoints(List<Point3d> points, int degree)
        {
            int n = points.Count - 1;
            if (n < degree) degree = n;
            if (degree < 1) degree = 1;

            var uk = ComputeChordLengthParameters(points);
            var knots = ComputeInterpolationKnots(n, degree, uk);

            var coefficients = BuildBasisMatrix(n, degree, knots, uk);
            var controlPoints = SolveLinearSystem(coefficients, points);

            return controlPoints;
        }

        /// <summary>
        /// 弦长参数化
        /// NURBS Book 式(9.5)
        /// </summary>
        public static List<double> ComputeChordLengthParameters(List<Point3d> points)
        {
            var uk = new List<double> { 0.0 };
            double totalLength = 0;

            for (int i = 1; i < points.Count; i++)
            {
                totalLength += points[i].DistanceTo(points[i - 1]);
            }

            if (totalLength < GeometryMath.Epsilon)
            {
                for (int i = 1; i < points.Count; i++)
                    uk.Add((double)i / (points.Count - 1));
                return uk;
            }

            for (int i = 1; i < points.Count - 1; i++)
            {
                double d = 0;
                for (int j = 1; j <= i; j++)
                    d += points[j].DistanceTo(points[j - 1]);
                uk.Add(d / totalLength);
            }
            uk.Add(1.0);

            return uk;
        }

        /// <summary>
        /// 计算插值节点向量
        /// NURBS Book 式(9.8) — 平均化方法
        /// </summary>
        public static List<double> ComputeInterpolationKnots(int n, int degree, List<double> uk)
        {
            var knots = new List<double>();

            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            for (int j = 1; j <= n - degree; j++)
            {
                double sum = 0;
                for (int i = j; i <= j + degree - 1; i++)
                    sum += uk[i];
                knots.Add(sum / degree);
            }

            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        /// <summary>
        /// 构建B样条基矩阵
        /// </summary>
        public static double[,] BuildBasisMatrix(int n, int degree, List<double> knots, List<double> uk)
        {
            var matrix = new double[n + 1, n + 1];

            for (int i = 0; i <= n; i++)
            {
                var basisValues = ComputeBasisValues(degree, knots, uk[i], n);
                for (int j = 0; j <= n; j++)
                {
                    matrix[i, j] = basisValues[j];
                }
            }

            return matrix;
        }

        /// <summary>
        /// 计算B样条基函数值
        /// 使用Cox-de Boor递推公式的优化版本
        /// </summary>
        public static double[] ComputeBasisValues(int degree, List<double> knots, double t, int n)
        {
            var N = new double[n + 1];

            int span = FindKnotSpan(degree, knots, t, n);

            var basis = new double[degree + 1];
            var left = new double[degree + 1];
            var right = new double[degree + 1];

            basis[0] = 1.0;
            for (int j = 1; j <= degree; j++)
            {
                left[j] = t - knots[span + 1 - j];
                right[j] = knots[span + j] - t;

                double saved = 0.0;
                for (int r = 0; r < j; r++)
                {
                    double denom = right[r + 1] + left[j - r];
                    double temp = Math.Abs(denom) < 1e-15 ? 0 : basis[r] / denom;
                    basis[r] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                basis[j] = saved;
            }

            for (int j = 0; j <= degree; j++)
            {
                int idx = span - degree + j;
                if (idx >= 0 && idx <= n)
                    N[idx] = basis[j];
            }

            return N;
        }

        /// <summary>
        /// 查找参数t所在的节点区间
        /// 二分查找，复杂度O(log n)
        /// </summary>
        public static int FindKnotSpan(int degree, List<double> knots, double t, int n)
        {
            if (t >= knots[n + 1]) return n;
            if (t <= knots[degree]) return degree;

            int low = degree;
            int high = n + 1;
            int mid = (low + high) / 2;

            while (t < knots[mid] || t >= knots[mid + 1])
            {
                if (t < knots[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }

            return mid;
        }

        /// <summary>
        /// 求解线性系统（高斯消元法，带部分主元选取）
        /// 用于从B样条基矩阵和采样点求解控制点
        /// </summary>
        public static List<Point3d> SolveLinearSystem(double[,] matrix, List<Point3d> rhs)
        {
            int n = rhs.Count;
            var augmented = new double[n, n + 3];

            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                    augmented[i, j] = matrix[i, j];
                augmented[i, n] = rhs[i].X;
                augmented[i, n + 1] = rhs[i].Y;
                augmented[i, n + 2] = rhs[i].Z;
            }

            for (int col = 0; col < n; col++)
            {
                int maxRow = col;
                for (int row = col + 1; row < n; row++)
                {
                    if (Math.Abs(augmented[row, col]) > Math.Abs(augmented[maxRow, col]))
                        maxRow = row;
                }

                for (int j = 0; j < n + 3; j++)
                {
                    (augmented[col, j], augmented[maxRow, j]) = (augmented[maxRow, j], augmented[col, j]);
                }

                double pivot = augmented[col, col];
                if (Math.Abs(pivot) < 1e-15)
                    continue;

                for (int j = col; j < n + 3; j++)
                    augmented[col, j] /= pivot;

                for (int row = 0; row < n; row++)
                {
                    if (row == col) continue;
                    double factor = augmented[row, col];
                    for (int j = col; j < n + 3; j++)
                        augmented[row, j] -= factor * augmented[col, j];
                }
            }

            var result = new List<Point3d>();
            for (int i = 0; i < n; i++)
            {
                result.Add(new Point3d(augmented[i, n], augmented[i, n + 1], augmented[i, n + 2]));
            }

            return result;
        }

        /// <summary>
        /// 在曲线上均匀采样参数值
        /// </summary>
        public static List<double> SampleCurveParameters(Curve curve, int sampleCount)
        {
            var parameters = new List<double>(sampleCount);
            var domain = curve.Domain;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = domain.T0 + (domain.T1 - domain.T0) * i / (sampleCount - 1);
                parameters.Add(t);
            }

            return parameters;
        }

        /// <summary>
        /// 在截面曲线上采样点
        /// </summary>
        public static List<Point3d> SampleSectionCurve(Curve crossSection, int sampleCount)
        {
            var points = new List<Point3d>(sampleCount);
            var domain = crossSection.Domain;

            for (int i = 0; i < sampleCount; i++)
            {
                double t = domain.T0 + (domain.T1 - domain.T0) * i / (sampleCount - 1);
                points.Add(crossSection.PointAt(t));
            }

            return points;
        }

        /// <summary>
        /// 计算截面参数位置
        /// 如果用户提供了参数则直接使用，否则均匀分布
        /// </summary>
        public static List<double> ComputeSectionParameters(List<double>? sectionParameters, int sectionCount)
        {
            if (sectionParameters is not null && sectionParameters.Count == sectionCount)
                return sectionParameters;

            var result = new List<double>(sectionCount);
            for (int i = 0; i < sectionCount; i++)
                result.Add((double)i / (sectionCount - 1));
            return result;
        }
    }
}
