namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 贝塞尔曲线
    /// 对标 Rhino.Geometry.BezierCurve
    /// 贝塞尔曲线是NURBS曲线的特例（无内部节点）
    /// 支持有理（加权）和非有理贝塞尔曲线
    /// 有理贝塞尔曲线使用齐次坐标表示，可精确表示圆锥曲线（圆弧、椭圆弧等）
    /// 参考GShark的Point4齐次坐标体系和NURBS Book Algorithm A4.2
    /// </summary>
    public class BezierCurve : Curve
    {
        private List<Point3d> _controlPoints;
        private List<double>? _weights;
        private bool _isRational;

        /// <summary>曲线类型</summary>
        public override CurveType CurveType => CurveType.BezierCurve;

        /// <summary>曲线度数（控制点数-1）</summary>
        public new int Degree => _controlPoints.Count - 1;

        /// <summary>控制点数量</summary>
        public int ControlPointCount => _controlPoints.Count;

        /// <summary>控制点列表（只读）</summary>
        public IReadOnlyList<Point3d> ControlPoints => _controlPoints;

        /// <summary>
        /// 权重列表（有理贝塞尔曲线时非null）
        /// </summary>
        public IReadOnlyList<double>? Weights => _weights;

        /// <summary>
        /// 是否为有理贝塞尔曲线
        /// 有理贝塞尔曲线使用权重，可精确表示圆锥曲线
        /// </summary>
        public bool IsRational => _isRational && _weights is not null;

        /// <summary>
        /// 曲线长度
        /// 使用Gauss-Legendre积分计算弧长
        /// </summary>
        public override double Length
        {
            get
            {
                return GeometryMath.GaussLegendreIntegrate(t =>
                {
                    var d = DerivativesAt(t, 1);
                    return Math.Sqrt(d[1].X * d[1].X + d[1].Y * d[1].Y + d[1].Z * d[1].Z);
                }, 0.0, 1.0, 10);
            }
        }

        /// <summary>
        /// 构造非有理贝塞尔曲线
        /// </summary>
        /// <param name="controlPoints">控制点列表（至少2个点）</param>
        public BezierCurve(IEnumerable<Point3d> controlPoints)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            _controlPoints = new List<Point3d>(controlPoints);
            if (_controlPoints.Count < 2)
                throw new ArgumentException("贝塞尔曲线至少需要2个控制点", nameof(controlPoints));
            Domain = new Interval(0.0, 1.0);
            _weights = null;
            _isRational = false;
        }

        /// <summary>
        /// 构造有理贝塞尔曲线
        /// 权重与控制点一一对应，权重<=0时强制为1.0
        /// 参考GShark: Point4(Point3 point, double weight)的齐次化规则
        /// </summary>
        /// <param name="controlPoints">控制点</param>
        /// <param name="weights">权重列表，必须与控制点数量相同</param>
        public BezierCurve(IEnumerable<Point3d> controlPoints, IEnumerable<double> weights)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            ArgumentNullException.ThrowIfNull(weights);
            _controlPoints = new List<Point3d>(controlPoints);
            _weights = new List<double>(weights);
            _isRational = true;
            Domain = new Interval(0.0, 1.0);

            if (_controlPoints.Count < 2)
                throw new ArgumentException("贝塞尔曲线至少需要2个控制点", nameof(controlPoints));
            if (_weights.Count != _controlPoints.Count)
                throw new ArgumentException("权重数量必须与控制点数量相同", nameof(weights));

            for (int i = 0; i < _weights.Count; i++)
            {
                if (_weights[i] <= 0.0)
                    _weights[i] = 1.0;
            }
        }

        /// <summary>
        /// 在参数t处求点
        /// 非有理：使用De Casteljau算法
        /// 有理：使用齐次坐标De Casteljau算法 + 透视除法
        /// </summary>
        public override Point3d PointAt(double t)
        {
            if (_isRational && _weights is not null)
                return RationalPointAt(t);
            return NonRationalPointAt(t);
        }

        /// <summary>
        /// 非有理贝塞尔曲线求值（De Casteljau算法）
        /// 时间复杂度O(n²)，数值稳定性优于Bernstein多项式直接求值
        /// </summary>
        private Point3d NonRationalPointAt(double t)
        {
            int n = Degree;
            var pts = new Point3d[_controlPoints.Count];
            _controlPoints.CopyTo(pts);

            for (int r = 1; r <= n; r++)
            {
                for (int i = 0; i <= n - r; i++)
                {
                    pts[i] = new Point3d(
                        (1 - t) * pts[i].X + t * pts[i + 1].X,
                        (1 - t) * pts[i].Y + t * pts[i + 1].Y,
                        (1 - t) * pts[i].Z + t * pts[i + 1].Z);
                }
            }

            return pts[0];
        }

        /// <summary>
        /// 有理贝塞尔曲线求值
        /// 使用齐次坐标De Casteljau算法：先在齐次空间求值，再透视除法
        /// 参考NURBS Book Algorithm A4.1和GShark的Point4齐次化体系
        /// </summary>
        private Point3d RationalPointAt(double t)
        {
            int n = Degree;
            var wX = new double[_controlPoints.Count];
            var wY = new double[_controlPoints.Count];
            var wZ = new double[_controlPoints.Count];
            var wW = new double[_controlPoints.Count];

            for (int i = 0; i < _controlPoints.Count; i++)
            {
                double w = _weights![i];
                wX[i] = _controlPoints[i].X * w;
                wY[i] = _controlPoints[i].Y * w;
                wZ[i] = _controlPoints[i].Z * w;
                wW[i] = w;
            }

            for (int r = 1; r <= n; r++)
            {
                for (int i = 0; i <= n - r; i++)
                {
                    wX[i] = (1 - t) * wX[i] + t * wX[i + 1];
                    wY[i] = (1 - t) * wY[i] + t * wY[i + 1];
                    wZ[i] = (1 - t) * wZ[i] + t * wZ[i + 1];
                    wW[i] = (1 - t) * wW[i] + t * wW[i + 1];
                }
            }

            if (Math.Abs(wW[0]) < 1e-15)
                return Point3d.Unset;

            return new Point3d(wX[0] / wW[0], wY[0] / wW[0], wZ[0] / wW[0]);
        }

        /// <summary>
        /// 在参数t处求一阶导数
        /// </summary>
        public override Vector3d DerivativeAt(double t)
        {
            if (_isRational && _weights is not null)
                return RationalDerivativeAt(t);
            return NonRationalDerivativeAt(t);
        }

        /// <summary>
        /// 非有理贝塞尔曲线一阶导数
        /// 对度数降1的导数控制点执行De Casteljau求值
        /// </summary>
        private Vector3d NonRationalDerivativeAt(double t)
        {
            int n = Degree;
            var dPts = new Point3d[n];
            for (int i = 0; i < n; i++)
            {
                dPts[i] = new Point3d(
                    n * (_controlPoints[i + 1].X - _controlPoints[i].X),
                    n * (_controlPoints[i + 1].Y - _controlPoints[i].Y),
                    n * (_controlPoints[i + 1].Z - _controlPoints[i].Z));
            }

            for (int r = 1; r < n; r++)
            {
                for (int i = 0; i < n - r; i++)
                {
                    dPts[i] = new Point3d(
                        (1 - t) * dPts[i].X + t * dPts[i + 1].X,
                        (1 - t) * dPts[i].Y + t * dPts[i + 1].Y,
                        (1 - t) * dPts[i].Z + t * dPts[i + 1].Z);
                }
            }

            return new Vector3d(dPts[0]);
        }

        /// <summary>
        /// 有理贝塞尔曲线一阶导数
        /// 使用NURBS Book Algorithm A4.2的有理导数公式
        /// C'(t) = (A'(t) - w'(t)*C(t)) / w(t)
        /// </summary>
        private Vector3d RationalDerivativeAt(double t)
        {
            int n = Degree;
            var wX = new double[_controlPoints.Count];
            var wY = new double[_controlPoints.Count];
            var wZ = new double[_controlPoints.Count];
            var wW = new double[_controlPoints.Count];

            for (int i = 0; i < _controlPoints.Count; i++)
            {
                double w = _weights![i];
                wX[i] = _controlPoints[i].X * w;
                wY[i] = _controlPoints[i].Y * w;
                wZ[i] = _controlPoints[i].Z * w;
                wW[i] = w;
            }

            // 构造齐次坐标导数控制点
            var dWX = new double[n];
            var dWY = new double[n];
            var dWZ = new double[n];
            var dWW = new double[n];

            for (int i = 0; i < n; i++)
            {
                dWX[i] = n * (wX[i + 1] - wX[i]);
                dWY[i] = n * (wY[i + 1] - wY[i]);
                dWZ[i] = n * (wZ[i + 1] - wZ[i]);
                dWW[i] = n * (wW[i + 1] - wW[i]);
            }

            // De Casteljau求值导数控制点
            for (int r = 1; r < n; r++)
            {
                for (int i = 0; i < n - r; i++)
                {
                    dWX[i] = (1 - t) * dWX[i] + t * dWX[i + 1];
                    dWY[i] = (1 - t) * dWY[i] + t * dWY[i + 1];
                    dWZ[i] = (1 - t) * dWZ[i] + t * dWZ[i + 1];
                    dWW[i] = (1 - t) * dWW[i] + t * dWW[i + 1];
                }
            }

            // 商法则：C'(t) = (A'(t) - w'(t)*C(t)) / w(t)
            Point3d C = RationalPointAt(t);
            double wt = wW[0];
            if (Math.Abs(wt) < 1e-15)
                return Vector3d.Zero;

            double dx = (dWX[0] - dWW[0] * C.X) / wt;
            double dy = (dWY[0] - dWW[0] * C.Y) / wt;
            double dz = (dWZ[0] - dWW[0] * C.Z) / wt;

            return new Vector3d(dx, dy, dz);
        }

        /// <summary>
        /// 在参数t处求n阶导数
        /// </summary>
        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            var derivatives = new Vector3d[derivativeCount + 1];
            int n = Degree;

            derivatives[0] = new Vector3d(PointAt(t));

            if (derivativeCount >= 1)
                derivatives[1] = DerivativeAt(t);

            // 非有理曲线：高阶导数通过差分公式计算
            if (!_isRational)
            {
                for (int k = 2; k <= derivativeCount && k <= n; k++)
                {
                    var dPts = new Point3d[n - k + 1];
                    double factorial = 1.0;
                    for (int i = 0; i < k; i++)
                        factorial *= (n - i);

                    for (int i = 0; i <= n - k; i++)
                    {
                        double dx = 0, dy = 0, dz = 0;
                        for (int j = 0; j <= k; j++)
                        {
                            double binomial = Binomial(k, j);
                            double sign = (k - j) % 2 == 0 ? 1.0 : -1.0;
                            int idx = i + j;
                            if (idx >= 0 && idx < _controlPoints.Count)
                            {
                                dx += sign * binomial * _controlPoints[idx].X;
                                dy += sign * binomial * _controlPoints[idx].Y;
                                dz += sign * binomial * _controlPoints[idx].Z;
                            }
                        }
                        dPts[i] = new Point3d(factorial * dx, factorial * dy, factorial * dz);
                    }

                    for (int r = 1; r < n - k + 1; r++)
                    {
                        for (int i = 0; i < n - k + 1 - r; i++)
                        {
                            dPts[i] = new Point3d(
                                (1 - t) * dPts[i].X + t * dPts[i + 1].X,
                                (1 - t) * dPts[i].Y + t * dPts[i + 1].Y,
                                (1 - t) * dPts[i].Z + t * dPts[i + 1].Z
                            );
                        }
                    }

                    derivatives[k] = new Vector3d(dPts[0]);
                }
            }

            return derivatives;
        }

        /// <summary>
        /// 升阶操作
        /// 将贝塞尔曲线的度数提升1阶，几何形状不变
        /// 新控制点通过线性插值原控制点得到
        /// </summary>
        /// <returns>升阶后的贝塞尔曲线</returns>
        public BezierCurve ElevateDegree()
        {
            int n = Degree;
            var newControlPoints = new List<Point3d> { _controlPoints[0] };

            for (int i = 1; i <= n; i++)
            {
                double alpha = (double)i / (n + 1);
                var pt = new Point3d(
                    alpha * _controlPoints[i - 1].X + (1 - alpha) * _controlPoints[i].X,
                    alpha * _controlPoints[i - 1].Y + (1 - alpha) * _controlPoints[i].Y,
                    alpha * _controlPoints[i - 1].Z + (1 - alpha) * _controlPoints[i].Z);
                newControlPoints.Add(pt);
            }

            newControlPoints.Add(_controlPoints[n]);

            if (_isRational && _weights is not null)
            {
                var newWeights = new List<double> { _weights[0] };
                for (int i = 1; i <= n; i++)
                {
                    double alpha = (double)i / (n + 1);
                    newWeights.Add(alpha * _weights[i - 1] + (1 - alpha) * _weights[i]);
                }
                newWeights.Add(_weights[n]);
                return new BezierCurve(newControlPoints, newWeights);
            }

            return new BezierCurve(newControlPoints);
        }

        /// <summary>
        /// 分割贝塞尔曲线
        /// 在参数t处将曲线分割为左右两段
        /// 使用De Casteljau算法的中间结果构造两段贝塞尔曲线
        /// </summary>
        /// <param name="t">分割参数（0~1）</param>
        /// <returns>分割后的两段贝塞尔曲线，[0]=左段，[1]=右段</returns>
        public new BezierCurve[] Split(double t)
        {
            if (t <= 0.0 || t >= 1.0)
                throw new ArgumentException("分割参数必须在(0,1)区间内", nameof(t));

            int n = Degree;

            if (_isRational && _weights is not null)
                return SplitRational(t, n);

            return SplitNonRational(t, n);
        }

        /// <summary>
        /// 非有理贝塞尔曲线分割
        /// De Casteljau算法的中间点即为两段曲线的控制点
        /// </summary>
        private BezierCurve[] SplitNonRational(double t, int n)
        {
            var pts = new Point3d[_controlPoints.Count];
            _controlPoints.CopyTo(pts);

            var leftCps = new List<Point3d> { pts[0] };
            var rightCps = new List<Point3d>();

            for (int r = 1; r <= n; r++)
            {
                rightCps.Insert(0, pts[n - r + 1]);
                for (int i = 0; i <= n - r; i++)
                {
                    pts[i] = new Point3d(
                        (1 - t) * pts[i].X + t * pts[i + 1].X,
                        (1 - t) * pts[i].Y + t * pts[i + 1].Y,
                        (1 - t) * pts[i].Z + t * pts[i + 1].Z);
                }
                leftCps.Add(pts[0]);
            }

            rightCps.Insert(0, pts[0]);

            return new[] { new BezierCurve(leftCps), new BezierCurve(rightCps) };
        }

        /// <summary>
        /// 有理贝塞尔曲线分割
        /// 在齐次坐标空间执行De Casteljau分割，再透视除法还原
        /// </summary>
        private BezierCurve[] SplitRational(double t, int n)
        {
            var wX = new double[_controlPoints.Count];
            var wY = new double[_controlPoints.Count];
            var wZ = new double[_controlPoints.Count];
            var wW = new double[_controlPoints.Count];

            for (int i = 0; i < _controlPoints.Count; i++)
            {
                double w = _weights![i];
                wX[i] = _controlPoints[i].X * w;
                wY[i] = _controlPoints[i].Y * w;
                wZ[i] = _controlPoints[i].Z * w;
                wW[i] = w;
            }

            var leftCps = new List<Point3d>();
            var leftWs = new List<double>();
            var rightCps = new List<Point3d>();
            var rightWs = new List<double>();

            // 左段第一个点
            leftCps.Add(new Point3d(wX[0] / wW[0], wY[0] / wW[0], wZ[0] / wW[0]));
            leftWs.Add(wW[0]);

            for (int r = 1; r <= n; r++)
            {
                // 右段从后往前收集
                double rW = wW[n - r + 1];
                rightCps.Insert(0, new Point3d(wX[n - r + 1] / rW, wY[n - r + 1] / rW, wZ[n - r + 1] / rW));
                rightWs.Insert(0, rW);

                for (int i = 0; i <= n - r; i++)
                {
                    wX[i] = (1 - t) * wX[i] + t * wX[i + 1];
                    wY[i] = (1 - t) * wY[i] + t * wY[i + 1];
                    wZ[i] = (1 - t) * wZ[i] + t * wZ[i + 1];
                    wW[i] = (1 - t) * wW[i] + t * wW[i + 1];
                }

                leftCps.Add(new Point3d(wX[0] / wW[0], wY[0] / wW[0], wZ[0] / wW[0]));
                leftWs.Add(wW[0]);
            }

            // 右段第一个点 = 左段最后一个点
            rightCps.Insert(0, leftCps[leftCps.Count - 1]);
            rightWs.Insert(0, leftWs[leftWs.Count - 1]);

            return new[] { new BezierCurve(leftCps, leftWs), new BezierCurve(rightCps, rightWs) };
        }

        /// <summary>
        /// 变换曲线
        /// </summary>
        public override bool Transform(Transform xform)
        {
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                var p = _controlPoints[i];
                p.Transform(xform);
                _controlPoints[i] = p;
            }
            return true;
        }

        /// <summary>
        /// 转换为NURBS曲线
        /// 贝塞尔曲线是无内部节点的NURBS曲线
        /// 节点向量为 {0,...,0, 1,...,1}（degree+1个0和degree+1个1）
        /// </summary>
        public override NurbsCurve ToNurbsCurve()
        {
            int degree = Degree;
            int cpCount = ControlPointCount;

            var controlPoints = new List<ControlPoint>();
            if (_isRational && _weights is not null)
            {
                for (int i = 0; i < cpCount; i++)
                    controlPoints.Add(new ControlPoint(_controlPoints[i], _weights[i]));
            }
            else
            {
                foreach (var pt in _controlPoints)
                    controlPoints.Add(new ControlPoint(pt));
            }

            // 贝塞尔曲线的节点向量：degree+1个0 + degree+1个1
            var knots = new List<double>();
            for (int i = 0; i <= degree; i++)
                knots.Add(0.0);
            for (int i = 0; i <= degree; i++)
                knots.Add(1.0);

            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        public override GeometryBase Duplicate()
        {
            if (_isRational && _weights is not null)
                return new BezierCurve(new List<Point3d>(_controlPoints), new List<double>(_weights));
            return new BezierCurve(new List<Point3d>(_controlPoints));
        }

        /// <summary>
        /// 计算二项式系数 C(n,k)
        /// </summary>
        private static double Binomial(int n, int k)
        {
            if (k < 0 || k > n) return 0.0;
            double result = 1.0;
            for (int i = 0; i < k; i++)
                result = result * (n - i) / (i + 1);
            return result;
        }
    }
}
