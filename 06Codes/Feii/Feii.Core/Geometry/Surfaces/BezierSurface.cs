namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 贝塞尔曲面
    /// 对标 Rhino.Geometry.BezierSurface
    /// 使用伯恩斯坦基函数定义的单段参数曲面
    /// </summary>
    public class BezierSurface : Surface
    {
        private int _degreeU;
        private int _degreeV;
        private ControlPoint[,] _controlPoints;

        /// <summary>U方向次数</summary>
        public override int DegreeU => _degreeU;

        /// <summary>V方向次数</summary>
        public override int DegreeV => _degreeV;

        /// <summary>控制点总数</summary>
        public int ControlPointCount => _controlPoints.GetLength(0) * _controlPoints.GetLength(1);

        /// <summary>是否为有理贝塞尔曲面</summary>
        public bool IsRational { get; set; }

        /// <summary>U方向控制点数</summary>
        public int ControlPointCountU => _controlPoints.GetLength(0);

        /// <summary>V方向控制点数</summary>
        public int ControlPointCountV => _controlPoints.GetLength(1);

        /// <summary>控制点网格</summary>
        public ControlPoint[,] ControlPoints => _controlPoints;

        public override bool IsClosedU => false;
        public override bool IsClosedV => false;
        public override bool IsPeriodicU => false;
        public override bool IsPeriodicV => false;
        public override SurfaceType SurfaceType => SurfaceType.BezierSurface;

        public override double Area
        {
            get
            {
                double area = 0.0;
                int samples = 50;
                double du = 1.0 / samples;
                double dv = 1.0 / samples;
                for (int i = 0; i < samples; i++)
                {
                    for (int j = 0; j < samples; j++)
                    {
                        double u0 = i * du, u1 = (i + 1) * du;
                        double v0 = j * dv, v1 = (j + 1) * dv;
                        double uMid = (u0 + u1) / 2.0;
                        double vMid = (v0 + v1) / 2.0;
                        Vector3d tangentU = DerivativeAt(uMid, vMid, 1, 0);
                        Vector3d tangentV = DerivativeAt(uMid, vMid, 0, 1);
                        Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
                        area += normal.Length * du * dv;
                    }
                }
                return area;
            }
        }

        /// <summary>
        /// 从次数和控制点构造贝塞尔曲面
        /// </summary>
        /// <param name="degreeU">U方向次数</param>
        /// <param name="degreeV">V方向次数</param>
        /// <param name="controlPoints">控制点网格</param>
        public BezierSurface(int degreeU, int degreeV, ControlPoint[,] controlPoints)
        {
            ArgumentNullException.ThrowIfNull(controlPoints);
            if (degreeU < 1) throw new ArgumentException("贝塞尔曲面U方向次数必须大于等于1", nameof(degreeU));
            if (degreeV < 1) throw new ArgumentException("贝塞尔曲面V方向次数必须大于等于1", nameof(degreeV));
            if (controlPoints.GetLength(0) != degreeU + 1)
                throw new ArgumentException($"U方向控制点数({controlPoints.GetLength(0)})必须等于次数+1({degreeU + 1})", nameof(controlPoints));
            if (controlPoints.GetLength(1) != degreeV + 1)
                throw new ArgumentException($"V方向控制点数({controlPoints.GetLength(1)})必须等于次数+1({degreeV + 1})", nameof(controlPoints));

            _degreeU = degreeU;
            _degreeV = degreeV;
            _controlPoints = new ControlPoint[degreeU + 1, degreeV + 1];
            for (int i = 0; i <= degreeU; i++)
                for (int j = 0; j <= degreeV; j++)
                    _controlPoints[i, j] = controlPoints[i, j];
        }

        /// <summary>
        /// 计算贝塞尔曲面上参数(u,v)处的点
        /// 使用De Casteljau算法
        /// </summary>
        /// <param name="u">U参数值（0到1）</param>
        /// <param name="v">V参数值（0到1）</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v)
        {
            double x = 0.0, y = 0.0, z = 0.0, w = 0.0;
            for (int i = 0; i <= _degreeU; i++)
            {
                double basisU = BernsteinBasis(_degreeU, i, u);
                for (int j = 0; j <= _degreeV; j++)
                {
                    double basisV = BernsteinBasis(_degreeV, j, v);
                    var cp = _controlPoints[i, j];
                    double basis = basisU * basisV;
                    x += basis * cp.Location.X * cp.Weight;
                    y += basis * cp.Location.Y * cp.Weight;
                    z += basis * cp.Location.Z * cp.Weight;
                    w += basis * cp.Weight;
                }
            }
            if (Math.Abs(w) < GeometryMath.Epsilon) return Point3d.Unset;
            return new Point3d(x / w, y / w, z / w);
        }

        /// <summary>
        /// 计算贝塞尔曲面上参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">U参数值</param>
        /// <param name="v">V参数值</param>
        /// <returns>单位法向量</returns>
        public override Vector3d NormalAt(double u, double v)
        {
            Vector3d tangentU = DerivativeAt(u, v, 1, 0);
            Vector3d tangentV = DerivativeAt(u, v, 0, 1);
            Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
            return normal.Normalized;
        }

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            double x = 0.0, y = 0.0, z = 0.0, w = 0.0;
            for (int i = 0; i <= _degreeU; i++)
            {
                double basisU = BernsteinBasisDerivative(_degreeU, i, u, derivativeOrderU);
                for (int j = 0; j <= _degreeV; j++)
                {
                    double basisV = BernsteinBasisDerivative(_degreeV, j, v, derivativeOrderV);
                    var cp = _controlPoints[i, j];
                    double basis = basisU * basisV;
                    x += basis * cp.Location.X * cp.Weight;
                    y += basis * cp.Location.Y * cp.Weight;
                    z += basis * cp.Location.Z * cp.Weight;
                    w += basis * cp.Weight;
                }
            }
            if (Math.Abs(w) < GeometryMath.Epsilon) return Vector3d.Zero;
            return new Vector3d(x / w, y / w, z / w);
        }

        /// <summary>
        /// 提升U方向次数
        /// </summary>
        /// <param name="desiredDegree">目标次数</param>
        /// <returns>是否成功</returns>
        public bool IncreaseDegreeU(int desiredDegree)
        {
            if (desiredDegree <= _degreeU) return false;
            int newCPCountU = desiredDegree + 1;
            var newControlPoints = new ControlPoint[newCPCountU, _degreeV + 1];
            for (int j = 0; j <= _degreeV; j++)
            {
                newControlPoints[0, j] = _controlPoints[0, j];
                newControlPoints[newCPCountU - 1, j] = _controlPoints[_degreeU, j];
                for (int i = 1; i < newCPCountU - 1; i++)
                {
                    double alpha = (double)i / desiredDegree;
                    int prevI = Math.Min(i, _degreeU);
                    Point3d interpolated = _controlPoints[Math.Max(0, prevI - 1), j].Location * (1 - alpha) +
                                          _controlPoints[prevI, j].Location * alpha;
                    newControlPoints[i, j] = new ControlPoint(interpolated);
                }
            }
            _degreeU = desiredDegree;
            _controlPoints = newControlPoints;
            return true;
        }

        /// <summary>
        /// 提升V方向次数
        /// </summary>
        /// <param name="desiredDegree">目标次数</param>
        /// <returns>是否成功</returns>
        public bool IncreaseDegreeV(int desiredDegree)
        {
            if (desiredDegree <= _degreeV) return false;
            int newCPCountV = desiredDegree + 1;
            var newControlPoints = new ControlPoint[_degreeU + 1, newCPCountV];
            for (int i = 0; i <= _degreeU; i++)
            {
                newControlPoints[i, 0] = _controlPoints[i, 0];
                newControlPoints[i, newCPCountV - 1] = _controlPoints[i, _degreeV];
                for (int j = 1; j < newCPCountV - 1; j++)
                {
                    double alpha = (double)j / desiredDegree;
                    int prevJ = Math.Min(j, _degreeV);
                    Point3d interpolated = _controlPoints[i, Math.Max(0, prevJ - 1)].Location * (1 - alpha) +
                                          _controlPoints[i, prevJ].Location * alpha;
                    newControlPoints[i, j] = new ControlPoint(interpolated);
                }
            }
            _degreeV = desiredDegree;
            _controlPoints = newControlPoints;
            return true;
        }

        /// <summary>
        /// 转换为NURBS曲面
        /// </summary>
        /// <returns>NURBS曲面</returns>
        public override NurbsSurface ToNurbsSurface()
        {
            int cpCountU = _degreeU + 1;
            int cpCountV = _degreeV + 1;
            var knotsU = new List<double>(new double[cpCountU + _degreeU + 1]);
            var knotsV = new List<double>(new double[cpCountV + _degreeV + 1]);
            for (int i = 0; i <= _degreeU; i++) knotsU[i] = 0.0;
            for (int i = _degreeU + 1; i <= 2 * _degreeU + 1; i++) knotsU[i] = 1.0;
            for (int j = 0; j <= _degreeV; j++) knotsV[j] = 0.0;
            for (int j = _degreeV + 1; j <= 2 * _degreeV + 1; j++) knotsV[j] = 1.0;

            var controlPoints = new ControlPoint[cpCountU, cpCountV];
            for (int i = 0; i < cpCountU; i++)
                for (int j = 0; j < cpCountV; j++)
                    controlPoints[i, j] = new ControlPoint(_controlPoints[i, j].Location, _controlPoints[i, j].Weight);

            return new NurbsSurface(_degreeU, _degreeV, knotsU, knotsV, controlPoints);
        }

        public override GeometryBase Duplicate()
        {
            var copy = new BezierSurface(_degreeU, _degreeV, _controlPoints);
            copy.IsRational = IsRational;
            return copy;
        }

        protected override void OnTransform(Transform xform)
        {
            for (int i = 0; i <= _degreeU; i++)
                for (int j = 0; j <= _degreeV; j++)
                {
                    var cp = _controlPoints[i, j];
                    var transformedPoint = xform * cp.Location;
                    _controlPoints[i, j] = new ControlPoint(transformedPoint, cp.Weight);
                }
        }

        private static double BernsteinBasis(int n, int i, double t)
        {
            if (i < 0 || i > n) return 0.0;
            return Binomial(n, i) * Math.Pow(t, i) * Math.Pow(1.0 - t, n - i);
        }

        private static double BernsteinBasisDerivative(int n, int i, double t, int derivativeOrder)
        {
            if (derivativeOrder == 0) return BernsteinBasis(n, i, t);
            if (derivativeOrder == 1)
            {
                return n * (BernsteinBasis(n - 1, i - 1, t) - BernsteinBasis(n - 1, i, t));
            }
            double result = 0.0;
            double sign = 1.0;
            for (int k = 0; k <= derivativeOrder; k++)
            {
                result += sign * Binomial(derivativeOrder, k) * BernsteinBasis(n - derivativeOrder, i - k, t);
                sign = -sign;
            }
            double factorial = 1.0;
            for (int k = 0; k < derivativeOrder; k++) factorial *= (n - k);
            return factorial * result;
        }

        private static double Binomial(int n, int k)
        {
            if (k < 0 || k > n) return 0.0;
            if (k == 0 || k == n) return 1.0;
            double result = 1.0;
            for (int i = 0; i < k; i++)
                result = result * (n - i) / (i + 1);
            return result;
        }
    }
}
