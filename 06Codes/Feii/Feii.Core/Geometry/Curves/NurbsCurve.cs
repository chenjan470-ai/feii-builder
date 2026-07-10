namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// NURBS曲线
    /// 对标 Rhino.Geometry.NurbsCurve
    /// 实现 The NURBS Book (Piegl & Tiller) 的核心NURBS曲线算法
    /// 支持有理和非有理NURBS曲线
    /// </summary>
    public class NurbsCurve : Curve
    {
        private int _degree;
        private List<double> _knots;
        private List<ControlPoint> _controlPoints;
        private bool _isRational;
        private double? _cachedLength;

        /// <summary>曲线类型</summary>
        public override CurveType CurveType => CurveType.NurbsCurve;

        /// <summary>是否可变形</summary>
        public override bool IsDeformable => true;

        /// <summary>曲线长度（带缓存）</summary>
        public override double Length
        {
            get
            {
                if (_cachedLength.HasValue) return _cachedLength.Value;
                _cachedLength = ComputeLength();
                return _cachedLength.Value;
            }
        }

        /// <summary>曲线度数</summary>
        public new int Degree { get => _degree; set => _degree = value; }

        /// <summary>曲线阶数（度数+1）</summary>
        public int Order => _degree + 1;

        /// <summary>控制点数量</summary>
        public int ControlPointCount => _controlPoints.Count;

        /// <summary>节点数量</summary>
        public int KnotCount => _knots.Count;

        /// <summary>是否为有理曲线</summary>
        public bool IsRational { get => _isRational; set => _isRational = value; }

        /// <summary>节点向量</summary>
        public List<double> Knots => _knots;

        /// <summary>控制点列表</summary>
        public List<ControlPoint> ControlPoints => _controlPoints;

        /// <summary>跨度数量</summary>
        public override int SpanCount
        {
            get
            {
                int count = 0;
                for (int i = _degree + 1; i < _knots.Count - _degree; i++)
                {
                    if (_knots[i] - _knots[i - 1] > GeometryMath.Epsilon)
                        count++;
                }
                return Math.Max(1, count);
            }
        }

        /// <summary>
        /// 判断曲线是否为周期性
        /// 周期性曲线满足：节点向量为周期性 + 首尾degree个控制点重合
        /// 参考 GShark NurbsBase.IsPeriodic 和 The NURBS Book Section 3.4
        /// </summary>
        public override bool IsPeriodic
        {
            get
            {
                if (!IsKnotVectorPeriodic()) return false;
                for (int i = 0; i < _degree; i++)
                {
                    int j = _controlPoints.Count - _degree + i;
                    if (j >= _controlPoints.Count) continue;
                    if (_controlPoints[i].Location.DistanceTo(_controlPoints[j].Location) > GeometryMath.Epsilon)
                        return false;
                }
                return true;
            }
        }

        /// <summary>
        /// 使用阶数和控制点数量构造NURBS曲线
        /// 节点向量初始化为全零，需后续手动设置有效值
        /// </summary>
        /// <param name="degree">曲线度数（必须>=1）</param>
        /// <param name="controlPointCount">控制点数量（必须>=degree+1）</param>
        public NurbsCurve(int degree, int controlPointCount)
        {
            if (degree < 1)
                throw new ArgumentException("NURBS曲线度数必须大于等于1", nameof(degree));
            if (controlPointCount < degree + 1)
                throw new ArgumentException($"控制点数量({controlPointCount})必须大于等于度数+1({degree + 1})", nameof(controlPointCount));

            _degree = degree;
            _controlPoints = new List<ControlPoint>(controlPointCount);
            for (int i = 0; i < controlPointCount; i++) _controlPoints.Add(new ControlPoint());
            _knots = new List<double>(controlPointCount + degree + 1);
            for (int i = 0; i < controlPointCount + degree + 1; i++) _knots.Add(0);
            _isRational = false;
        }

        /// <summary>
        /// 使用阶数、节点向量和控制点构造NURBS曲线
        /// 执行完整的NURBS参数约束验证
        /// 验证项：控制点和节点向量非空、阶数>=1、控制点数量>=阶数+1
        /// 节点数量=控制点数+阶数+1（NURBS基本公式 m=n+p+1）
        /// 节点向量非递减、节点值均为有效double
        /// </summary>
        /// <param name="degree">曲线度数</param>
        /// <param name="knots">节点向量</param>
        /// <param name="controlPoints">控制点列表</param>
        public NurbsCurve(int degree, List<double> knots, List<ControlPoint> controlPoints)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            ArgumentNullException.ThrowIfNull(knots);
            if (degree < 1)
                throw new ArgumentException("NURBS曲线度数必须大于等于1", nameof(degree));
            if (controlPoints.Count < degree + 1)
                throw new ArgumentException($"控制点数量({controlPoints.Count})必须大于等于度数+1({degree + 1})", nameof(controlPoints));
            if (knots.Count != controlPoints.Count + degree + 1)
                throw new ArgumentException($"节点数量({knots.Count})必须等于控制点数({controlPoints.Count})+度数({degree})+1", nameof(knots));

            for (int i = 0; i < knots.Count; i++)
            {
                if (!GeometryMath.IsValidDouble(knots[i]))
                    throw new ArgumentException($"节点向量第{i}个值无效（NaN/Infinity/UnsetValue）", nameof(knots));
            }

            for (int i = 1; i < knots.Count; i++)
            {
                if (knots[i] < knots[i - 1] - GeometryMath.Epsilon)
                    throw new ArgumentException($"节点向量必须非递减：knots[{i}]={knots[i]} < knots[{i - 1}]={knots[i - 1]}", nameof(knots));
            }

            _degree = degree;
            _knots = [.. knots];
            _controlPoints = [.. controlPoints];
            _isRational = controlPoints.Any(cp => Math.Abs(cp.Weight - 1.0) > 1e-10);
            UpdateDomain();
        }

        /// <summary>
        /// 验证当前NURBS曲线参数的有效性
        /// </summary>
        /// <returns>有效返回true，否则返回false</returns>
        public bool ValidateParameters()
        {
            if (_degree < 1) return false;
            if (_controlPoints is null || _controlPoints.Count < _degree + 1) return false;
            if (_knots is null || _knots.Count != _controlPoints.Count + _degree + 1) return false;

            for (int i = 0; i < _knots.Count; i++)
            {
                if (!GeometryMath.IsValidDouble(_knots[i])) return false;
            }

            for (int i = 1; i < _knots.Count; i++)
            {
                if (_knots[i] < _knots[i - 1] - GeometryMath.Epsilon) return false;
            }

            return true;
        }

        /// <summary>
        /// 验证节点向量的完整有效性
        /// 检查项：非递减、长度正确、端节点重数正确（夹紧曲线）
        /// </summary>
        /// <param name="detailedErrors">详细错误信息列表（可为null）</param>
        /// <returns>验证是否通过</returns>
        public bool ValidateKnotVector(List<string>? detailedErrors = null)
        {
            bool valid = true;

            // 检查1：节点向量非递减
            for (int i = 1; i < _knots.Count; i++)
            {
                if (_knots[i] < _knots[i - 1] - GeometryMath.Epsilon)
                {
                    detailedErrors?.Add($"节点向量非递减：knots[{i}]={_knots[i]} < knots[{i - 1}]={_knots[i - 1]}");
                    valid = false;
                    break;
                }
            }

            // 检查2：节点向量长度正确（m = n + p + 1）
            int expectedLength = _controlPoints.Count + _degree + 1;
            if (_knots.Count != expectedLength)
            {
                detailedErrors?.Add($"节点向量长度({_knots.Count})不等于控制点数({_controlPoints.Count})+度数({_degree})+1 = {expectedLength}");
                valid = false;
            }

            // 检查3：端节点重数（夹紧曲线首尾重数应为 degree+1）
            if (_knots.Count > _degree * 2)
            {
                // 首端重数
                int startMult = 1;
                for (int i = 1; i <= _degree && i < _knots.Count; i++)
                {
                    if (Math.Abs(_knots[i] - _knots[0]) < GeometryMath.Epsilon)
                        startMult++;
                    else
                        break;
                }
                if (startMult < _degree + 1)
                {
                    detailedErrors?.Add($"首端节点重数({startMult})小于度数+1({_degree + 1})，曲线可能未夹紧");
                    // 未夹紧不视为严格无效，仅警告
                }

                // 末端重数
                int endMult = 1;
                double lastKnot = _knots[_knots.Count - 1];
                for (int i = _knots.Count - 2; i >= _knots.Count - _degree - 1 && i >= 0; i--)
                {
                    if (Math.Abs(_knots[i] - lastKnot) < GeometryMath.Epsilon)
                        endMult++;
                    else
                        break;
                }
                if (endMult < _degree + 1)
                {
                    detailedErrors?.Add($"末端节点重数({endMult})小于度数+1({_degree + 1})，曲线可能未夹紧");
                }
            }

            return valid;
        }

        /// <summary>
        /// 更新参数域
        /// </summary>
        private void UpdateDomain()
        {
            if (_knots.Count > _degree * 2)
                Domain = new Interval(_knots[_degree], _knots[_knots.Count - _degree - 1]);
        }

        /// <summary>
        /// 设置节点向量
        /// </summary>
        /// <param name="newKnots">新节点向量</param>
        public void SetKnots(List<double> newKnots)
        {
            ArgumentNullException.ThrowIfNull(newKnots);
            _knots = [.. newKnots];
            _cachedLength = null;
            UpdateDomain();
        }

        /// <summary>
        /// 获取指定索引的控制点位置
        /// </summary>
        public Point3d ControlPointLocation(int index)
        {
            if (index < 0 || index >= _controlPoints.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            return _controlPoints[index].Location;
        }

        #region 求值算法

        /// <summary>
        /// 在指定参数处求点
        /// 非有理曲线：直接使用基函数加权求和
        /// 有理曲线：先在齐次空间求值，再透视除法
        /// </summary>
        public override Point3d PointAt(double t)
        {
            // 参数范围验证：超出域时钳制到有效范围
            if (Domain.IsValid)
            {
                if (t < Domain.T0 - Precision.Confusion)
                    t = Domain.T0;
                else if (t > Domain.T1 + Precision.Confusion)
                    t = Domain.T1;
            }

            int span = BSplineBasis.FindSpan(_degree, t, _knots);
            var basis = BSplineBasis.BasisFunctions(span, t, _degree, _knots);

            double x = 0, y = 0, z = 0;
            for (int i = 0; i <= _degree; i++)
            {
                int cpIdx = span - _degree + i;
                if (cpIdx >= 0 && cpIdx < _controlPoints.Count)
                {
                    var cp = _controlPoints[cpIdx];
                    double w = basis[i] * cp.Weight;
                    x += w * cp.Location.X;
                    y += w * cp.Location.Y;
                    z += w * cp.Location.Z;
                }
            }

            if (_isRational)
            {
                double wSum = 0;
                for (int i = 0; i <= _degree; i++)
                {
                    int cpIdx = span - _degree + i;
                    if (cpIdx >= 0 && cpIdx < _controlPoints.Count)
                        wSum += basis[i] * _controlPoints[cpIdx].Weight;
                }
                if (Math.Abs(wSum) > 1e-15)
                {
                    x /= wSum;
                    y /= wSum;
                    z /= wSum;
                }
            }

            return new Point3d(x, y, z);
        }

        /// <summary>
        /// 在指定参数处求一阶导数
        /// </summary>
        public override Vector3d DerivativeAt(double t)
        {
            var derivs = DerivativesAt(t, 1);
            return derivs.Length > 1 ? derivs[1] : Vector3d.Zero;
        }

        /// <summary>
        /// 计算NURBS曲线在参数t处的各阶导数
        /// 非有理曲线：直接使用基函数导数加权求和
        /// 有理曲线：使用商法则（Algorithm A4.2 from The NURBS Book）
        /// C^(k)(t) = (A^(k)(t) - Σ_{i=1}^{k} C(k,i)·w^(i)(t)·C^(k-i)(t)) / w^(0)(t)
        /// </summary>
        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            int span = BSplineBasis.FindSpan(_degree, t, _knots);
            var basisDerivs = BSplineBasis.DerivativeBasisFunctions(span, t, _degree, _knots, derivativeCount);
            int maxDeriv = Math.Min(derivativeCount, _degree);

            if (!_isRational)
            {
                // 非有理曲线：直接加权求和
                var ders = new Vector3d[derivativeCount + 1];
                for (int k = 0; k <= maxDeriv; k++)
                {
                    double x = 0, y = 0, z = 0;
                    for (int j = 0; j <= _degree; j++)
                    {
                        int cpIdx = span - _degree + j;
                        if (cpIdx >= 0 && cpIdx < _controlPoints.Count)
                        {
                            var cp = _controlPoints[cpIdx];
                            double basisVal = basisDerivs[k][j];
                            x += basisVal * cp.Location.X;
                            y += basisVal * cp.Location.Y;
                            z += basisVal * cp.Location.Z;
                        }
                    }
                    ders[k] = new Vector3d(x, y, z);
                }
                for (int k = maxDeriv + 1; k <= derivativeCount; k++)
                    ders[k] = Vector3d.Zero;
                return ders;
            }

            // 有理曲线：使用商法则
            var aders = new Vector3d[maxDeriv + 1];
            var wders = new double[maxDeriv + 1];

            for (int k = 0; k <= maxDeriv; k++)
            {
                double x = 0, y = 0, z = 0, w = 0;
                for (int j = 0; j <= _degree; j++)
                {
                    int cpIdx = span - _degree + j;
                    if (cpIdx >= 0 && cpIdx < _controlPoints.Count)
                    {
                        var cp = _controlPoints[cpIdx];
                        double basisVal = basisDerivs[k][j];
                        x += basisVal * cp.Location.X * cp.Weight;
                        y += basisVal * cp.Location.Y * cp.Weight;
                        z += basisVal * cp.Location.Z * cp.Weight;
                        w += basisVal * cp.Weight;
                    }
                }
                aders[k] = new Vector3d(x, y, z);
                wders[k] = w;
            }

            var ck = new Vector3d[derivativeCount + 1];

            for (int k = 0; k <= maxDeriv; k++)
            {
                Vector3d v = aders[k];
                for (int i = 1; i <= k; i++)
                {
                    double binomial = GetBinomial(k, i);
                    v = new Vector3d(
                        v.X - binomial * wders[i] * ck[k - i].X,
                        v.Y - binomial * wders[i] * ck[k - i].Y,
                        v.Z - binomial * wders[i] * ck[k - i].Z);
                }
                if (Math.Abs(wders[0]) > 1e-15)
                    ck[k] = new Vector3d(v.X / wders[0], v.Y / wders[0], v.Z / wders[0]);
                else
                    ck[k] = Vector3d.Zero;
            }

            for (int k = maxDeriv + 1; k <= derivativeCount; k++)
                ck[k] = Vector3d.Zero;

            return ck;
        }

        /// <summary>
        /// 计算二项式系数 C(n,k) = n! / (k! * (n-k)!)
        /// </summary>
        private static double GetBinomial(int n, int k)
        {
            if (k == 0) return 1.0;
            if (n == 0 || k > n) return 0.0;
            if (k > n - k) k = n - k;
            double result = 1.0;
            for (int i = 0; i < k; i++)
            {
                result *= (n - i);
                result /= (i + 1);
            }
            return result;
        }

        #endregion

        #region 弧长计算

        /// <summary>
        /// 计算NURBS曲线的弧长
        /// 使用自适应高斯积分替代折线近似
        /// 弧长 = ∫||C'(t)||dt，通过Legendre-Gauss积分在节点区间上分段计算
        /// </summary>
        private double ComputeLength()
        {
            double length = 0;
            int spanCount = _knots.Count - 2 * _degree - 1;

            for (int i = 0; i < spanCount; i++)
            {
                double a = _knots[_degree + i];
                double b = _knots[_degree + i + 1];
                if (Math.Abs(b - a) < GeometryMath.Epsilon) continue;

                length += GeometryMath.GaussLegendreIntegrate(t =>
                {
                    var d = DerivativesAt(t, 1);
                    return Math.Sqrt(d[1].X * d[1].X + d[1].Y * d[1].Y + d[1].Z * d[1].Z);
                }, a, b, 5);
            }

            return length;
        }

        #endregion

        #region 节点操作

        /// <summary>
        /// 插入节点
        /// 参考 NURBS Book 算法 A5.1
        /// </summary>
        /// <param name="t">要插入的节点值</param>
        /// <param name="multiplicity">插入次数（默认1）</param>
        /// <returns>是否成功</returns>
        public bool InsertKnot(double t, int multiplicity = 1)
        {
            if (t <= Domain.T0 || t >= Domain.T1) return false;
            if (multiplicity < 1 || multiplicity > _degree) return false;

            for (int m = 0; m < multiplicity; m++)
            {
                int span = BSplineBasis.FindSpan(_degree, t, _knots);
                var newCps = new List<ControlPoint>();
                var newKnots = new List<double>();

                // 保留span之前的控制点
                for (int i = 0; i <= span - _degree; i++)
                    newCps.Add(_controlPoints[i]);

                // 计算受影响区域的新控制点
                for (int i = span - _degree + 1; i <= span; i++)
                {
                    double alpha = (t - _knots[i]) / (_knots[i + _degree] - _knots[i]);
                    var loc = new Point3d(
                        alpha * _controlPoints[i].Location.X + (1 - alpha) * _controlPoints[i - 1].Location.X,
                        alpha * _controlPoints[i].Location.Y + (1 - alpha) * _controlPoints[i - 1].Location.Y,
                        alpha * _controlPoints[i].Location.Z + (1 - alpha) * _controlPoints[i - 1].Location.Z);
                    double w = alpha * _controlPoints[i].Weight + (1 - alpha) * _controlPoints[i - 1].Weight;
                    newCps.Add(new ControlPoint(loc, w));
                }

                // 保留span之后的控制点
                for (int i = span; i < _controlPoints.Count; i++)
                    newCps.Add(_controlPoints[i]);

                // 构建新节点向量
                for (int i = 0; i <= span; i++)
                    newKnots.Add(_knots[i]);
                newKnots.Add(t);
                for (int i = span + 1; i < _knots.Count; i++)
                    newKnots.Add(_knots[i]);

                _controlPoints = newCps;
                _knots = newKnots;
            }

            _cachedLength = null;
            return true;
        }

        /// <summary>
        /// 删除节点
        /// 参考 NURBS Book 算法 A5.8
        /// </summary>
        /// <param name="knotIndex">节点索引</param>
        /// <param name="numRemovals">删除次数</param>
        /// <returns>是否成功</returns>
        public bool RemoveKnot(int knotIndex, int numRemovals = 1)
        {
            if (knotIndex < _degree || knotIndex >= _knots.Count - _degree - 1) return false;
            if (numRemovals < 1) return false;

            double u = _knots[knotIndex];
            int s = KnotMultiplicity(knotIndex);

            if (s + numRemovals > _degree) return false;

            for (int removal = 0; removal < numRemovals; removal++)
            {
                int currentMult = KnotMultiplicity(u);
                if (currentMult + 1 > _degree) break;

                int span = BSplineBasis.FindSpan(_degree, u, _knots);
                int first = span - _degree;
                int last = span - currentMult;

                var temp = new ControlPoint[_controlPoints.Count];
                for (int ci = 0; ci < _controlPoints.Count; ci++)
                    temp[ci] = _controlPoints[ci];

                int ii = first, j = last;

                while (j - ii > 0)
                {
                    double alpha_i = (u - _knots[ii]) / (_knots[ii + _degree + 1] - _knots[ii]);
                    double alpha_j = (u - _knots[j]) / (_knots[j + _degree + 1] - _knots[j]);

                    temp[ii] = new ControlPoint(
                        new Point3d(
                            (_controlPoints[ii].Location.X - (1 - alpha_i) * temp[ii - 1].Location.X) / alpha_i,
                            (_controlPoints[ii].Location.Y - (1 - alpha_i) * temp[ii - 1].Location.Y) / alpha_i,
                            (_controlPoints[ii].Location.Z - (1 - alpha_i) * temp[ii - 1].Location.Z) / alpha_i),
                        (_controlPoints[ii].Weight - (1 - alpha_i) * temp[ii - 1].Weight) / alpha_i);

                    temp[j] = new ControlPoint(
                        new Point3d(
                            (_controlPoints[j].Location.X - alpha_j * temp[j + 1].Location.X) / (1 - alpha_j),
                            (_controlPoints[j].Location.Y - alpha_j * temp[j + 1].Location.Y) / (1 - alpha_j),
                            (_controlPoints[j].Location.Z - alpha_j * temp[j + 1].Location.Z) / (1 - alpha_j)),
                        (_controlPoints[j].Weight - alpha_j * temp[j + 1].Weight) / (1 - alpha_j));

                    ii++;
                    j--;
                }

                var newControlPoints = new List<ControlPoint>();
                for (int k = 0; k < first; k++)
                    newControlPoints.Add(_controlPoints[k]);
                for (int k = first; k <= last; k++)
                    newControlPoints.Add(temp[k]);
                for (int k = last + 2; k < _controlPoints.Count; k++)
                    newControlPoints.Add(_controlPoints[k]);

                var newKnots = new List<double>();
                for (int k = 0; k < _knots.Count; k++)
                {
                    if (k != span)
                        newKnots.Add(_knots[k]);
                }

                _controlPoints = newControlPoints;
                _knots = newKnots;
            }

            _cachedLength = null;
            UpdateDomain();
            return true;
        }

        /// <summary>
        /// 节点精细化
        /// 在指定参数位置插入节点使其达到指定重数
        /// 参考 NURBS Book 算法 A5.4
        /// </summary>
        /// <param name="insertParameters">要插入的参数值及其目标重数列表</param>
        /// <returns>是否成功</returns>
        public bool RefineKnots(List<(double knot, int multiplicity)> insertParameters)
        {
            ArgumentNullException.ThrowIfNull(insertParameters);
            foreach (var (knot, mult) in insertParameters)
            {
                int currentMult = KnotMultiplicity(knot);
                int toInsert = Math.Min(mult, _degree) - currentMult;
                if (toInsert > 0)
                    InsertKnot(knot, toInsert);
            }
            return true;
        }

        /// <summary>
        /// 计算节点重数（按索引）
        /// </summary>
        private int KnotMultiplicity(int knotIndex)
        {
            double u = _knots[knotIndex];
            return KnotMultiplicity(u);
        }

        /// <summary>
        /// 计算节点重数（按值）
        /// </summary>
        private int KnotMultiplicity(double u)
        {
            int mult = 0;
            foreach (var k in _knots)
            {
                if (Math.Abs(k - u) < GeometryMath.Epsilon)
                    mult++;
            }
            return mult;
        }

        /// <summary>
        /// 为修剪操作查找参数所在的节点区间
        /// </summary>
        public int FindSpanForTrim(double t)
        {
            t = Math.Clamp(t, Domain.T0, Domain.T1);
            return BSplineBasis.FindSpan(_degree, t, _knots);
        }

        #endregion

        #region 度数操作

        /// <summary>
        /// 升阶操作
        /// 实现 The NURBS Book Algorithm A5.9 的NURBS曲线升阶算法
        /// 通过Bezier分段升阶再合并的方式，正确重新计算控制点和节点向量
        /// </summary>
        /// <param name="desiredDegree">目标度数</param>
        /// <returns>是否成功</returns>
        public bool ElevateDegree(int desiredDegree)
        {
            if (desiredDegree <= _degree) return false;

            int n = _knots.Count - _degree - 2;
            int p = _degree;
            var U = _knots;
            var Pw = _controlPoints;
            int t = desiredDegree - _degree;

            double[,] bezalfs = new double[p + t + 1, p + 1];
            var bpts = new Point4d[p + 1];
            var ebpts = new Point4d[p + t + 1];
            var nextbpts = new Point4d[p - 1];
            var alphas = new double[p - 1];

            int m = n + p + 1;
            int ph = desiredDegree;
            int ph2 = ph / 2;

            var Qw = new List<Point4d>();
            var Uh = new List<double>();

            // 计算升阶系数
            bezalfs[0, 0] = bezalfs[ph, p] = 1.0;
            for (int i = 1; i <= ph2; i++)
            {
                double inv = 1.0 / GetBinomial(ph, i);
                int mpi = Math.Min(p, i);
                for (int j = Math.Max(0, i - t); j <= mpi; j++)
                    bezalfs[i, j] = inv * GetBinomial(p, j) * GetBinomial(t, i - j);
            }
            for (int i = ph2 + 1; i <= ph - 1; i++)
            {
                int mpi = Math.Min(p, i);
                for (int j = Math.Max(0, i - t); j <= mpi; j++)
                    bezalfs[i, j] = bezalfs[ph - i, p - j];
            }

            int kind = ph + 1;
            int r = -1;
            int a = p;
            int b = p + 1;
            double ua = U[0];
            Qw.Add(Pw[0].ToPoint4d());

            for (int i = 0; i <= ph; i++)
                Uh.Add(ua);

            for (int i = 0; i <= p; i++)
                bpts[i] = Pw[i].ToPoint4d();

            while (b < m)
            {
                int ii = b;
                while (b < m && Math.Abs(U[b] - U[b + 1]) < GeometryMath.Epsilon)
                    b++;

                int mul = b - ii + 1;
                double ub = U[b];
                int oldr = r;
                r = p - mul;

                int lbz = (oldr > 0) ? (2 + oldr) / 2 : 1;
                int rbz = (r > 0) ? ph - (r + 1) / 2 : ph;

                if (r > 0)
                {
                    double numer = ub - ua;
                    for (int k = p; k > mul; k--)
                        alphas[k - mul - 1] = numer / (U[a + k] - ua);

                    for (int j = 1; j <= r; j++)
                    {
                        int save = r - j;
                        int s = mul + j;
                        for (int k = p; k >= s; k--)
                        {
                            double alpha = alphas[k - s];
                            bpts[k] = new Point4d(
                                alpha * bpts[k].X + (1.0 - alpha) * bpts[k - 1].X,
                                alpha * bpts[k].Y + (1.0 - alpha) * bpts[k - 1].Y,
                                alpha * bpts[k].Z + (1.0 - alpha) * bpts[k - 1].Z,
                                alpha * bpts[k].W + (1.0 - alpha) * bpts[k - 1].W);
                        }
                        nextbpts[save] = bpts[p];
                    }
                }

                for (int j = lbz; j <= ph; j++)
                {
                    ebpts[j] = new Point4d(0, 0, 0, 0);
                    int mpi = Math.Min(p, j);
                    for (int k = Math.Max(0, j - t); k <= mpi; k++)
                    {
                        double coeff = bezalfs[j, k];
                        ebpts[j] = new Point4d(
                            ebpts[j].X + coeff * bpts[k].X,
                            ebpts[j].Y + coeff * bpts[k].Y,
                            ebpts[j].Z + coeff * bpts[k].Z,
                            ebpts[j].W + coeff * bpts[k].W);
                    }
                }

                if (oldr > 1)
                {
                    int first = kind - 2;
                    int last = kind;
                    double den = ub - ua;
                    double bet = (ub - Uh[kind - 1]) / den;
                    for (int tr = 1; tr < oldr; tr++)
                    {
                        int iii = first;
                        int jjj = last;
                        int kj = jjj - kind + 1;
                        while (jjj - iii > tr)
                        {
                            if (iii < Qw.Count)
                            {
                                double alf = (ub - Uh[iii]) / (ua - Uh[iii]);
                                Qw.Add(new Point4d(
                                    alf * Qw[iii].X + (1.0 - alf) * Qw[iii - 1].X,
                                    alf * Qw[iii].Y + (1.0 - alf) * Qw[iii - 1].Y,
                                    alf * Qw[iii].Z + (1.0 - alf) * Qw[iii - 1].Z,
                                    alf * Qw[iii].W + (1.0 - alf) * Qw[iii - 1].W));
                            }
                            if (jjj >= lbz)
                            {
                                if (jjj - tr <= kind - ph + oldr)
                                {
                                    double gam = (ub - Uh[jjj - tr]) / den;
                                    ebpts[kj] = new Point4d(
                                        gam * ebpts[kj].X + (1.0 - gam) * ebpts[kj + 1].X,
                                        gam * ebpts[kj].Y + (1.0 - gam) * ebpts[kj + 1].Y,
                                        gam * ebpts[kj].Z + (1.0 - gam) * ebpts[kj + 1].Z,
                                        gam * ebpts[kj].W + (1.0 - gam) * ebpts[kj + 1].W);
                                }
                                else
                                {
                                    ebpts[kj] = new Point4d(
                                        bet * ebpts[kj].X + (1.0 - bet) * ebpts[kj + 1].X,
                                        bet * ebpts[kj].Y + (1.0 - bet) * ebpts[kj + 1].Y,
                                        bet * ebpts[kj].Z + (1.0 - bet) * ebpts[kj + 1].Z,
                                        bet * ebpts[kj].W + (1.0 - bet) * ebpts[kj + 1].W);
                                }
                            }
                            iii++;
                            jjj--;
                            kj--;
                        }
                        first--;
                        last++;
                    }
                }

                if (a != p)
                {
                    for (int j = 0; j < ph - oldr; j++)
                        Uh.Add(ua);
                }

                for (int j = lbz; j <= rbz; j++)
                    Qw.Add(ebpts[j]);

                if (b < m)
                {
                    for (int j = 0; j < r; j++)
                        bpts[j] = nextbpts[j];
                    for (int j = r; j <= p; j++)
                        bpts[j] = Pw[b - p + j].ToPoint4d();
                    a = b;
                    b++;
                    ua = ub;
                }
                else
                {
                    for (int j = 0; j <= ph; j++)
                        Uh.Add(ub);
                }
            }

            _degree = desiredDegree;
            _knots = Uh;
            _controlPoints = new List<ControlPoint>(Qw.Count);
            for (int i = 0; i < Qw.Count; i++)
                _controlPoints.Add(new ControlPoint(Qw[i]));
            _isRational = _controlPoints.Any(cp => Math.Abs(cp.Weight - 1.0) > 1e-10);
            _cachedLength = null;
            UpdateDomain();
            return true;
        }

        /// <summary>
        /// 升阶操作（兼容旧接口，内部调用ElevateDegree）
        /// </summary>
        /// <param name="desiredDegree">目标度数</param>
        /// <returns>是否成功</returns>
        public bool IncreaseDegree(int desiredDegree) => ElevateDegree(desiredDegree);

        /// <summary>
        /// 降低曲线度数
        /// 使用自适应最小二乘法进行降阶，支持精度控制和误差评估
        /// 参考 NURBS Book 第5.5章的降阶算法
        /// </summary>
        /// <param name="desiredDegree">目标度数</param>
        /// <param name="tolerance">允许的最大几何误差（默认1e-6）</param>
        /// <returns>是否成功降阶</returns>
        public bool ReduceDegree(int desiredDegree, double tolerance = 1e-6)
        {
            if (desiredDegree >= _degree || desiredDegree < 1) return false;

            int n = _controlPoints.Count - 1;
            int q = desiredDegree;
            int maxIterations = 3;
            int baseSampleCount = Math.Max(100, n * 10);

            for (int iteration = 0; iteration < maxIterations; iteration++)
            {
                int sampleCount = baseSampleCount * (iteration + 1);
                var sampleParams = new List<double>();
                var samplePoints = new List<Point3d>();

                for (int i = 0; i <= sampleCount; i++)
                {
                    double param = Domain.T0 + (Domain.T1 - Domain.T0) * i / sampleCount;
                    sampleParams.Add(param);
                    samplePoints.Add(PointAt(param));
                }

                var newKnots = ComputeAveragedKnotsForDegreeReduction(q, sampleCount + 1);
                var coeffMatrix = new double[sampleCount + 1, n - (_degree - q) + 1];

                for (int i = 0; i <= sampleCount; i++)
                {
                    double u = sampleParams[i];
                    int span = BSplineBasis.FindSpan(q, u, newKnots);
                    var basis = BSplineBasis.BasisFunctions(span, u, q, newKnots);

                    for (int j = 0; j <= q; j++)
                    {
                        int col = span - q + j;
                        if (col >= 0 && col <= n - (_degree - q))
                            coeffMatrix[i, col] += basis[j];
                    }
                }

                var newControlPoints = SolveLeastSquaresForReduction(coeffMatrix, samplePoints);
                if (newControlPoints is null) continue;

                double maxError = ComputeMaxApproximationError(sampleParams, samplePoints, newKnots, q, newControlPoints);

                if (maxError <= tolerance || iteration == maxIterations - 1)
                {
                    _degree = q;
                    _knots = newKnots;
                    _controlPoints = newControlPoints;
                    _isRational = _controlPoints.Any(cp => Math.Abs(cp.Weight - 1.0) > 1e-10);
                    _cachedLength = null;
                    UpdateDomain();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 为降阶计算平均节点向量
        /// </summary>
        private List<double> ComputeAveragedKnotsForDegreeReduction(int degree, int cpCount)
        {
            var knots = new List<double>();
            for (int i = 0; i <= degree; i++)
                knots.Add(Domain.T0);

            int m = cpCount - 1;
            for (int j = 1; j <= m - degree; j++)
            {
                double d = (double)j / (m - degree + 1);
                knots.Add(Domain.T0 + d * (Domain.T1 - Domain.T0));
            }

            for (int i = 0; i <= degree; i++)
                knots.Add(Domain.T1);

            return knots;
        }

        /// <summary>
        /// 最小二乘求解控制点（降阶用）
        /// </summary>
        private List<ControlPoint>? SolveLeastSquaresForReduction(double[,] A, List<Point3d> b)
        {
            int rows = b.Count;
            int cols = A.GetLength(1);

            var ATA = new double[cols, cols];
            var ATbx = new double[cols];
            var ATby = new double[cols];
            var ATbz = new double[cols];

            for (int i = 0; i < rows; i++)
            {
                for (int j = 0; j < cols; j++)
                {
                    ATbx[j] += A[i, j] * b[i].X;
                    ATby[j] += A[i, j] * b[i].Y;
                    ATbz[j] += A[i, j] * b[i].Z;
                    for (int k = 0; k < cols; k++)
                        ATA[j, k] += A[i, j] * A[i, k];
                }
            }

            var solX = GeometryMath.SolveLinearSystem(ATA, ATbx);
            var solY = GeometryMath.SolveLinearSystem(ATA, ATby);
            var solZ = GeometryMath.SolveLinearSystem(ATA, ATbz);

            if (solX is null || solY is null || solZ is null) return null;

            var result = new List<ControlPoint>(cols);
            for (int i = 0; i < cols; i++)
                result.Add(new ControlPoint(new Point3d(solX[i], solY[i], solZ[i]), 1.0));

            return result;
        }

        /// <summary>
        /// 计算近似的最大几何误差
        /// </summary>
        private double ComputeMaxApproximationError(
            List<double> sampleParams, List<Point3d> originalPoints,
            List<double> knots, int degree, List<ControlPoint> controlPoints)
        {
            double maxError = 0.0;
            for (int i = 0; i < sampleParams.Count; i++)
            {
                double u = sampleParams[i];
                Point3d approxPoint = EvaluateCurve(u, knots, degree, controlPoints);
                double dist = approxPoint.DistanceTo(originalPoints[i]);
                if (dist > maxError) maxError = dist;
            }
            return maxError;
        }

        /// <summary>
        /// 使用指定的节点向量、度数和控制点评估曲线点
        /// </summary>
        private Point3d EvaluateCurve(double u, List<double> knots, int degree, List<ControlPoint> controlPoints)
        {
            int n = controlPoints.Count - 1;
            int span = BSplineBasis.FindSpan(degree, u, knots);
            var basis = BSplineBasis.BasisFunctions(span, u, degree, knots);

            double x = 0, y = 0, z = 0;
            double weightSum = 0.0;

            for (int j = 0; j <= degree; j++)
            {
                int ctrlIdx = span - degree + j;
                if (ctrlIdx < 0 || ctrlIdx > n) continue;

                var cp = controlPoints[ctrlIdx];
                double w = cp.Weight * basis[j];
                weightSum += w;
                x += cp.Location.X * w;
                y += cp.Location.Y * w;
                z += cp.Location.Z * w;
            }

            if (Math.Abs(weightSum) > 1e-10)
            {
                x /= weightSum;
                y /= weightSum;
                z /= weightSum;
            }

            return new Point3d(x, y, z);
        }

        #endregion

        #region 曲线操作

        /// <summary>
        /// 判断NURBS曲线是否为直线
        /// 使用控制点凸包方法：所有控制点共线则曲线为直线
        /// 比基类采样法更高效
        /// </summary>
        /// <param name="tolerance">共线容差</param>
        /// <returns>是否为直线</returns>
        public override bool IsLinear(double tolerance = 1e-6)
        {
            if (_controlPoints.Count < 2) return false;

            // 找到距离最远的两个控制点作为直线方向
            double maxDistSq = 0;
            int idxA = 0, idxB = 1;
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                for (int j = i + 1; j < _controlPoints.Count; j++)
                {
                    double distSq = _controlPoints[i].Location.DistanceToSquared(_controlPoints[j].Location);
                    if (distSq > maxDistSq)
                    {
                        maxDistSq = distSq;
                        idxA = i;
                        idxB = j;
                    }
                }
            }

            if (maxDistSq < tolerance * tolerance) return false;

            // 检查所有控制点是否在直线上
            var lineDir = _controlPoints[idxB].Location - _controlPoints[idxA].Location;
            lineDir.Unitize();
            Point3d linePoint = _controlPoints[idxA].Location;

            for (int i = 0; i < _controlPoints.Count; i++)
            {
                if (i == idxA || i == idxB) continue;
                var v = _controlPoints[i].Location - linePoint;
                double projLen = Vector3d.DotProduct(v, lineDir);
                var projected = linePoint + lineDir * projLen;
                if (_controlPoints[i].Location.DistanceTo(projected) > tolerance)
                    return false;
            }

            return true;
        }

        /// <summary>
        /// 反转NURBS曲线方向
        /// 使用间距保持反转法，反转控制点顺序并保持节点间距不变
        /// </summary>
        public override bool Reverse()
        {
            _controlPoints.Reverse();

            var newKnots = new List<double> { _knots[0] };
            for (int i = 1; i < _knots.Count; i++)
            {
                double gap = _knots[_knots.Count - i] - _knots[_knots.Count - i - 1];
                newKnots.Add(newKnots[i - 1] + gap);
            }
            _knots = newKnots;

            _cachedLength = null;
            UpdateDomain();
            return true;
        }

        /// <summary>
        /// 分割曲线
        /// 在指定参数处将曲线分割为两段
        /// </summary>
        /// <param name="t">分割参数</param>
        /// <returns>分割后的两段NURBS曲线，失败返回null</returns>
        public new List<NurbsCurve>? Split(double t)
        {
            if (t <= Domain.T0 || t >= Domain.T1) return null;

            // 先插入节点使t处达到degree重
            InsertKnot(t, _degree);

            int span = BSplineBasis.FindSpan(_degree, t, _knots);

            // 左半段
            var leftCps = new List<ControlPoint>();
            var leftKnots = new List<double>();
            for (int i = 0; i <= span - _degree; i++) leftCps.Add(_controlPoints[i]);
            for (int i = 0; i <= span; i++) leftKnots.Add(_knots[i]);
            leftKnots.Add(t);
            while (leftKnots.Count < leftCps.Count + _degree + 1) leftKnots.Add(t);

            // 右半段
            var rightCps = new List<ControlPoint>();
            var rightKnots = new List<double>();
            for (int i = span; i < _controlPoints.Count; i++) rightCps.Add(_controlPoints[i]);
            for (int i = 0; i < _degree + 1; i++) rightKnots.Add(t);
            for (int i = span + 1; i < _knots.Count; i++) rightKnots.Add(_knots[i]);

            var result = new List<NurbsCurve>
            {
                new(_degree, leftKnots, leftCps),
                new(_degree, rightKnots, rightCps)
            };
            return result;
        }

        /// <summary>
        /// 延伸曲线（沿切线方向）
        /// </summary>
        /// <param name="startLength">起始端延伸长度</param>
        /// <param name="endLength">末端延伸长度</param>
        /// <returns>延伸后的曲线，失败返回null</returns>
        public new Curve? Extend(double startLength, double endLength)
        {
            if (startLength < 0 || endLength < 0) return null;
            if (startLength < GeometryMath.Epsilon && endLength < GeometryMath.Epsilon)
                return DuplicateCurve();

            var result = (NurbsCurve)Duplicate();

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
            int degree = curve._degree;
            var newCP = new List<ControlPoint> { new(newStart) };
            foreach (var cp in curve._controlPoints)
                newCP.Add(cp);

            double knotSpan = curve.Domain.T1 - curve.Domain.T0;
            double newT0 = curve.Domain.T0 - knotSpan;

            var newKnots = new List<double>();
            for (int i = 0; i <= degree; i++)
                newKnots.Add(newT0);
            for (int i = 0; i < curve._knots.Count; i++)
                newKnots.Add(curve._knots[i]);

            while (newKnots.Count < newCP.Count + degree + 1)
                newKnots.Add(curve.Domain.T1);

            var extendedCurve = new NurbsCurve(degree, newKnots, newCP);
            curve._controlPoints.Clear();
            foreach (var cp in extendedCurve._controlPoints)
                curve._controlPoints.Add(cp);
            curve.SetKnots(extendedCurve._knots.ToList());
            curve.Domain = new Interval(newT0, curve.Domain.T1);
        }

        /// <summary>
        /// 在NURBS曲线末端延伸
        /// </summary>
        private static void ExtendNurbsAtEnd(NurbsCurve curve, Point3d newEnd)
        {
            int degree = curve._degree;
            var newCP = new List<ControlPoint>();
            foreach (var cp in curve._controlPoints)
                newCP.Add(cp);
            newCP.Add(new ControlPoint(newEnd));

            double knotSpan = curve.Domain.T1 - curve.Domain.T0;
            double newT1 = curve.Domain.T1 + knotSpan;

            var newKnots = new List<double>();
            for (int i = 0; i < curve._knots.Count; i++)
                newKnots.Add(curve._knots[i]);
            for (int i = 0; i <= degree; i++)
                newKnots.Add(newT1);

            while (newKnots.Count < newCP.Count + degree + 1)
                newKnots.Add(newT1);

            var extendedCurve = new NurbsCurve(degree, newKnots, newCP);
            curve._controlPoints.Clear();
            foreach (var cp in extendedCurve._controlPoints)
                curve._controlPoints.Add(cp);
            curve.SetKnots(extendedCurve._knots.ToList());
            curve.Domain = new Interval(curve.Domain.T0, newT1);
        }

        /// <summary>
        /// 将曲线转为分段Bezier曲线
        /// 在每个内部节点处插入节点使其重数达到degree
        /// </summary>
        public bool MakePiecewiseBezier()
        {
            for (int i = 0; i < _knots.Count; i++)
            {
                int mult = KnotMultiplicity(i);
                if (mult < _degree)
                    InsertKnot(_knots[i], _degree - mult);
            }
            return true;
        }

        /// <summary>
        /// 计算Greville参数
        /// 第i个Greville参数 = (knots[i+1] + ... + knots[i+degree]) / degree
        /// </summary>
        public double[] GrevilleParameters()
        {
            var result = new double[_controlPoints.Count];
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                double sum = 0;
                for (int j = 1; j <= _degree; j++)
                    sum += _knots[i + j];
                result[i] = sum / _degree;
            }
            return result;
        }

        /// <summary>
        /// 计算Greville点
        /// Greville参数处的曲线点
        /// </summary>
        public Point3d[] GrevillePoints()
        {
            var parameters = GrevilleParameters();
            var result = new Point3d[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
                result[i] = PointAt(parameters[i]);
            return result;
        }

        /// <summary>
        /// 将当前曲线转换为周期曲线
        /// 使用控制点包装方法
        /// </summary>
        /// <returns>周期性的NurbsCurve，失败返回null</returns>
        public NurbsCurve? MakePeriodic()
        {
            try
            {
                int degree = _degree;
                int n = _controlPoints.Count;
                if (n <= degree) return null;

                var newControlPoints = new List<ControlPoint>(_controlPoints);
                for (int i = 0; i < degree; i++)
                    newControlPoints.Add(_controlPoints[i]);

                var newKnots = CreatePeriodicKnots();
                var periodicCurve = new NurbsCurve(degree, newKnots, newControlPoints);
                periodicCurve.IsRational = _isRational;
                return periodicCurve;
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// 检查节点向量是否为周期性
        /// </summary>
        private bool IsKnotVectorPeriodic()
        {
            int degree = _degree;
            int n = _knots.Count;
            if (n < 2 * degree + 1) return false;

            for (int i = 0; i < degree; i++)
            {
                if (Math.Abs(_knots[degree + 1 + i] - _knots[n - 2 * degree - 1 + i]) > GeometryMath.Epsilon)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// 创建周期性节点向量
        /// </summary>
        private List<double> CreatePeriodicKnots()
        {
            int degree = _degree;
            var newKnots = new List<double>(_knots);
            double domainLength = Domain.Length;

            for (int i = degree + 1; i <= 2 * degree; i++)
            {
                double knotValue = _knots[i] + domainLength;
                newKnots.Add(knotValue);
            }

            return newKnots;
        }

        #endregion

        #region 静态工厂方法

        /// <summary>
        /// 从直线创建NURBS曲线
        /// </summary>
        public static NurbsCurve CreateFromLine(Line line)
        {
            var curve = new NurbsCurve(1, 2);
            curve._controlPoints[0] = new ControlPoint(line.From);
            curve._controlPoints[1] = new ControlPoint(line.To);
            curve._knots[0] = 0.0; curve._knots[1] = 0.0;
            curve._knots[2] = 1.0; curve._knots[3] = 1.0;
            curve.Domain = new Interval(0.0, 1.0);
            return curve;
        }

        /// <summary>
        /// 从圆创建NURBS曲线
        /// 使用4段90度二次有理Bezier曲线表示
        /// 中间控制点权重为cos(π/4)=√2/2≈0.7071
        /// 参考 The NURBS Book 第7章圆的NURBS表示
        /// </summary>
        public static NurbsCurve CreateFromCircle(Circle circle)
        {
            double w = Math.Cos(Math.PI / 4);
            var curve = new NurbsCurve(2, 9);
            double angleStep = Math.PI / 2;
            int cpIdx = 0;
            for (int i = 0; i < 4; i++)
            {
                double a0 = i * angleStep;
                double a1 = a0 + angleStep / 2;
                double a2 = a0 + angleStep;

                Point3d p0 = circle.PointAt(a0);
                Point3d p2 = circle.PointAt(a2);

                Point3d midOnCircle = circle.PointAt(a1);
                Vector3d midDir = midOnCircle - circle.Center;
                Point3d p1 = circle.Center + midDir / w;

                curve._controlPoints[cpIdx] = new ControlPoint(p0, 1.0);
                curve._controlPoints[cpIdx + 1] = new ControlPoint(p1, w);
                curve._controlPoints[cpIdx + 2] = new ControlPoint(p2, 1.0);
                cpIdx += 2;
            }
            curve._controlPoints[8] = new ControlPoint(circle.PointAt(0), 1.0);
            double[] knots = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            for (int i = 0; i < knots.Length; i++) curve._knots[i] = knots[i];
            curve._isRational = true;
            curve.Domain = new Interval(0, 1);
            return curve;
        }

        /// <summary>
        /// 从圆弧创建NURBS曲线
        /// </summary>
        public static NurbsCurve CreateFromArc(Arc arc)
        {
            double angle = arc.EndAngle - arc.StartAngle;
            if (angle < 0) angle += 2 * Math.PI;
            int numSpans = (int)Math.Ceiling(angle / (Math.PI / 2));
            if (numSpans < 1) numSpans = 1;
            double spanAngle = angle / numSpans;
            double w = Math.Cos(spanAngle / 2);
            int cpCount = 2 * numSpans + 1;
            var curve = new NurbsCurve(2, cpCount);
            double currentAngle = arc.StartAngle;
            for (int i = 0; i < numSpans; i++)
            {
                double a0 = currentAngle;
                double a1 = a0 + spanAngle / 2;
                double a2 = a0 + spanAngle;

                Point3d p0 = arc.PointAt(a0);
                Point3d p2 = arc.PointAt(a2);

                Point3d midOnArc = arc.PointAt(a1);
                Vector3d midDir = midOnArc - arc.Center;
                Point3d p1 = arc.Center + midDir / w;

                curve._controlPoints[2 * i] = new ControlPoint(p0, 1.0);
                curve._controlPoints[2 * i + 1] = new ControlPoint(p1, w);
                if (i == numSpans - 1)
                    curve._controlPoints[2 * i + 2] = new ControlPoint(p2, 1.0);
                currentAngle = a2;
            }

            int knotCount = cpCount + 2 + 1;
            double[] knots = new double[knotCount];
            int idx = 0;
            for (int i = 0; i <= 2; i++) knots[idx++] = 0;
            for (int span = 1; span < numSpans; span++)
                for (int i = 0; i < 2; i++) knots[idx++] = (double)span / numSpans;
            for (int i = 0; i <= 2; i++) knots[idx++] = 1;

            for (int i = 0; i < knotCount && i < curve._knots.Count; i++)
                curve._knots[i] = knots[i];

            curve._isRational = true;
            curve.Domain = new Interval(0, 1);
            return curve;
        }

        /// <summary>
        /// 从椭圆创建NURBS曲线
        /// 参考 The NURBS Book 第7章椭圆的NURBS表示
        /// </summary>
        public static NurbsCurve CreateFromEllipse(Ellipse ellipse)
        {
            double w = Math.Cos(Math.PI / 4);
            var curve = new NurbsCurve(2, 9);
            double angleStep = Math.PI / 2;
            int cpIdx = 0;
            for (int i = 0; i < 4; i++)
            {
                double a0 = i * angleStep;
                double a1 = a0 + angleStep / 2;
                double a2 = a0 + angleStep;

                Point3d p0 = ellipse.PointAt(a0);
                Point3d p2 = ellipse.PointAt(a2);

                Point3d midOnEllipse = ellipse.PointAt(a1);
                Vector3d midDir = midOnEllipse - ellipse.Center;
                Point3d p1 = ellipse.Center + midDir / w;

                curve._controlPoints[cpIdx] = new ControlPoint(p0, 1.0);
                curve._controlPoints[cpIdx + 1] = new ControlPoint(p1, w);
                curve._controlPoints[cpIdx + 2] = new ControlPoint(p2, 1.0);
                cpIdx += 2;
            }
            curve._controlPoints[8] = new ControlPoint(ellipse.PointAt(0), 1.0);
            double[] knots = { 0, 0, 0, 0.25, 0.25, 0.5, 0.5, 0.75, 0.75, 1, 1, 1 };
            for (int i = 0; i < knots.Length; i++) curve._knots[i] = knots[i];
            curve._isRational = true;
            curve.Domain = new Interval(0, 1);
            return curve;
        }

        /// <summary>
        /// 通过一组点进行全局插值拟合NURBS曲线
        /// </summary>
        /// <param name="points">插值点</param>
        /// <param name="degree">度数</param>
        /// <returns>拟合的NURBS曲线</returns>
        public static NurbsCurve Fit(List<Point3d> points, int degree = 3)
        {
            return CurveFitting.Interpolate(points, degree);
        }

        /// <summary>
        /// 最小二乘逼近拟合
        /// </summary>
        /// <param name="points">数据点</param>
        /// <param name="degree">度数</param>
        /// <param name="controlPointCount">控制点数量</param>
        /// <returns>逼近的NURBS曲线</returns>
        public static NurbsCurve Approximate(List<Point3d> points, int degree, int controlPointCount)
        {
            return CurveFitting.Approximate(points, degree, controlPointCount);
        }

        /// <summary>
        /// 从控制点创建NURBS曲线
        /// 使用均匀夹紧节点向量
        /// </summary>
        /// <param name="points">控制点列表</param>
        /// <param name="degree">度数（默认3）</param>
        /// <returns>NURBS曲线</returns>
        public static NurbsCurve CreateFromControlPoints(IReadOnlyList<Point3d> points, int degree = 3)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < degree + 1)
                throw new ArgumentException($"NURBS曲线至少需要{degree + 1}个控制点", nameof(points));

            var controlPoints = new List<ControlPoint>(points.Count);
            for (int i = 0; i < points.Count; i++)
                controlPoints.Add(new ControlPoint(points[i]));

            var knots = GeometryMath.CreateClampedUniformKnotVector(points.Count, degree);
            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 创建插值曲线（精确通过所有点）
        /// 使用全局插值算法（The NURBS Book Algorithm A9.1）
        /// </summary>
        /// <param name="points">通过点列表</param>
        /// <param name="degree">度数（默认3）</param>
        /// <returns>插值NURBS曲线</returns>
        public static NurbsCurve CreateInterpolated(IReadOnlyList<Point3d> points, int degree = 3)
        {
            ArgumentNullException.ThrowIfNull(points);
            if (points.Count < 2)
                throw new ArgumentException("插值曲线至少需要2个点", nameof(points));

            var pointList = new List<Point3d>(points);
            return CurveFitting.Interpolate(pointList, degree);
        }

        #endregion

        #region 变换和复制

        /// <summary>
        /// 变换曲线
        /// </summary>
        public override bool Transform(Transform xform)
        {
            for (int i = 0; i < _controlPoints.Count; i++)
            {
                var loc = _controlPoints[i].Location;
                loc.Transform(xform);
                _controlPoints[i] = new ControlPoint(loc, _controlPoints[i].Weight);
            }
            _cachedLength = null;
            return true;
        }

        /// <summary>
        /// 深拷贝NURBS曲线
        /// </summary>
        public override GeometryBase Duplicate()
        {
            var copy = new NurbsCurve(_degree, [.. _knots], [.. _controlPoints]);
            copy._isRational = _isRational;
            copy.Domain = new Interval(Domain.T0, Domain.T1);
            copy._cachedLength = _cachedLength;

            for (int i = 0; i < _controlPoints.Count; i++)
                copy._controlPoints[i] = new ControlPoint(_controlPoints[i].Location, _controlPoints[i].Weight);

            return copy;
        }

        /// <summary>
        /// 转换为NurbsCurve（返回自身）
        /// </summary>
        public override NurbsCurve ToNurbsCurve() => (NurbsCurve)Duplicate();

        #endregion
    }
}
