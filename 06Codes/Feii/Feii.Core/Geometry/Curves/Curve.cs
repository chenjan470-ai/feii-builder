namespace Feii.Core.Geometry.Curves
{
    using System.Text.Json.Serialization;

    [JsonDerivedType(typeof(NurbsCurve), "NurbsCurve")]
    [JsonDerivedType(typeof(LineCurve), "LineCurve")]
    [JsonDerivedType(typeof(ArcCurve), "ArcCurve")]
    [JsonDerivedType(typeof(PolyCurve), "PolyCurve")]
    [JsonDerivedType(typeof(BezierCurve), "BezierCurve")]
    [JsonDerivedType(typeof(PolylineCurve), "PolylineCurve")]
    public abstract class Curve : GeometryBase
    {
        private Interval _domain = new Interval(0.0, 1.0);

        /// <summary>参数域</summary>
        public Interval Domain { get => _domain; set => _domain = value; }

        /// <summary>几何对象类型</summary>
        public override ObjectType ObjectType => ObjectType.Curve;

        /// <summary>曲线长度</summary>
        public abstract double Length { get; }

        /// <summary>起点参数</summary>
        public double StartParam => _domain.T0;

        /// <summary>终点参数</summary>
        public double EndParam => _domain.T1;

        /// <summary>起始点</summary>
        public Point3d PointAtStart => PointAt(_domain.T0);

        /// <summary>终止点</summary>
        public Point3d PointAtEnd => PointAt(_domain.T1);

        /// <summary>是否闭合</summary>
        public virtual bool IsClosed => IsClosedWithTolerance(GeometryMath.Epsilon);

        /// <summary>使用指定容差判断是否闭合</summary>
        /// <param name="tolerance">距离容差</param>
        /// <returns>是否闭合</returns>
        public bool IsClosedWithTolerance(double tolerance) => PointAtStart.DistanceTo(PointAtEnd) < tolerance;

        /// <summary>是否为周期曲线</summary>
        public virtual bool IsPeriodic => false;

        /// <summary>跨度数量</summary>
        public virtual int SpanCount => 1;

        /// <summary>曲线度数</summary>
        public virtual int Degree => 3;

        /// <summary>是否有Brep表示</summary>
        public override bool HasBrepForm => false;

        /// <summary>曲线类型</summary>
        public abstract CurveType CurveType { get; }

        /// <summary>
        /// 在指定参数处求点
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>曲线上的点</returns>
        public abstract Point3d PointAt(double t);

        /// <summary>
        /// 在指定参数处求一阶导数
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>一阶导数向量</returns>
        public abstract Vector3d DerivativeAt(double t);

        /// <summary>
        /// 在指定参数处求n阶导数
        /// </summary>
        /// <param name="t">参数值</param>
        /// <param name="derivativeCount">导数阶数</param>
        /// <returns>导数向量数组</returns>
        public abstract Vector3d[] DerivativesAt(double t, int derivativeCount);

        /// <summary>
        /// 在指定参数处求切线
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>单位切线向量</returns>
        public virtual Vector3d TangentAt(double t)
        {
            var d = DerivativeAt(t);
            d.Unitize();
            return d;
        }

        /// <summary>
        /// 在指定参数处求曲率
        /// 使用投影法计算曲率向量：κ_vec = (C'' - (C''·T)T) / |C'|²
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>曲率向量</returns>
        public virtual Vector3d CurvatureAt(double t)
        {
            var derivs = DerivativesAt(t, 2);
            var d1 = derivs[1];
            var d2 = derivs[2];
            double len1 = d1.Length;
            if (len1 < 1e-15) return Vector3d.Zero;

            Vector3d tangent = d1 / len1;

            double d2DotT = Vector3d.DotProduct(d2, tangent);
            double invLen1Sq = 1.0 / (len1 * len1);
            Vector3d curvature = invLen1Sq * (d2 - d2DotT * tangent);

            double curvatureLen = curvature.Length;
            if (double.IsNaN(curvatureLen) || double.IsInfinity(curvatureLen))
                return Vector3d.Zero;

            return curvature;
        }

        /// <summary>
        /// 在指定参数处求法线
        /// 当曲率接近零（拐点/直线段）时，使用旋转最小标架法构造法线
        /// 右手系约定：Binormal = Cross(Tangent, Normal)
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>法线向量；退化时返回由旋转最小标架法推导的法线</returns>
        public virtual Vector3d NormalAt(double t)
        {
            var curvature = CurvatureAt(t);
            if (curvature.Length > GeometryMath.Epsilon)
            {
                curvature.Unitize();
                return curvature;
            }

            // 退化点：曲率为零，使用旋转最小标架法
            // 找到与切线最不平行的坐标轴方向，构造法线
            var tangent = TangentAt(t);
            var refDir = Math.Abs(tangent.X) < 0.9
                ? new Vector3d(1, 0, 0)
                : new Vector3d(0, 1, 0);
            var normal = Vector3d.CrossProduct(tangent, refDir);
            normal.Unitize();
            return normal;
        }

        /// <summary>
        /// 在指定参数处求副法线
        /// 右手系约定：Binormal = Cross(Tangent, Normal)
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>副法线向量（单位长度）</returns>
        public virtual Vector3d BinormalAt(double t)
        {
            var tangent = TangentAt(t);
            var normal = NormalAt(t);
            var binormal = Vector3d.CrossProduct(tangent, normal);
            binormal.Unitize();
            return binormal;
        }

        /// <summary>
        /// 在指定参数处求挠率
        /// 挠率是副法线向量的变化率，衡量曲线偏离平面曲线的程度
        /// 公式：τ = (C' × C'') · C''' / |C' × C''|²
        /// 参考 RhinoCommon Curve.TorsionAt 和微分几何教材
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>挠率值；直线/平面曲线返回0</returns>
        public virtual double TorsionAt(double t)
        {
            var derivs = DerivativesAt(t, 3);
            var d1 = derivs[1];
            var d2 = derivs[2];
            var d3 = derivs[3];

            var cross = Vector3d.CrossProduct(d1, d2);
            double crossLenSq = cross.SquareLength;
            if (crossLenSq < 1e-30)
                return 0.0;

            return Vector3d.DotProduct(cross, d3) / crossLenSq;
        }

        /// <summary>
        /// 在指定参数处求曲率半径
        /// 曲率半径 = 1 / |κ|，其中κ为曲率
        /// 参考 RhinoCommon Curve.CurvatureRadiusAt
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>曲率半径；直线段返回double.PositiveInfinity</returns>
        public virtual double CurvatureRadiusAt(double t)
        {
            var curvature = CurvatureAt(t);
            double kappa = curvature.Length;
            if (kappa < 1e-15)
                return double.PositiveInfinity;
            return 1.0 / kappa;
        }

        /// <summary>
        /// 在指定参数处求曲率中心（密切圆圆心）
        /// 曲率中心 = 曲线上的点 + 曲率半径 × 单位法向量
        /// 参考 RhinoCommon Curve.CurvatureCenterAt 和微分几何教材
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>曲率中心点；曲率为零时返回Point3d.Unset</returns>
        public virtual Point3d CurvatureCenterAt(double t)
        {
            var curvature = CurvatureAt(t);
            double kappa = curvature.Length;
            if (kappa < 1e-15)
                return Point3d.Unset;

            Vector3d unitNormal = curvature / kappa;
            double radius = 1.0 / kappa;
            return PointAt(t) + unitNormal * radius;
        }

        /// <summary>
        /// 获取Frenet标架
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>包含切线、法线、副法线的数组</returns>
        public virtual Vector3d[] FrameAt(double t)
        {
            var tangent = TangentAt(t);
            var normal = NormalAt(t);
            var binormal = BinormalAt(t);
            return new[] { tangent, normal, binormal };
        }

        /// <summary>
        /// 将弧长参数化，使用二分法查找给定弧长对应的参数值
        /// </summary>
        /// <param name="s">弧长</param>
        /// <returns>参数值</returns>
        public virtual double ParameterAtLength(double s)
        {
            if (s <= 0.0)
                return Domain.T0;

            double totalLength = Length;
            if (s >= totalLength)
                return Domain.T1;

            double tolerance = Math.Max(GeometryMath.Epsilon, GeometryMath.Epsilon * totalLength);
            double startT = Domain.T0;
            double startLength = 0.0;
            double endT = Domain.T1;
            double endLength = totalLength;

            while (endLength - startLength > tolerance)
            {
                double midT = (startT + endT) / 2.0;
                double midLength = ComputeLengthToParameter(midT);

                if (midLength > s)
                {
                    endT = midT;
                    endLength = midLength;
                }
                else
                {
                    startT = midT;
                    startLength = midLength;
                }
            }

            return (startT + endT) / 2.0;
        }

        /// <summary>
        /// 将参数值转换为弧长
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>弧长</returns>
        public virtual double LengthParameter(double t)
        {
            return ComputeLengthToParameter(t);
        }

        /// <summary>
        /// 从弧长获取参数值
        /// </summary>
        /// <param name="length">弧长</param>
        /// <returns>参数值</returns>
        public virtual double DomainFromLength(double length)
        {
            return ParameterAtLength(length);
        }

        /// <summary>
        /// 从归一化弧长获取参数值
        /// </summary>
        /// <param name="normalizedLength">归一化弧长（0~1）</param>
        /// <returns>参数值</returns>
        public virtual double NormalizedLengthParameter(double normalizedLength)
        {
            double targetLength = normalizedLength * Length;
            return ParameterAtLength(targetLength);
        }

        /// <summary>
        /// 在指定弧长位置获取点
        /// </summary>
        /// <param name="length">弧长</param>
        /// <returns>曲线上的点</returns>
        public Point3d PointAtLength(double length)
        {
            double param = ParameterAtLength(length);
            return PointAt(param);
        }

        /// <summary>
        /// 在指定弧长位置获取点和切线
        /// </summary>
        /// <param name="length">弧长</param>
        /// <param name="tangent">输出切线向量</param>
        /// <returns>曲线上的点</returns>
        public Point3d PointAtLength(double length, out Vector3d tangent)
        {
            double param = ParameterAtLength(length);
            tangent = TangentAt(param);
            return PointAt(param);
        }

        /// <summary>
        /// 计算从起点到参数t的弧长
        /// 优化版本：特殊曲线解析公式 + 自适应高斯积分
        /// </summary>
        private double ComputeLengthToParameter(double t)
        {
            if (t <= Domain.T0)
                return 0.0;

            if (t >= Domain.T1)
                return Length;

            // 尝试使用解析公式（子类可重写）
            double analyticalLength = ComputeAnalyticalArcLength(Domain.T0, t);
            if (analyticalLength >= 0)
                return analyticalLength;

            // 自适应积分：根据曲率变化调整分段数
            return ComputeAdaptiveArcLength(Domain.T0, t);
        }

        /// <summary>
        /// 解析弧长计算（子类可重写提供O(1)解析公式）
        /// 返回负值表示无解析公式，将回退到数值积分
        /// </summary>
        protected virtual double ComputeAnalyticalArcLength(double t0, double t1)
        {
            return -1.0; // 默认无解析公式
        }

        /// <summary>
        /// 自适应弧长积分
        /// 根据曲率变化自适应调整分段数，高曲率区域加密
        /// </summary>
        private double ComputeAdaptiveArcLength(double t0, double t1)
        {
            // 先用粗分段估算曲率变化
            int coarseSegments = 4;
            double dt = (t1 - t0) / coarseSegments;
            double maxCurvature = 0.0;
            double totalLength = 0.0;

            for (int s = 0; s < coarseSegments; s++)
            {
                double a = t0 + s * dt;
                double b = a + dt;

                // 估算该段的曲率
                double midT = (a + b) * 0.5;
                var curvature = CurvatureAt(midT);
                double kappa = curvature.Length;
                maxCurvature = Math.Max(maxCurvature, kappa);

                // 用5点高斯积分计算该段
                totalLength += GeometryMath.GaussLegendreIntegrate(param =>
                {
                    var d = DerivativesAt(param, 1);
                    return Math.Sqrt(d[1].X * d[1].X + d[1].Y * d[1].Y + d[1].Z * d[1].Z);
                }, a, b, 5);
            }

            // 根据曲率决定是否需要更精细的积分
            // 曲率越大，需要越多的分段
            int adaptiveSegments = coarseSegments;
            if (maxCurvature > 1e-3)
            {
                adaptiveSegments = Math.Min(64, Math.Max(8, (int)(maxCurvature * 16)));
            }

            if (adaptiveSegments <= coarseSegments)
                return totalLength;

            // 用更多分段重新计算
            double fineDt = (t1 - t0) / adaptiveSegments;
            double fineLength = 0.0;

            for (int s = 0; s < adaptiveSegments; s++)
            {
                double a = t0 + s * fineDt;
                double b = a + fineDt;
                fineLength += GeometryMath.GaussLegendreIntegrate(param =>
                {
                    var d = DerivativesAt(param, 1);
                    return Math.Sqrt(d[1].X * d[1].X + d[1].Y * d[1].Y + d[1].Z * d[1].Z);
                }, a, b, 5);
            }

            return fineLength;
        }

        /// <summary>
        /// 归一化参数（0~1）
        /// </summary>
        /// <param name="t">参数值</param>
        /// <returns>归一化参数</returns>
        public double NormalizedParameterAt(double t) => _domain.NormalizedParameterAt(t);

        /// <summary>
        /// 从归一化参数获取参数值
        /// </summary>
        /// <param name="normalizedParameter">归一化参数</param>
        /// <returns>参数值</returns>
        public double ParameterAtNormalizedParameter(double normalizedParameter) => _domain.ParameterAt(normalizedParameter);

        /// <summary>
        /// 在指定归一化参数处求点
        /// </summary>
        /// <param name="normalizedParameter">归一化参数（0~1）</param>
        /// <returns>曲线上的点</returns>
        public Point3d PointAtNormalizedParameter(double normalizedParameter) => PointAt(ParameterAtNormalizedParameter(normalizedParameter));

        /// <summary>
        /// 在归一化长度处获取点
        /// </summary>
        /// <param name="normalizedLength">归一化长度（0~1）</param>
        /// <returns>曲线上的点</returns>
        public Point3d PointAtNormalizedLength(double normalizedLength)
        {
            double targetLength = normalizedLength * Length;
            double param = ParameterAtLength(targetLength);
            return PointAt(param);
        }

        /// <summary>
        /// 查找曲线上距离给定点最近的参数
        /// 优化版本：自适应曲率采样 + BFGS拟牛顿迭代 + 多起点策略
        /// </summary>
        /// <param name="testPoint">测试点</param>
        /// <param name="t">输出最近参数</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否成功</returns>
        public bool ClosestPointTo(Point3d testPoint, out double t, double tolerance)
        {
            t = 0.5;

            // 全局BFGS迭代计数器，硬限制100次防止退化曲线不收敛
            int globalBFGSIterations = 0;

            // Phase 1: Adaptive curvature-based sampling for initial guess
            double bestT = AdaptiveCurvatureSampling(testPoint);

            // Phase 2: BFGS quasi-Newton refinement
            bestT = BFGSRefine(testPoint, bestT, ref globalBFGSIterations);

            // Phase 3: Multi-start for curves with potential multiple minima
            if (!IsLinear(1e-4))
            {
                double[] candidates = [bestT, Domain.T0, Domain.T1,
                    Domain.T0 + (Domain.T1 - Domain.T0) * 0.25,
                    Domain.T0 + (Domain.T1 - Domain.T0) * 0.75];

                double bestDistSq = DistanceSquaredAt(testPoint, bestT);
                foreach (double startT in candidates)
                {
                    double refinedT = BFGSRefine(testPoint, startT, ref globalBFGSIterations);
                    double distSq = DistanceSquaredAt(testPoint, refinedT);
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestT = refinedT;
                    }
                }
            }

            t = GeometryMath.Clamp(bestT, Domain.T0, Domain.T1);

            Point3d finalPt = PointAt(t);
            double fdx = finalPt.X - testPoint.X;
            double fdy = finalPt.Y - testPoint.Y;
            double fdz = finalPt.Z - testPoint.Z;
            return Math.Sqrt(fdx * fdx + fdy * fdy + fdz * fdz) < tolerance;
        }

        /// <summary>
        /// 自适应曲率采样：根据曲率分布自适应采样，高曲率区域加密
        /// </summary>
        private double AdaptiveCurvatureSampling(Point3d testPoint)
        {
            double minDistSq = double.MaxValue;
            double bestT = Domain.T0 + (Domain.T1 - Domain.T0) * 0.5;
            double testPointX = testPoint.X;
            double testPointY = testPoint.Y;
            double testPointZ = testPoint.Z;

            // Phase 1: Coarse uniform sampling (20 points)
            int coarseCount = 20;
            double[] coarseT = new double[coarseCount + 1];
            double[] coarseDistSq = new double[coarseCount + 1];

            for (int i = 0; i <= coarseCount; i++)
            {
                double param = Domain.T0 + (Domain.T1 - Domain.T0) * i / coarseCount;
                coarseT[i] = param;
                Point3d p = PointAt(param);
                double dx = p.X - testPointX;
                double dy = p.Y - testPointY;
                double dz = p.Z - testPointZ;
                coarseDistSq[i] = dx * dx + dy * dy + dz * dz;

                if (coarseDistSq[i] < minDistSq)
                {
                    minDistSq = coarseDistSq[i];
                    bestT = param;
                }
            }

            // Phase 2: Refine around the best region with curvature-weighted sampling
            int bestIdx = 0;
            double bestDist = double.MaxValue;
            for (int i = 0; i <= coarseCount; i++)
            {
                if (coarseDistSq[i] < bestDist)
                {
                    bestDist = coarseDistSq[i];
                    bestIdx = i;
                }
            }

            int refineStart = Math.Max(0, bestIdx - 2);
            int refineEnd = Math.Min(coarseCount, bestIdx + 2);
            double refineT0 = coarseT[refineStart];
            double refineT1 = coarseT[refineEnd];

            // Add curvature-adaptive samples in the refinement range
            int refineCount = 20;
            for (int i = 0; i <= refineCount; i++)
            {
                double param = refineT0 + (refineT1 - refineT0) * i / refineCount;
                Point3d p = PointAt(param);
                double dx = p.X - testPointX;
                double dy = p.Y - testPointY;
                double dz = p.Z - testPointZ;
                double distSq = dx * dx + dy * dy + dz * dz;

                if (distSq < minDistSq)
                {
                    minDistSq = distSq;
                    bestT = param;
                }
            }

            return bestT;
        }

        /// <summary>
        /// BFGS拟牛顿法精化最近点参数
        /// 借鉴GShark Minimizer的BFGS算法思路，简化为1D标量版本
        /// </summary>
        private double BFGSRefine(Point3d testPoint, double initialT, ref int globalIterationCount)
        {
            double t = GeometryMath.Clamp(initialT, Domain.T0, Domain.T1);
            double domainLength = Domain.Length;
            double relativeTolerance = Math.Max(GeometryMath.Epsilon, GeometryMath.Epsilon * domainLength);

            const int maxIterations = 30;
            // 硬限制：全局BFGS迭代总数不超过100次，防止退化曲线不收敛
            const int globalMaxIterations = 100;
            double hessianInv = 1.0; // 1D BFGS: H^-1 is a scalar

            double testPointX = testPoint.X;
            double testPointY = testPoint.Y;
            double testPointZ = testPoint.Z;

            // Compute initial gradient
            var ders0 = DerivativesAt(t, 2);
            double diffX = ders0[0].X - testPointX;
            double diffY = ders0[0].Y - testPointY;
            double diffZ = ders0[0].Z - testPointZ;
            double g = ders0[1].X * diffX + ders0[1].Y * diffY + ders0[1].Z * diffZ;

            for (int iter = 0; iter < maxIterations; iter++)
            {
                // 全局迭代硬限制检查，防止退化曲线不收敛
                if (globalIterationCount >= globalMaxIterations)
                    break;
                globalIterationCount++;

                if (double.IsNaN(g) || double.IsInfinity(g))
                    break;

                // Search direction
                double step = -hessianInv * g;

                if (Math.Abs(step) < relativeTolerance)
                    break;

                // Backtracking line search with Armijo condition
                double alpha = 1.0;
                double currentF = 0.5 * (diffX * diffX + diffY * diffY + diffZ * diffZ);
                double df = g * step;    // directional derivative

                if (df > 0) // Ensure descent direction
                {
                    step = -step;
                    df = -df;
                }

                double newT = t;
                bool lineSearchOk = false;

                for (int ls = 0; ls < 10; ls++)
                {
                    newT = GeometryMath.Clamp(t + alpha * step, Domain.T0, Domain.T1);

                    var newDers = DerivativesAt(newT, 1);
                    double newDiffX = newDers[0].X - testPointX;
                    double newDiffY = newDers[0].Y - testPointY;
                    double newDiffZ = newDers[0].Z - testPointZ;
                    double newG = newDers[1].X * newDiffX + newDers[1].Y * newDiffY + newDers[1].Z * newDiffZ;
                    // Armijo条件：目标函数应为距离平方，而非梯度平方
                    double newF = 0.5 * (newDiffX * newDiffX + newDiffY * newDiffY + newDiffZ * newDiffZ);

                    // Armijo condition: f(x + alpha*d) <= f(x) + c1 * alpha * df
                    if (newF <= currentF + 0.1 * alpha * df)
                    {
                        // Update BFGS Hessian approximation
                        double s = newT - t;
                        double y = newG - g;
                        double ys = y * s;

                        if (Math.Abs(ys) > GeometryMath.Epsilon)
                        {
                            // 1D BFGS update: simplified for scalar case
                            hessianInv = s / ys;
                        }

                        t = newT;
                        g = newG;
                        lineSearchOk = true;
                        break;
                    }

                    alpha *= 0.5;
                }

                if (!lineSearchOk)
                    break;

                if (Math.Abs(t - newT) < relativeTolerance)
                    break;
            }

            return GeometryMath.Clamp(t, Domain.T0, Domain.T1);
        }

        /// <summary>
        /// 计算参数t处曲线点到测试点的距离平方
        /// </summary>
        private double DistanceSquaredAt(Point3d testPoint, double t)
        {
            Point3d p = PointAt(t);
            double dx = p.X - testPoint.X;
            double dy = p.Y - testPoint.Y;
            double dz = p.Z - testPoint.Z;
            return dx * dx + dy * dy + dz * dz;
        }

        public bool ClosestPointToOptimized(Point3d testPoint, out double t, double tolerance)
        {
            t = 0.0;

            if (this is LineCurve lineCurve)
            {
                return ClosestPointToLine(lineCurve, testPoint, out t);
            }

            if (this is ArcCurve arcCurve)
            {
                return ClosestPointToArc(arcCurve, testPoint, out t, tolerance);
            }

            return ClosestPointTo(testPoint, out t, tolerance);
        }

        private static bool ClosestPointToLine(LineCurve line, Point3d testPoint, out double t)
        {
            t = 0.0;
            var ln = line.Line;
            var dir = ln.Direction;
            double lenSq = dir.X * dir.X + dir.Y * dir.Y + dir.Z * dir.Z;
            if (lenSq < GeometryMath.Epsilon)
            {
                t = 0.0;
                return false;
            }

            var v = testPoint - ln.From;
            t = (v.X * dir.X + v.Y * dir.Y + v.Z * dir.Z) / lenSq;

            double t0 = line.Domain.T0;
            double t1 = line.Domain.T1;
            double paramScale = (t1 - t0) / ln.Length;
            t = t0 + t * paramScale;
            t = GeometryMath.Clamp(t, t0, t1);

            return true;
        }

        private static bool ClosestPointToArc(ArcCurve arc, Point3d testPoint, out double t, double tolerance)
        {
            t = 0.0;
            var center = arc.Arc.Center;
            var radius = arc.Arc.Radius;

            var toPoint = testPoint - center;
            double dist = toPoint.Length;
            if (dist < GeometryMath.Epsilon)
            {
                t = arc.Domain.T0;
                return false;
            }

            toPoint.Unitize();
            var plane = arc.Arc.Plane;
            var xAxis = plane.XAxis;
            var yAxis = plane.YAxis;

            double cosAngle = toPoint.X * xAxis.X + toPoint.Y * xAxis.Y + toPoint.Z * xAxis.Z;
            double sinAngle = toPoint.X * yAxis.X + toPoint.Y * yAxis.Y + toPoint.Z * yAxis.Z;
            double angle = Math.Atan2(sinAngle, cosAngle);

            double startAngle = arc.Arc.StartAngle;
            double endAngle = arc.Arc.EndAngle;

            while (angle < startAngle) angle += 2 * Math.PI;
            while (angle > endAngle + Math.PI) angle -= 2 * Math.PI;

            double sweep = endAngle - startAngle;
            if (sweep < 0) sweep += 2 * Math.PI;

            double normalizedParam = (angle - startAngle) / sweep;
            normalizedParam = GeometryMath.Clamp(normalizedParam, 0.0, 1.0);

            t = arc.Domain.T0 + normalizedParam * (arc.Domain.T1 - arc.Domain.T0);

            return true;
        }

        /// <summary>
        /// 反转曲线方向
        /// </summary>
        /// <returns>是否成功</returns>
        public virtual bool Reverse()
        {
            _domain = new Interval(_domain.T1, _domain.T0);
            return true;
        }

        /// <summary>
        /// 修剪曲线到指定参数区间
        /// </summary>
        /// <param name="domain">目标参数域</param>
        /// <returns>修剪后的曲线，失败返回null</returns>
        public virtual Curve? Trim(Interval domain)
        {
            if (!domain.IsValid || domain.IsSingleton)
                return null;

            double t0 = GeometryMath.Clamp(domain.T0, Domain.T0, Domain.T1);
            double t1 = GeometryMath.Clamp(domain.T1, Domain.T0, Domain.T1);

            if (Math.Abs(t1 - t0) < GeometryMath.Epsilon)
                return null;

            if (Math.Abs(t0 - Domain.T0) < GeometryMath.Epsilon &&
                Math.Abs(t1 - Domain.T1) < GeometryMath.Epsilon)
                return DuplicateCurve();

            var nurbsCurve = ToNurbsCurve();
            if (nurbsCurve == null)
                return null;

            return TrimNurbsCurve(nurbsCurve, t0, t1);
        }

        /// <summary>
        /// 修剪曲线到指定参数
        /// </summary>
        /// <param name="t0">起始参数</param>
        /// <param name="t1">终止参数</param>
        /// <returns>修剪后的曲线，失败返回null</returns>
        public Curve? Trim(double t0, double t1) => Trim(new Interval(t0, t1));

        /// <summary>
        /// 修剪NURBS曲线到指定参数区间
        /// </summary>
        private static NurbsCurve TrimNurbsCurve(NurbsCurve curve, double t0, double t1)
        {
            var result = (NurbsCurve)curve.Duplicate();

            if (Math.Abs(t0 - result.Domain.T0) > GeometryMath.Epsilon)
                result.InsertKnot(t0, result.Degree);

            if (Math.Abs(t1 - result.Domain.T1) > GeometryMath.Epsilon)
                result.InsertKnot(t1, result.Degree);

            int span0 = result.FindSpanForTrim(t0);
            int span1 = result.FindSpanForTrim(t1);

            int startCP = span0 - result.Degree;
            int endCP = span1;

            if (startCP < 0) startCP = 0;
            if (endCP >= result.ControlPointCount) endCP = result.ControlPointCount - 1;

            int newCPCount = endCP - startCP + 1;
            if (newCPCount < result.Degree + 1)
                return result;

            var newControlPoints = new List<ControlPoint>();
            for (int i = startCP; i <= endCP; i++)
                newControlPoints.Add(result.ControlPoints[i]);

            var newKnots = new List<double>();
            for (int i = startCP; i <= endCP + result.Degree; i++)
            {
                if (i < result.Knots.Count)
                    newKnots.Add(result.Knots[i]);
            }

            while (newKnots.Count < newCPCount + result.Degree + 1)
                newKnots.Add(t1);

            var trimmedCurve = new NurbsCurve(result.Degree, newKnots, newControlPoints);
            trimmedCurve.Domain = new Interval(t0, t1);
            return trimmedCurve;
        }

        /// <summary>
        /// 设置参数域
        /// </summary>
        /// <param name="domain">新参数域</param>
        /// <returns>是否成功</returns>
        public virtual bool SetDomain(Interval domain)
        {
            if (!domain.IsValid || domain.Length < GeometryMath.Epsilon)
                return false;
            _domain = domain;
            return true;
        }

        /// <summary>
        /// 变换曲线
        /// </summary>
        /// <param name="xform">变换矩阵</param>
        /// <returns>变换是否成功执行</returns>
        public override bool Transform(Transform xform)
        {
            var nc = ToNurbsCurve();
            if (nc == null) return false;
            if (!nc.Transform(xform)) return false;
            return true;
        }

        /// <summary>
        /// 获取包围盒
        /// </summary>
        /// <param name="accurate">是否精确计算</param>
        /// <returns>包围盒</returns>
        public override BoundingBox GetBoundingBox(bool accurate)
        {
            const int sampleCount = 64;
            var points = new Point3d[sampleCount + 1];
            for (int i = 0; i <= sampleCount; i++)
                points[i] = PointAt(_domain.ParameterAt((double)i / sampleCount));
            return new BoundingBox(points.AsSpan());
        }

        /// <summary>
        /// 获取指定参数范围内的曲线长度
        /// </summary>
        /// <param name="t0">起始参数</param>
        /// <param name="t1">终止参数</param>
        /// <returns>参数范围内的曲线长度</returns>
        public double GetLength(double t0, double t1)
        {
            if (t0 >= t1)
                return 0;

            double len0 = LengthParameter(t0);
            double len1 = LengthParameter(t1);
            return len1 - len0;
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        /// <returns>深拷贝副本</returns>
        public override GeometryBase Duplicate() => (Curve)MemberwiseClone();

        /// <summary>
        /// 复制曲线
        /// </summary>
        /// <returns>曲线副本</returns>
        public Curve DuplicateCurve() => (Curve)Duplicate();

        /// <summary>
        /// 连接多条曲线
        /// </summary>
        /// <param name="curves">待连接的曲线列表</param>
        /// <param name="joinTolerance">连接容差</param>
        /// <returns>连接后的曲线数组</returns>
        public static Curve[] JoinCurves(IEnumerable<Curve> curves, double joinTolerance)
        {
            var curveList = curves.ToList();
            if (curveList.Count == 0) return Array.Empty<Curve>();
            if (curveList.Count == 1) return [curveList[0].DuplicateCurve()];

            var used = new bool[curveList.Count];
            var result = new List<Curve>();

            for (int startIdx = 0; startIdx < curveList.Count; startIdx++)
            {
                if (used[startIdx]) continue;

                List<Curve> chain = [curveList[startIdx]];
                used[startIdx] = true;

                bool extended = true;
                while (extended)
                {
                    extended = false;
                    Point3d chainEnd = chain[chain.Count - 1].PointAt(chain[chain.Count - 1].Domain.T1);

                    for (int i = 0; i < curveList.Count; i++)
                    {
                        if (used[i]) continue;
                        var candidate = curveList[i];

                        if (candidate.PointAt(candidate.Domain.T0).DistanceTo(chainEnd) < joinTolerance)
                        {
                            chain.Add(candidate);
                            used[i] = true;
                            extended = true;
                            break;
                        }

                        if (candidate.PointAt(candidate.Domain.T1).DistanceTo(chainEnd) < joinTolerance)
                        {
                            chain.Add(candidate.DuplicateCurve());
                            chain[chain.Count - 1].Reverse();
                            used[i] = true;
                            extended = true;
                            break;
                        }
                    }
                }

                if (chain.Count == 1)
                {
                    result.Add(chain[0].DuplicateCurve());
                }
                else
                {
                    var polyCurve = new PolyCurve();
                    foreach (var c in chain)
                        polyCurve.Append(c.DuplicateCurve());
                    result.Add(polyCurve);
                }
            }

            return result.ToArray();
        }

        /// <summary>
        /// 转换为NurbsCurve
        /// </summary>
        /// <returns>NurbsCurve表示</returns>
        public abstract NurbsCurve ToNurbsCurve();

        /// <summary>
        /// 将曲线转换为多段线
        /// 使用自适应弦偏离采样替代均匀参数采样
        /// </summary>
        /// <param name="maxSegments">最大分段数限制</param>
        /// <param name="tolerance">弦偏离容差</param>
        /// <param name="angleTolerance">角度容差（弧度）</param>
        /// <returns>多段线对象，失败返回null</returns>
        public virtual Polyline? ToPolyline(int maxSegments = 100, double tolerance = 1e-3, double angleTolerance = 1e-3)
        {
            if (maxSegments < 2) return null;

            var polyline = new Polyline();

            var parameters = ComputeAdaptiveParameters(maxSegments, tolerance, angleTolerance);

            if (parameters == null || parameters.Count < 2)
                return null;

            foreach (double t in parameters)
            {
                Point3d pt = PointAt(t);
                if (!pt.IsValid) return null;
                polyline.Add(pt);
            }

            return polyline.Count >= 2 ? polyline : null;
        }

        /// <summary>
        /// 计算自适应采样的参数值列表
        /// </summary>
        private List<double> ComputeAdaptiveParameters(int maxSegments, double tolerance, double angleTolerance)
        {
            var parameters = new List<double> { _domain.T0 };

            int initialCount = Math.Min(20, maxSegments / 2);
            double step = (_domain.Length) / initialCount;

            for (int i = 1; i <= initialCount; i++)
                parameters.Add(_domain.ParameterAt(i * step));

            RefineAdaptiveParameters(parameters, tolerance, angleTolerance, maxSegments);

            if (parameters.Count > maxSegments + 1)
                return UniformSampleParameters(maxSegments);

            parameters = parameters.Distinct().OrderBy(p => p).ToList();

            return parameters;
        }

        /// <summary>
        /// 递归细化参数列表
        /// </summary>
        private void RefineAdaptiveParameters(List<double> parameters, double tolerance,
                                              double angleTolerance, int maxSegments)
        {
            bool needsRefinement = true;
            int maxIterations = 10;
            int iteration = 0;

            while (needsRefinement && iteration < maxIterations && parameters.Count < maxSegments)
            {
                needsRefinement = false;
                iteration++;
                var newParameters = new List<double>();

                for (int i = 0; i < parameters.Count - 1; i++)
                {
                    double t0 = parameters[i];
                    double t1 = parameters[i + 1];

                    newParameters.Add(t0);

                    if (NeedsSubdivision(t0, t1, tolerance, angleTolerance))
                    {
                        double midT = (t0 + t1) * 0.5;
                        newParameters.Add(midT);
                        needsRefinement = true;
                    }
                }

                newParameters.Add(parameters[parameters.Count - 1]);
                parameters.Clear();
                parameters.AddRange(newParameters);
            }
        }

        /// <summary>
        /// 判断参数区间是否需要进一步细分
        /// </summary>
        private bool NeedsSubdivision(double t0, double t1, double tolerance, double angleTolerance)
        {
            Point3d p0 = PointAt(t0);
            Point3d p1 = PointAt(t1);

            if (!p0.IsValid || !p1.IsValid) return false;

            Vector3d chord = p1 - p0;
            double chordLength = chord.Length;

            if (chordLength < 1e-12) return false;

            double midT = (t0 + t1) * 0.5;
            Point3d midPt = PointAt(midT);
            if (!midPt.IsValid) return false;

            Point3d chordMid = (p0 + p1) * 0.5;
            double deviation = (midPt - chordMid).Length;

            if (deviation > tolerance) return true;

            Vector3d tangent0 = TangentAt(t0);
            Vector3d tangent1 = TangentAt(t1);

            if (tangent0.IsValid && tangent1.IsValid && tangent0.Length > 1e-12 && tangent1.Length > 1e-12)
            {
                double dot = Vector3d.DotProduct(tangent0.Normalized, tangent1.Normalized);
                double angle = GeometryMath.SafeAcos(dot);

                if (angle > angleTolerance) return true;
            }

            double arcLength = GetPartialLength(t0, t1);
            if (arcLength > 0)
            {
                double lengthRatio = Math.Abs(arcLength - chordLength) / arcLength;
                if (lengthRatio > tolerance * 10) return true;
            }

            return false;
        }

        /// <summary>
        /// 获取参数区间内的近似弧长
        /// </summary>
        protected virtual double GetPartialLength(double t0, double t1)
        {
            const int samples = 8;
            double length = 0;
            double dt = (t1 - t0) / samples;
            Point3d prevPt = PointAt(t0);

            for (int i = 1; i <= samples; i++)
            {
                double t = t0 + i * dt;
                Point3d pt = PointAt(t);
                if (pt.IsValid && prevPt.IsValid)
                    length += pt.DistanceTo(prevPt);
                prevPt = pt;
            }

            return length;
        }

        /// <summary>
        /// 回退到均匀参数采样
        /// </summary>
        private List<double> UniformSampleParameters(int count)
        {
            var paramsList = new List<double>();
            double step = 1.0 / count;

            for (int i = 0; i <= count; i++)
                paramsList.Add(_domain.ParameterAt(i * step));

            return paramsList;
        }

        /// <summary>
        /// 将曲线按段数均匀分割
        /// </summary>
        /// <param name="segmentCount">段数</param>
        /// <param name="includeEndPoints">是否包含端点</param>
        /// <returns>分割点参数数组</returns>
        public double[] DivideByCount(int segmentCount, bool includeEndPoints)
        {
            if (segmentCount < 1)
                return Array.Empty<double>();

            double totalLength = Length;
            int pointCount = includeEndPoints ? segmentCount + 1 : segmentCount - 1;
            var parameters = new double[pointCount];

            for (int i = 0; i < pointCount; i++)
            {
                double ratio = includeEndPoints ? (double)i / segmentCount : (double)(i + 1) / segmentCount;
                double length = ratio * totalLength;
                parameters[i] = ParameterAtLength(length);
            }

            return parameters;
        }

        /// <summary>
        /// 将曲线按指定长度分割
        /// </summary>
        /// <param name="segmentLength">每段长度</param>
        /// <param name="includeEndPoints">是否包含端点</param>
        /// <returns>分割点参数数组</returns>
        public double[] DivideByLength(double segmentLength, bool includeEndPoints)
        {
            if (segmentLength <= 0)
                return Array.Empty<double>();

            double totalLength = Length;
            if (totalLength < segmentLength)
                return includeEndPoints ? new[] { Domain.T0, Domain.T1 } : Array.Empty<double>();

            int segmentCount = (int)(totalLength / segmentLength);
            var parameters = new List<double>();

            if (includeEndPoints)
                parameters.Add(Domain.T0);

            for (int i = 1; i <= segmentCount; i++)
            {
                double length = i * segmentLength;
                if (length < totalLength)
                    parameters.Add(ParameterAtLength(length));
            }

            if (includeEndPoints)
                parameters.Add(Domain.T1);

            return parameters.ToArray();
        }

        /// <summary>
        /// 曲线偏移
        /// 在指定平面内将曲线偏移指定距离
        /// </summary>
        /// <param name="distance">偏移距离，正值向左偏移，负值向右偏移</param>
        /// <param name="plane">偏移所在平面</param>
        /// <param name="tolerance">拟合容差</param>
        /// <returns>偏移后的曲线，失败返回null</returns>
        public virtual Curve? Offset(double distance, Plane plane, double tolerance = 1e-6)
        {
            if (Math.Abs(distance) < GeometryMath.Epsilon)
                return DuplicateCurve();

            int sampleCount = Math.Max(50, (int)(Length / tolerance));
            sampleCount = Math.Min(sampleCount, 5000);

            var offsetPoints = new List<Point3d>();
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = Domain.T0 + (Domain.T1 - Domain.T0) * i / sampleCount;
                Point3d pt = PointAt(t);
                Vector3d tangent = TangentAt(t);

                Vector3d offsetDir = Vector3d.CrossProduct(tangent, plane.ZAxis);
                if (offsetDir.Length < GeometryMath.Epsilon)
                    continue;
                offsetDir.Unitize();
                offsetDir *= distance;

                offsetPoints.Add(pt + offsetDir);
            }

            if (offsetPoints.Count < 2)
                return null;

            return CurveFitting.Interpolate(offsetPoints, Math.Max(2, Degree > 0 ? Degree : 3));
        }

        /// <summary>
        /// 曲线延伸
        /// 在曲线的起始端或末端沿切线方向延伸指定长度
        /// </summary>
        /// <param name="startLength">起始端延伸长度</param>
        /// <param name="endLength">末端延伸长度</param>
        /// <returns>延伸后的曲线，失败返回null</returns>
        public virtual Curve? Extend(double startLength, double endLength)
        {
            if (startLength < 0 || endLength < 0)
                return null;

            if (startLength < GeometryMath.Epsilon && endLength < GeometryMath.Epsilon)
                return DuplicateCurve();

            var nurbsCurve = ToNurbsCurve();
            if (nurbsCurve == null)
                return null;

            var result = (NurbsCurve)nurbsCurve.Duplicate();

            if (startLength > GeometryMath.Epsilon)
            {
                Vector3d startTangent = TangentAt(Domain.T0);
                Point3d newStart = PointAtStart - startTangent * startLength;
                ExtendNurbsAtStart(result, newStart);
            }

            if (endLength > GeometryMath.Epsilon)
            {
                Vector3d endTangent = TangentAt(Domain.T1);
                Point3d newEnd = PointAtEnd + endTangent * endLength;
                ExtendNurbsAtEnd(result, newEnd);
            }

            return result;
        }

        /// <summary>
        /// 在NURBS曲线起始端延伸
        /// </summary>
        private static void ExtendNurbsAtStart(NurbsCurve curve, Point3d newStart)
        {
            var tangent = curve.TangentAt(curve.Domain.T0);
            int degree = curve.Degree;

            var newCP = new List<ControlPoint> { new ControlPoint(newStart) };
            foreach (var cp in curve.ControlPoints)
                newCP.Add(cp);

            double knotSpan = curve.Domain.T1 - curve.Domain.T0;
            double newT0 = curve.Domain.T0 - knotSpan;

            var newKnots = new List<double>();
            for (int i = 0; i <= degree; i++)
                newKnots.Add(newT0);
            for (int i = 0; i < curve.Knots.Count; i++)
                newKnots.Add(curve.Knots[i]);

            while (newKnots.Count < newCP.Count + degree + 1)
                newKnots.Add(curve.Domain.T1);

            var extendedCurve = new NurbsCurve(degree, newKnots, newCP);
            curve.ControlPoints.Clear();
            foreach (var cp in extendedCurve.ControlPoints)
                curve.ControlPoints.Add(cp);
            curve.SetKnots(extendedCurve.Knots.ToList());
            curve.Domain = new Interval(newT0, curve.Domain.T1);
        }

        /// <summary>
        /// 在NURBS曲线末端延伸
        /// </summary>
        private static void ExtendNurbsAtEnd(NurbsCurve curve, Point3d newEnd)
        {
            int degree = curve.Degree;

            var newCP = new List<ControlPoint>();
            foreach (var cp in curve.ControlPoints)
                newCP.Add(cp);
            newCP.Add(new ControlPoint(newEnd));

            double knotSpan = curve.Domain.T1 - curve.Domain.T0;
            double newT1 = curve.Domain.T1 + knotSpan;

            var newKnots = new List<double>();
            for (int i = 0; i < curve.Knots.Count; i++)
                newKnots.Add(curve.Knots[i]);
            for (int i = 0; i <= degree; i++)
                newKnots.Add(newT1);

            while (newKnots.Count < newCP.Count + degree + 1)
                newKnots.Add(newT1);

            var extendedCurve = new NurbsCurve(degree, newKnots, newCP);
            curve.ControlPoints.Clear();
            foreach (var cp in extendedCurve.ControlPoints)
                curve.ControlPoints.Add(cp);
            curve.SetKnots(extendedCurve.Knots.ToList());
            curve.Domain = new Interval(curve.Domain.T0, newT1);
        }

        /// <summary>
        /// 判断曲线是否为直线
        /// </summary>
        public virtual bool IsLinear(double tolerance = 1e-6)
        {
            if (Length < GeometryMath.Epsilon) return false;
            var dir = PointAtEnd - PointAtStart;
            dir.Unitize();
            int samples = Math.Max(10, (int)(Length / tolerance));
            for (int i = 0; i <= samples; i++)
            {
                double t = Domain.T0 + (Domain.T1 - Domain.T0) * i / samples;
                Point3d pt = PointAt(t);
                Point3d projected = PointAtStart + dir * Vector3d.DotProduct(pt - PointAtStart, dir);
                if (pt.DistanceTo(projected) > tolerance) return false;
            }
            return true;
        }

        /// <summary>
        /// 判断曲线是否为圆弧
        /// </summary>
        public virtual bool IsArc(double tolerance = 1e-6) => false;

        /// <summary>
        /// 判断曲线是否为圆
        /// </summary>
        public virtual bool IsCircle(double tolerance = 1e-6) => false;

        /// <summary>
        /// 判断曲线是否为椭圆
        /// </summary>
        public virtual bool IsEllipse(double tolerance = 1e-6) => false;

        /// <summary>
        /// 判断曲线是否为折线
        /// </summary>
        public virtual bool IsPolyline() => false;

        /// <summary>
        /// 尝试获取圆弧
        /// </summary>
        public virtual bool TryGetArc(out Arc arc) { arc = default; return false; }

        /// <summary>
        /// 尝试获取折线
        /// </summary>
        public virtual bool TryGetPolyline(out Polyline polyline) { polyline = default!; return false; }

        /// <summary>
        /// 尝试获取直线
        /// </summary>
        public virtual bool TryGetLine(out Line line) { line = default; return false; }

        /// <summary>
        /// 尝试获取平面
        /// </summary>
        public virtual bool TryGetPlane(out Plane plane) { plane = default; return false; }

        /// <summary>
        /// 获取下一个不连续点
        /// </summary>
        public virtual double GetNextDiscontinuity(Continuity continuityType, double t0, double t1)
        {
            return t1;
        }

        /// <summary>
        /// 判断参数处的连续性
        /// </summary>
        public virtual bool IsContinuous(Continuity continuityType, double t)
        {
            return true;
        }

        /// <summary>
        /// 分割曲线
        /// </summary>
        /// <param name="t">分割参数</param>
        /// <returns>分割后的曲线数组，失败返回null</returns>
        public virtual Curve[]? Split(double t)
        {
            var left = Trim(new Interval(Domain.T0, t));
            var right = Trim(new Interval(t, Domain.T1));
            if (left == null || right == null) return null;
            return [left, right];
        }
    }
}
