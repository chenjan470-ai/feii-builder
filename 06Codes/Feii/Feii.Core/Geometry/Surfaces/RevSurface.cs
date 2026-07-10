using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 旋转曲面
    /// 对标 Rhino.Geometry.RevSurface
    /// 由一条母线绕轴线旋转生成的曲面
    /// </summary>
    public class RevSurface : Surface
    {
        private Curves.Curve _revoluteCurve;
        private Line _axisOfRevolution;
        private Interval _revolutionAngle;

        /// <summary>母线</summary>
        public Curves.Curve Curve => _revoluteCurve;

        /// <summary>旋转轴</summary>
        public Line Axis => _axisOfRevolution;

        /// <summary>旋转角度域</summary>
        public Interval AngleDomain => _revolutionAngle;

        /// <summary>是否为完整旋转（2π）</summary>
        public bool IsFullRevolution => Math.Abs(_revolutionAngle.Length - 2.0 * Math.PI) < Precision.ZeroTolerance;

        public override int DegreeU => 3;
        public override int DegreeV => _revoluteCurve is Curves.NurbsCurve nc ? nc.Degree : 3;
        public override bool IsClosedU => IsFullRevolution;
        public override bool IsClosedV => _revoluteCurve.IsClosed;
        public override bool IsPeriodicU => IsClosedU;
        public override bool IsPeriodicV => _revoluteCurve.IsPeriodic;
        public override SurfaceType SurfaceType => SurfaceType.RevSurface;

        public override double Area
        {
            get
            {
                double area = 0.0;
                int samplesU = 50, samplesV = 50;
                double du = (_revolutionAngle.T1 - _revolutionAngle.T0) / samplesU;
                double dv = (_revoluteCurve.Domain.T1 - _revoluteCurve.Domain.T0) / samplesV;
                for (int i = 0; i < samplesU; i++)
                {
                    for (int j = 0; j < samplesV; j++)
                    {
                        double u0 = _revolutionAngle.T0 + i * du;
                        double u1 = u0 + du;
                        double v0 = _revoluteCurve.Domain.T0 + j * dv;
                        double v1 = v0 + dv;
                        area += ComputePatchArea(u0, u1, v0, v1);
                    }
                }
                return area;
            }
        }

        /// <summary>
        /// 从母线、旋转轴和角度域构造旋转曲面
        /// </summary>
        /// <param name="revoluteCurve">母线</param>
        /// <param name="axisOfRevolution">旋转轴</param>
        /// <param name="revolutionAngle">旋转角度域</param>
        public RevSurface(Curves.Curve revoluteCurve, Line axisOfRevolution, Interval revolutionAngle)
        {
            _revoluteCurve = revoluteCurve;
            _axisOfRevolution = axisOfRevolution;
            _revolutionAngle = revolutionAngle;
        }

        /// <summary>
        /// 计算旋转曲面上参数(u,v)处的点
        /// </summary>
        /// <param name="u">旋转角度参数</param>
        /// <param name="v">母线参数</param>
        /// <returns>曲面上的点</returns>
        public override Point3d PointAt(double u, double v)
        {
            Point3d curvePoint = _revoluteCurve.PointAt(v);
            return RotatePointAroundAxis(curvePoint, _axisOfRevolution, u);
        }

        /// <summary>
        /// 计算旋转曲面上参数(u,v)处的法向量
        /// </summary>
        /// <param name="u">旋转角度参数</param>
        /// <param name="v">母线参数</param>
        /// <returns>单位法向量</returns>
        public override Vector3d NormalAt(double u, double v)
        {
            var derivatives = ComputeDerivatives(u, v, 1);
            Vector3d tangentU = derivatives[1, 0];
            Vector3d tangentV = derivatives[0, 1];
            Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
            return normal.Normalized;
        }

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            var derivatives = ComputeDerivatives(u, v, Math.Max(derivativeOrderU, derivativeOrderV));
            return derivatives[derivativeOrderU, derivativeOrderV];
        }

        public override NurbsSurface ToNurbsSurface()
        {
            return ToNurbsSurface(Precision.Confusion);
        }

        /// <summary>
        /// 将旋转曲面转换为NURBS曲面（指定弦高容差）
        /// <para>控制点数基于旋转角度和容差动态计算，对标 OCCT BRepBuilderAPI_MakeRevolution</para>
        /// <para>算法：每段圆弧的控制点数 = ceil(angle / (2 * acos(1 - tolerance/radius)))，最少2段</para>
        /// </summary>
        /// <param name="chordalTolerance">弦高容差（模型单位），默认 Precision.Confusion = 1e-7</param>
        /// <returns>NURBS曲面</returns>
        public NurbsSurface ToNurbsSurface(double chordalTolerance)
        {
            var nurbsCurve = _revoluteCurve.ToNurbsCurve();
            if (nurbsCurve == null) return new NurbsSurface(1, 1, 2, 2);

            int degreeU = 3;
            int degreeV = nurbsCurve.Degree;
            int cpCountV = nurbsCurve.ControlPointCount;

            // 基于容差动态计算U方向控制点数
            // 对标 OCCT BRepBuilderAPI_MakeRevolution：根据旋转角度和弦高容差确定分段数
            double revolutionAngle = _revolutionAngle.Length;
            int spanCount = ComputeRevolutionSpanCount(revolutionAngle, chordalTolerance);
            int cpCountU = spanCount * 2 + 1; // 每段圆弧2个控制点 + 1个端点

            var surface = new NurbsSurface(degreeU, degreeV, cpCountU, cpCountV);
            double angleStep = revolutionAngle / spanCount;
            double weight = Math.Cos(angleStep / 2);

            for (int i = 0; i < cpCountU; i++)
            {
                double angle = _revolutionAngle.T0 + i * angleStep / 2; // 每2个控制点对应1段
                for (int j = 0; j < cpCountV; j++)
                {
                    var cp = nurbsCurve.ControlPoints[j];
                    Point3d rotatedPoint = RotatePointAroundAxis(cp.Location, _axisOfRevolution, angle);
                    double w = (i % 2 == 0) ? cp.Weight : cp.Weight * weight;
                    surface.ControlPoints[i, j] = new ControlPoint(rotatedPoint, w);
                }
            }

            // 设置U方向节点向量（clamped B-spline，degree=3）
            // 模式：0,0,0,0, [内节点×2]..., 1,1,1,1
            // 每段圆弧对应2个内节点（重复度1）
            int knotCountU = cpCountU + degreeU + 1;
            for (int i = 0; i < knotCountU && i < surface.KnotsU.Count; i++)
            {
                if (i < degreeU + 1)
                    surface.KnotsU[i] = _revolutionAngle.T0;
                else if (i >= knotCountU - degreeU - 1)
                    surface.KnotsU[i] = _revolutionAngle.T1;
                else
                {
                    // 内节点均匀分布
                    int innerIndex = i - degreeU;
                    int innerCount = knotCountU - 2 * (degreeU + 1);
                    double t = (double)innerIndex / (innerCount + 1);
                    surface.KnotsU[i] = _revolutionAngle.T0 + t * revolutionAngle;
                }
            }

            // V方向节点向量直接复制母线
            for (int j = 0; j < nurbsCurve.KnotCount && j < surface.KnotsV.Count; j++)
                surface.KnotsV[j] = nurbsCurve.Knots[j];

            surface.IsRational = true;
            return surface;
        }

        /// <summary>
        /// 基于弦高容差计算旋转圆弧的分段数
        /// <para>公式：n = ceil(θ / (2 × acos(1 - ε/r)))，最少2段</para>
        /// <para>其中 θ=旋转角度，ε=弦高容差，r=母线到轴的最大距离</para>
        /// <para>对标 OCCT BRepBuilderAPI_MakeRevolution 的精度控制</para>
        /// </summary>
        /// <param name="revolutionAngle">旋转角度（弧度）</param>
        /// <param name="chordalTolerance">弦高容差（模型单位）</param>
        /// <returns>分段数（≥2）</returns>
        private int ComputeRevolutionSpanCount(double revolutionAngle, double chordalTolerance)
        {
            // 计算母线到旋转轴的最大距离（近似）
            double maxRadius = EstimateMaxRadius();

            // 当半径极小时（如轴上点），使用角度容差
            if (maxRadius < Precision.ZeroTolerance)
            {
                // 纯角度控制：每90°至少4段（OCCT默认）
                return Math.Max(2, (int)Math.Ceiling(revolutionAngle / (Math.PI / 8)));
            }

            // 弦高容差转角度：每段最大角度 = 2 × acos(1 - ε/r)
            double maxSpanAngle = 2.0 * Math.Acos(Math.Max(-1.0, Math.Min(1.0, 1.0 - chordalTolerance / maxRadius)));
            if (maxSpanAngle < Precision.Angular)
                maxSpanAngle = Math.PI / 8; // 回退到每段22.5°

            int spanCount = (int)Math.Ceiling(revolutionAngle / maxSpanAngle);
            return Math.Max(2, Math.Min(spanCount, 64)); // 限制最大64段，防止过度细分
        }

        /// <summary>
        /// 估算母线到旋转轴的最大距离
        /// </summary>
        private double EstimateMaxRadius()
        {
            double maxRadius = 0.0;
            var axisDir = _axisOfRevolution.Direction.Normalized;
            var axisStart = _axisOfRevolution.From;

            // 采样母线上的点计算到轴的距离
            int sampleCount = Math.Min(20, _revoluteCurve.Domain.Length < Precision.ZeroTolerance ? 1 : 20);
            for (int i = 0; i <= sampleCount; i++)
            {
                double t = _revoluteCurve.Domain.T0 + (double)i / sampleCount * _revoluteCurve.Domain.Length;
                var pt = _revoluteCurve.PointAt(t);
                var toPoint = pt - axisStart;
                var parallel = Vector3d.DotProduct(toPoint, axisDir) * axisDir;
                var perpendicular = toPoint - parallel;
                double radius = perpendicular.Length;
                if (radius > maxRadius)
                    maxRadius = radius;
            }

            return maxRadius;
        }

        public override GeometryBase Duplicate() =>
            new RevSurface((Curves.Curve)_revoluteCurve.Duplicate(), _axisOfRevolution, _revolutionAngle);

        private static Point3d RotatePointAroundAxis(Point3d point, Line axis, double angle)
        {
            Vector3d axisDir = axis.Direction.Normalized;
            Point3d axisStart = axis.From;
            Vector3d toPoint = point - axisStart;
            Vector3d parallel = Vector3d.DotProduct(toPoint, axisDir) * axisDir;
            Vector3d perpendicular = toPoint - parallel;
            Vector3d xAxis = perpendicular.Normalized;
            Vector3d yAxis = Vector3d.CrossProduct(axisDir, xAxis);
            double radius = perpendicular.Length;
            if (radius < GeometryMath.Epsilon)
                return axisStart + parallel;
            double cosAngle = Math.Cos(angle);
            double sinAngle = Math.Sin(angle);
            Vector3d rotatedPerpendicular = radius * (cosAngle * xAxis + sinAngle * yAxis);
            return axisStart + parallel + rotatedPerpendicular;
        }

        private Vector3d[,] ComputeDerivatives(double u, double v, int maxDerivative)
        {
            var derivatives = new Vector3d[maxDerivative + 1, maxDerivative + 1];
            Point3d curvePoint = _revoluteCurve.PointAt(v);
            Vector3d curveTangent = _revoluteCurve.TangentAt(v);
            Vector3d axisDir = _axisOfRevolution.Direction.Normalized;
            Point3d axisStart = _axisOfRevolution.From;
            Vector3d toPoint = curvePoint - axisStart;
            Vector3d parallel = Vector3d.DotProduct(toPoint, axisDir) * axisDir;
            Vector3d perpendicular = toPoint - parallel;
            double radius = perpendicular.Length;
            Vector3d xAxis = radius > GeometryMath.Epsilon ? perpendicular.Normalized : Vector3d.XAxis;
            Vector3d yAxis = Vector3d.CrossProduct(axisDir, xAxis);
            double cosU = Math.Cos(u);
            double sinU = Math.Sin(u);
            Point3d pt = PointAt(u, v);
            derivatives[0, 0] = new Vector3d(pt.X, pt.Y, pt.Z);
            if (maxDerivative >= 1)
            {
                derivatives[1, 0] = radius * (-sinU * xAxis + cosU * yAxis);
                derivatives[0, 1] = RotateVectorAroundAxis(curveTangent, axisDir, u);
            }
            if (maxDerivative >= 2)
            {
                derivatives[2, 0] = radius * (-cosU * xAxis - sinU * yAxis);
                derivatives[1, 1] = Vector3d.Zero;
                derivatives[0, 2] = Vector3d.Zero;
            }
            return derivatives;
        }

        private static Vector3d RotateVectorAroundAxis(Vector3d vector, Vector3d axisDir, double angle)
        {
            double cosAngle = Math.Cos(angle);
            double sinAngle = Math.Sin(angle);
            Vector3d parallel = Vector3d.DotProduct(vector, axisDir) * axisDir;
            Vector3d perpendicular = vector - parallel;
            Vector3d xAxis = perpendicular.Normalized;
            Vector3d yAxis = Vector3d.CrossProduct(axisDir, xAxis);
            double length = perpendicular.Length;
            Vector3d rotatedPerpendicular = length * (cosAngle * xAxis + sinAngle * yAxis);
            return parallel + rotatedPerpendicular;
        }

        private double ComputePatchArea(double u0, double u1, double v0, double v1)
        {
            double du = (u1 - u0) / 2.0;
            double dv = (v1 - v0) / 2.0;
            double uMid = (u0 + u1) / 2.0;
            double vMid = (v0 + v1) / 2.0;
            var derivatives = ComputeDerivatives(uMid, vMid, 1);
            Vector3d tangentU = derivatives[1, 0];
            Vector3d tangentV = derivatives[0, 1];
            Vector3d normal = Vector3d.CrossProduct(tangentU, tangentV);
            return normal.Length * du * dv * 4;
        }
    }
}
