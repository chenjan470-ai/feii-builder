namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// NURBS曲线拟合功能
    /// 参考GShark的Fitting.Curve实现和《The NURBS Book》第9章算法
    /// 提供三种拟合模式：
    /// 1. 全局插值 - 曲线精确通过所有数据点（Algorithm A9.1）
    /// 2. 带切线约束插值 - 指定端点切线方向的插值（Equation 9.11-9.12）
    /// 3. 最小二乘逼近 - 控制点数少于数据点数的近似拟合（Algorithm A9.6）
    /// </summary>
    public static class CurveFitting
    {
        #region 公共接口

        /// <summary>
        /// 通过一组点进行全局插值拟合NURBS曲线
        /// 曲线精确通过所有输入点
        /// 参考《The NURBS Book》Algorithm A9.1 (pp.369-370)
        /// </summary>
        /// <param name="points">插值点列表（至少degree+1个点）</param>
        /// <param name="degree">曲线度数（默认3）</param>
        /// <param name="centripetal">是否使用向心参数化（默认true，比弦长参数化更稳定）</param>
        /// <returns>通过所有插值点的NURBS曲线</returns>
        public static NurbsCurve Interpolate(List<Point3d> points, int degree = 3, bool centripetal = true)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < degree + 1)
                throw new ArgumentException($"需要至少{degree + 1}个点来拟合{degree}阶曲线", nameof(points));

            var parameters = ComputeParameters(points, centripetal);
            var knots = ComputeInterpolationKnots(parameters, degree, hasTangents: false);

            var coeffMatrix = BuildBasisCoefficientMatrix(parameters, knots, degree, pointCount: points.Count, hasTangents: false);
            var controlPoints = SolveControlPoints(coeffMatrix, points);

            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 带端点切线约束的插值拟合
        /// 在精确通过所有点的同时，满足指定的起点和终点切线方向
        /// 参考《The NURBS Book》Equation 9.11-9.12
        /// </summary>
        /// <param name="points">插值点列表</param>
        /// <param name="degree">曲线度数</param>
        /// <param name="startTangent">起点切线方向（将被单位化）</param>
        /// <param name="endTangent">终点切线方向（将被单位化）</param>
        /// <param name="centripetal">是否使用向心参数化</param>
        /// <returns>满足切线约束的插值NURBS曲线</returns>
        public static NurbsCurve InterpolateWithTangents(
            List<Point3d> points, int degree,
            Vector3d startTangent, Vector3d endTangent,
            bool centripetal = true)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < 2)
                throw new ArgumentException("至少需要2个点", nameof(points));
            if (startTangent.Length < 1e-10)
                throw new ArgumentException("起点切线不能为零向量", nameof(startTangent));
            if (endTangent.Length < 1e-10)
                throw new ArgumentException("终点切线不能为零向量", nameof(endTangent));

            startTangent.Unitize();
            endTangent.Unitize();

            var parameters = ComputeParameters(points, centripetal);
            var knots = ComputeInterpolationKnots(parameters, degree, hasTangents: true);

            var coeffMatrix = BuildBasisCoefficientMatrix(parameters, knots, degree, pointCount: points.Count, hasTangents: true);
            var controlPoints = SolveControlPointsWithTangents(coeffMatrix, points, knots, degree, startTangent, endTangent);

            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 最小二乘逼近拟合
        /// 当控制点数量少于数据点时使用，生成平滑的近似曲线
        /// 参考《The NURBS Book》Section 9.4 (pp.380-386) Algorithm A9.6
        /// </summary>
        /// <param name="points">数据点列表</param>
        /// <param name="degree">曲线度数</param>
        /// <param name="controlPointCount">目标控制点数量（degree+1 <= controlPointCount <= points.Count）</param>
        /// <param name="centripetal">是否使用向心参数化</param>
        /// <returns>最小二乘逼近的NURBS曲线</returns>
        public static NurbsCurve Approximate(
            List<Point3d> points, int degree, int controlPointCount,
            bool centripetal = true)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < 2)
                throw new ArgumentException("至少需要2个点", nameof(points));
            if (controlPointCount < degree + 1)
                throw new ArgumentException($"控制点数量必须至少为{degree + 1}", nameof(controlPointCount));
            if (controlPointCount > points.Count)
                throw new ArgumentException("控制点数量不能超过数据点数量", nameof(controlPointCount));

            var parameters = ComputeParameters(points, centripetal);
            var knots = ComputeApproximationKnots(parameters, degree, controlPointCount, points.Count);

            var basisMatrix = BuildApproximationBasisMatrix(parameters, knots, degree, controlPointCount);
            var controlPoints = SolveApproximationControlPoints(basisMatrix, parameters, knots, degree, points, controlPointCount);

            return new NurbsCurve(degree, knots, controlPoints);
        }

        #endregion

        #region 参数化方法

        /// <summary>
        /// 计算数据点的参数值
        /// 支持弦长参数化和向心参数化
        /// 向心参数化（centripetal=true）对尖角和急转弯更稳定
        /// 参考 The NURBS Book Eq 9.4-9.5
        /// </summary>
        private static List<double> ComputeParameters(List<Point3d> points, bool centripetal)
        {
            int n = points.Count;
            var chordLengths = new double[n];
            chordLengths[0] = 0;
            double totalLength = 0;

            for (int i = 1; i < n; i++)
            {
                double dist = points[i].DistanceTo(points[i - 1]);
                // 向心参数化取距离的平方根，弦长参数化直接取距离
                chordLengths[i] = centripetal ? Math.Sqrt(dist) : dist;
                totalLength += chordLengths[i];
            }

            // 防止总长度为零
            if (totalLength < GeometryMath.Epsilon)
            {
                var result = new List<double>(n) { 0 };
                for (int i = 1; i < n - 1; i++)
                    result.Add((double)i / (n - 1));
                result.Add(1.0);
                return result;
            }

            var parameters = new List<double>(n) { 0 };
            for (int i = 1; i < n - 1; i++)
            {
                double sum = 0;
                for (int j = 1; j <= i; j++)
                    sum += chordLengths[j];
                parameters.Add(sum / totalLength);
            }
            parameters.Add(1.0);

            return parameters;
        }

        #endregion

        #region 节点向量计算

        /// <summary>
        /// 计算插值用的节点向量
        /// 使用平均参数化方法（The NURBS Book Eq 9.8）
        /// </summary>
        private static List<double> ComputeInterpolationKnots(List<double> parameters, int degree, bool hasTangents)
        {
            var knots = new List<double>();
            // 起始端重复degree+1次
            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            // 内部节点使用平均参数化
            int start = hasTangents ? 0 : 1;
            int end = hasTangents ? parameters.Count - degree : parameters.Count - degree;

            for (int i = start; i < end; i++)
            {
                double weightSum = 0;
                for (int j = 0; j < degree; j++)
                    weightSum += parameters[i + j];
                knots.Add(weightSum / degree);
            }

            // 末端重复degree+1次
            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        /// <summary>
        /// 计算逼近用的节点向量
        /// 参考 The NURBS Book Eq 9.68-9.69
        /// </summary>
        private static List<double> ComputeApproximationKnots(List<double> parameters, int degree, int numCtrlPts, int numPts)
        {
            var knots = new List<double>();
            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);

            double d = (double)numPts / (numCtrlPts - degree);

            for (int j = 1; j < numCtrlPts - degree; j++)
            {
                int i = (int)(j * d);
                double alpha = (j * d) - i;
                double knotVal = (1.0 - alpha) * parameters[Math.Max(0, i - 1)] + alpha * parameters[Math.Min(i, parameters.Count - 1)];
                knots.Add(knotVal);
            }

            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return knots;
        }

        #endregion

        #region B样条基函数求值

        /// <summary>
        /// 求单个B样条基函数值
        /// 使用Cox-de Boor递推公式的迭代版本
        /// </summary>
        private static double EvaluateSingleBasis(int degree, List<double> knots, int spanIndex, double parameter)
        {
            var basis = new double[degree + 1];
            basis[0] = 1.0;

            var left = new double[degree + 1];
            var right = new double[degree + 1];

            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[spanIndex + 1 - j];
                right[j] = knots[spanIndex + j] - parameter;
                double saved = 0.0;

                for (int r = 0; r < j; r++)
                {
                    double temp = basis[r] / (right[r + 1] + left[j - r]);
                    basis[r] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                basis[j] = saved;
            }

            return basis[degree];
        }

        /// <summary>
        /// 求跨度内所有B样条基函数值
        /// 返回degree+1个基函数值
        /// </summary>
        private static double[] EvaluateAllBasisInSpan(int degree, List<double> knots, int spanIndex, double parameter)
        {
            var basis = new double[degree + 1];
            basis[0] = 1.0;

            var left = new double[degree + 1];
            var right = new double[degree + 1];

            for (int j = 1; j <= degree; j++)
            {
                left[j] = parameter - knots[spanIndex + 1 - j];
                right[j] = knots[spanIndex + j] - parameter;
                double saved = 0.0;

                for (int r = 0; r < j; r++)
                {
                    double temp = basis[r] / (right[r + 1] + left[j - r]);
                    basis[r] = saved + right[r + 1] * temp;
                    saved = left[j - r] * temp;
                }
                basis[j] = saved;
            }

            return basis;
        }

        /// <summary>
        /// 查找参数所在的节点区间
        /// 参考 The NURBS Book Algorithm A2.1
        /// </summary>
        private static int FindKnotSpan(List<double> knots, int degree, double parameter)
        {
            int n = knots.Count - degree - 2;
            if (parameter >= knots[n + 1])
                return n;

            int low = degree;
            int high = n + 1;
            int mid = (low + high) / 2;

            while (parameter < knots[mid] || parameter >= knots[mid + 1])
            {
                if (parameter < knots[mid])
                    high = mid;
                else
                    low = mid;
                mid = (low + high) / 2;
            }
            return mid;
        }

        #endregion

        #region 系数矩阵构建

        /// <summary>
        /// 构建插值问题的基函数系数矩阵
        /// 矩阵元素为N_i,p(t_j)，即第i个基函数在第j个参数处的值
        /// </summary>
        private static double[,] BuildBasisCoefficientMatrix(
            List<double> parameters, List<double> knots, int degree,
            int pointCount, bool hasTangents)
        {
            int dim = hasTangents ? pointCount + 1 : pointCount - 1;
            int matrixRows = parameters.Count;
            int matrixCols = dim;

            var matrix = new double[matrixRows, matrixCols];

            for (int row = 0; row < matrixRows; row++)
            {
                double u = parameters[row];
                int span = FindKnotSpan(knots, degree, u);
                double[] basisValues = EvaluateAllBasisInSpan(degree, knots, span, u);

                int colStart = span - degree;
                for (int k = 0; k <= degree && colStart + k < matrixCols; k++)
                {
                    if (colStart + k >= 0)
                        matrix[row, colStart + k] = basisValues[k];
                }
            }

            if (!hasTangents)
                return matrix;

            // 扩展矩阵以容纳切线约束
            var expandedMatrix = new double[matrixRows + 2, matrixCols + 2];

            for (int r = 0; r < matrixRows; r++)
                for (int c = 0; c < matrixCols; c++)
                    expandedMatrix[r, c] = matrix[r, c];

            // 切线约束：差分格式
            expandedMatrix[1, 0] = -1.0;
            expandedMatrix[1, 1] = 1.0;
            expandedMatrix[matrixRows, matrixCols] = -1.0;
            expandedMatrix[matrixRows, matrixCols + 1] = 1.0;

            return expandedMatrix;
        }

        /// <summary>
        /// 构建逼近问题的基函数矩阵
        /// 只包含内部控制点对应的基函数值
        /// </summary>
        private static double[,] BuildApproximationBasisMatrix(
            List<double> parameters, List<double> knots, int degree, int numCtrlPts)
        {
            int rows = parameters.Count - 1;
            int cols = numCtrlPts - 2;

            var matrix = new double[rows, cols];

            for (int i = 1; i < parameters.Count - 1; i++)
            {
                for (int j = 1; j < numCtrlPts - 1; j++)
                {
                    matrix[i - 1, j - 1] = EvaluateSingleBasis(degree, knots, j, parameters[i]);
                }
            }

            return matrix;
        }

        #endregion

        #region 线性方程组求解

        /// <summary>
        /// 求解插值控制点
        /// 对每个坐标分量独立求解线性方程组
        /// </summary>
        private static List<ControlPoint> SolveControlPoints(double[,] coeffMatrix, List<Point3d> points)
        {
            int rowCount = coeffMatrix.GetLength(0);
            int colCount = coeffMatrix.GetLength(1);

            var (lu, perm) = LUDecompose(coeffMatrix);

            var result = new List<ControlPoint>();
            for (int dim = 0; dim < 3; dim++)
            {
                var rhs = new double[rowCount];
                for (int i = 0; i < rowCount; i++)
                    rhs[i] = GetPointComponent(points[i], dim);

                var solution = LUSolve(lu, perm, rhs);
                for (int i = 0; i < solution.Length; i++)
                {
                    if (dim == 0)
                        result.Add(new ControlPoint(Point3d.Origin));
                    SetControlPointComponent(result[i], dim, solution[i]);
                }
            }

            return result;
        }

        /// <summary>
        /// 求解带切线约束的插值控制点
        /// 切线约束通过差分格式嵌入方程组
        /// </summary>
        private static List<ControlPoint> SolveControlPointsWithTangents(
            double[,] coeffMatrix, List<Point3d> points,
            List<double> knots, int degree, Vector3d startTangent, Vector3d endTangent)
        {
            int rowCount = coeffMatrix.GetLength(0);

            var (lu, perm) = LUDecompose(coeffMatrix);

            // 切线约束的缩放因子
            double mult0 = knots[degree + 1] / degree;
            double mult1 = (1.0 - knots[knots.Count - degree - 2]) / degree;

            var result = new List<ControlPoint>();

            for (int dim = 0; dim < 3; dim++)
            {
                var rhs = new double[rowCount];
                rhs[0] = GetPointComponent(points[0], dim);
                rhs[1] = GetVectorComponent(startTangent, dim) * mult0;

                for (int i = 1; i < points.Count - 1; i++)
                    rhs[i + 1] = GetPointComponent(points[i], dim);

                rhs[rowCount - 2] = GetVectorComponent(endTangent, dim) * mult1;
                rhs[rowCount - 1] = GetPointComponent(points[points.Count - 1], dim);

                var solution = LUSolve(lu, perm, rhs);

                for (int i = 0; i < solution.Length; i++)
                {
                    if (dim == 0)
                        result.Add(new ControlPoint(Point3d.Origin));
                    SetControlPointComponent(result[i], dim, solution[i]);
                }
            }

            return result;
        }

        /// <summary>
        /// 求解最小二乘逼近的控制点
        /// 法方程：(N^T * N) * P = N^T * (Q - N_0*P_0 - N_n*P_n)
        /// </summary>
        private static List<ControlPoint> SolveApproximationControlPoints(
            double[,] basisMatrix, List<double> parameters, List<double> knots,
            int degree, List<Point3d> points, int numCtrlPts)
        {
            int m = parameters.Count;
            int innerRows = m - 2;
            int innerCols = numCtrlPts - 2;

            // 构造法方程 N^T * N
            var nTranspose = Transpose(basisMatrix, innerRows, innerCols);
            var ntn = Multiply(nTranspose, innerCols, innerRows, basisMatrix, innerRows, innerCols);

            // 计算残差向量
            var rk = ComputeResidualVectors(knots, parameters, degree, points, numCtrlPts);

            // 计算右端项 N^T * R
            var vectorR = ComputeRightHandSide(knots, parameters, rk, degree, numCtrlPts, innerCols);

            var (lu, perm) = LUDecompose(ntn);

            // 第一个控制点 = 第一个数据点
            var result = new List<ControlPoint> { new(points[0]) };

            for (int dim = 0; dim < 3; dim++)
            {
                var rhs = new double[innerCols];
                for (int i = 0; i < innerCols; i++)
                    rhs[i] = GetPointComponent(vectorR[i], dim);

                var solution = LUSolve(lu, perm, rhs);

                for (int i = 0; i < solution.Length; i++)
                {
                    if (dim == 0)
                        result.Add(new ControlPoint(Point3d.Origin));
                    SetControlPointComponent(result[i + 1], dim, solution[i]);
                }
            }

            // 最后一个控制点 = 最后一个数据点
            result.Add(new ControlPoint(points[points.Count - 1]));
            return result;
        }

        /// <summary>
        /// 计算残差向量
        /// R_k = Q_k - N_0(t_k)*P_0 - N_n(t_k)*P_n
        /// 即从数据点中减去首末控制点的贡献
        /// </summary>
        private static List<Point3d> ComputeResidualVectors(
            List<double> knots, List<double> parameters, int degree,
            List<Point3d> points, int numCtrlPts)
        {
            Point3d firstPt = points[0];
            Point3d lastPt = points[points.Count - 1];
            var residual = new List<Point3d>();

            for (int i = 1; i < points.Count - 1; i++)
            {
                Point3d pt = points[i];
                double n0 = EvaluateSingleBasis(degree, knots, 0, parameters[i]);
                double nn = EvaluateSingleBasis(degree, knots, numCtrlPts - 1, parameters[i]);

                Point3d term0 = firstPt * n0;
                Point3d termLast = lastPt * nn;

                residual.Add(new Point3d(
                    pt.X - term0.X - termLast.X,
                    pt.Y - term0.Y - termLast.Y,
                    pt.Z - term0.Z - termLast.Z));
            }

            return residual;
        }

        /// <summary>
        /// 计算法方程右端项
        /// N^T * R
        /// </summary>
        private static List<Point3d> ComputeRightHandSide(
            List<double> knots, List<double> parameters,
            List<Point3d> residual, int degree, int numCtrlPts, int innerCols)
        {
            var result = new List<Point3d>();

            for (int j = 1; j < numCtrlPts - 1; j++)
            {
                double x = 0, y = 0, z = 0;

                for (int k = 0; k < residual.Count; k++)
                {
                    double basisVal = EvaluateSingleBasis(degree, knots, j, parameters[k + 1]);
                    x += residual[k].X * basisVal;
                    y += residual[k].Y * basisVal;
                    z += residual[k].Z * basisVal;
                }

                result.Add(new Point3d(x, y, z));
            }

            return result;
        }

        #endregion

        #region 线性代数工具

        /// <summary>
        /// LU分解（带部分主元选取）
        /// </summary>
        private static (double[,], int[]) LUDecompose(double[,] matrix)
        {
            int n = matrix.GetLength(0);
            int m = matrix.GetLength(1);
            if (n != m) throw new ArgumentException("矩阵必须是方阵", nameof(matrix));

            var lu = new double[n, n];
            Array.Copy(matrix, lu, n * n);
            var perm = new int[n];
            for (int i = 0; i < n; i++) perm[i] = i;

            for (int k = 0; k < n; k++)
            {
                // 部分主元选取
                int maxRow = k;
                double maxAbs = Math.Abs(lu[k, k]);
                for (int row = k + 1; row < n; row++)
                {
                    if (Math.Abs(lu[row, k]) > maxAbs)
                    {
                        maxAbs = Math.Abs(lu[row, k]);
                        maxRow = row;
                    }
                }

                if (maxRow != k)
                {
                    (perm[k], perm[maxRow]) = (perm[maxRow], perm[k]);
                    for (int col = 0; col < n; col++)
                        (lu[k, col], lu[maxRow, col]) = (lu[maxRow, col], lu[k, col]);
                }

                if (Math.Abs(lu[k, k]) < 1e-15) continue;

                // 消元
                for (int row = k + 1; row < n; row++)
                {
                    lu[row, k] /= lu[k, k];
                    for (int col = k + 1; col < n; col++)
                        lu[row, col] -= lu[row, k] * lu[k, col];
                }
            }

            return (lu, perm);
        }

        /// <summary>
        /// 使用LU分解结果求解线性方程组
        /// 先前代（Ly=b），再回代（Ux=y）
        /// </summary>
        private static double[] LUSolve(double[,] lu, int[] permutation, double[] rhs)
        {
            int n = lu.GetLength(0);
            var y = new double[n];

            // 前代
            for (int i = 0; i < n; i++)
            {
                y[i] = rhs[permutation[i]];
                for (int j = 0; j < i; j++)
                    y[i] -= lu[i, j] * y[j];
            }

            // 回代
            var x = new double[n];
            for (int i = n - 1; i >= 0; i--)
            {
                x[i] = y[i];
                for (int j = i + 1; j < n; j++)
                    x[i] -= lu[i, j] * x[j];
                x[i] /= lu[i, i];
            }

            return x;
        }

        /// <summary>
        /// 矩阵转置
        /// </summary>
        private static double[,] Transpose(double[,] matrix, int rows, int cols)
        {
            var result = new double[cols, rows];
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                    result[c, r] = matrix[r, c];
            return result;
        }

        /// <summary>
        /// 矩阵乘法
        /// </summary>
        private static double[,] Multiply(double[,] a, int aRows, int aCols, double[,] b, int bRows, int bCols)
        {
            var result = new double[aRows, bCols];
            for (int r = 0; r < aRows; r++)
                for (int c = 0; c < bCols; c++)
                    for (int k = 0; k < aCols; k++)
                        result[r, c] += a[r, k] * b[k, c];
            return result;
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 获取点的坐标分量
        /// </summary>
        private static double GetPointComponent(Point3d p, int dim) =>
            dim switch { 0 => p.X, 1 => p.Y, _ => p.Z };

        /// <summary>
        /// 获取向量的坐标分量
        /// </summary>
        private static double GetVectorComponent(Vector3d v, int dim) =>
            dim switch { 0 => v.X, 1 => v.Y, _ => v.Z };

        /// <summary>
        /// 设置控制点的坐标分量
        /// </summary>
        private static void SetControlPointComponent(ControlPoint cp, int dim, double value)
        {
            var loc = cp.Location;
            if (dim == 0) loc = new Point3d(value, loc.Y, loc.Z);
            else if (dim == 1) loc = new Point3d(loc.X, value, loc.Z);
            else loc = new Point3d(loc.X, loc.Y, value);
            cp.Location = loc;
        }

        #endregion
    }
}
