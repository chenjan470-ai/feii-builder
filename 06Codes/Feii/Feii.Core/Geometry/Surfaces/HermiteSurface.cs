using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 埃尔米特曲面
    /// 对标 Rhino.Geometry.HermiteSurface
    /// 由边界曲线和跨界导数定义的双三次埃尔米特插值曲面
    /// 在四个角点处给定位置和一阶导数，沿边界进行三次Hermite插值
    /// </summary>
    public class HermiteSurface : Surface
    {
        private readonly Point3d _p00, _p10, _p01, _p11;
        private readonly Vector3d _dU00, _dU10, _dU01, _dU11;
        private readonly Vector3d _dV00, _dV10, _dV01, _dV11;
        private readonly Vector3d _dUV00, _dUV10, _dUV01, _dUV11;

        public override ObjectType ObjectType => ObjectType.Surface;
        public override int DegreeU => 3;
        public override int DegreeV => 3;
        public override bool IsClosedU => false;
        public override bool IsClosedV => false;
        public override bool IsPeriodicU => false;
        public override bool IsPeriodicV => false;
        public override SurfaceType SurfaceType => SurfaceType.Hermite;

        /// <summary>角点(0,0)的位置</summary>
        public Point3d P00 => _p00;
        /// <summary>角点(1,0)的位置</summary>
        public Point3d P10 => _p10;
        /// <summary>角点(0,1)的位置</summary>
        public Point3d P01 => _p01;
        /// <summary>角点(1,1)的位置</summary>
        public Point3d P11 => _p11;

        /// <summary>角点(0,0)处U方向导数</summary>
        public Vector3d DU00 => _dU00;
        /// <summary>角点(1,0)处U方向导数</summary>
        public Vector3d DU10 => _dU10;
        /// <summary>角点(0,1)处U方向导数</summary>
        public Vector3d DU01 => _dU01;
        /// <summary>角点(1,1)处U方向导数</summary>
        public Vector3d DU11 => _dU11;

        /// <summary>角点(0,0)处V方向导数</summary>
        public Vector3d DV00 => _dV00;
        /// <summary>角点(1,0)处V方向导数</summary>
        public Vector3d DV10 => _dV10;
        /// <summary>角点(0,1)处V方向导数</summary>
        public Vector3d DV01 => _dV01;
        /// <summary>角点(1,1)处V方向导数</summary>
        public Vector3d DV11 => _dV11;

        /// <summary>角点(0,0)处混合导数</summary>
        public Vector3d DUV00 => _dUV00;
        /// <summary>角点(1,0)处混合导数</summary>
        public Vector3d DUV10 => _dUV10;
        /// <summary>角点(0,1)处混合导数</summary>
        public Vector3d DUV01 => _dUV01;
        /// <summary>角点(1,1)处混合导数</summary>
        public Vector3d DUV11 => _dUV11;

        /// <summary>
        /// 从16个Hermite参数构造埃尔米特曲面
        /// 4个角点位置 + 4个U方向导数 + 4个V方向导数 + 4个混合导数
        /// </summary>
        public HermiteSurface(
            Point3d p00, Point3d p10, Point3d p01, Point3d p11,
            Vector3d dU00, Vector3d dU10, Vector3d dU01, Vector3d dU11,
            Vector3d dV00, Vector3d dV10, Vector3d dV01, Vector3d dV11,
            Vector3d dUV00, Vector3d dUV10, Vector3d dUV01, Vector3d dUV11)
        {
            _p00 = p00; _p10 = p10; _p01 = p01; _p11 = p11;
            _dU00 = dU00; _dU10 = dU10; _dU01 = dU01; _dU11 = dU11;
            _dV00 = dV00; _dV10 = dV10; _dV01 = dV01; _dV11 = dV11;
            _dUV00 = dUV00; _dUV10 = dUV10; _dUV01 = dUV01; _dUV11 = dUV11;
            DomainU = new Interval(0.0, 1.0);
            DomainV = new Interval(0.0, 1.0);
        }

        /// <summary>
        /// 从四条边界曲线构造埃尔米特曲面
        /// 自动从边界曲线中提取角点位置和跨界导数
        /// </summary>
        /// <param name="u0Curve">u=0边界曲线</param>
        /// <param name="u1Curve">u=1边界曲线</param>
        /// <param name="v0Curve">v=0边界曲线</param>
        /// <param name="v1Curve">v=1边界曲线</param>
        public HermiteSurface(Curve u0Curve, Curve u1Curve, Curve v0Curve, Curve v1Curve)
        {
            ArgumentNullException.ThrowIfNull(u0Curve);
            ArgumentNullException.ThrowIfNull(u1Curve);
            ArgumentNullException.ThrowIfNull(v0Curve);
            ArgumentNullException.ThrowIfNull(v1Curve);

            _p00 = v0Curve.PointAt(v0Curve.Domain.T0);
            _p10 = v0Curve.PointAt(v0Curve.Domain.T1);
            _p01 = v1Curve.PointAt(v1Curve.Domain.T0);
            _p11 = v1Curve.PointAt(v1Curve.Domain.T1);

            _dV00 = u0Curve.TangentAt(u0Curve.Domain.T0);
            _dV10 = u1Curve.TangentAt(u1Curve.Domain.T0);
            _dV01 = u0Curve.TangentAt(u0Curve.Domain.T1);
            _dV11 = u1Curve.TangentAt(u1Curve.Domain.T1);

            _dU00 = v0Curve.TangentAt(v0Curve.Domain.T0);
            _dU10 = v0Curve.TangentAt(v0Curve.Domain.T1);
            _dU01 = v1Curve.TangentAt(v1Curve.Domain.T0);
            _dU11 = v1Curve.TangentAt(v1Curve.Domain.T1);

            _dUV00 = Vector3d.Zero;
            _dUV10 = Vector3d.Zero;
            _dUV01 = Vector3d.Zero;
            _dUV11 = Vector3d.Zero;

            DomainU = new Interval(0.0, 1.0);
            DomainV = new Interval(0.0, 1.0);
        }

        /// <summary>
        /// 双三次Hermite基函数计算曲面点
        /// S(u,v) = Σ H_i(u) * H_j(v) * C_ij
        /// 其中 H_i 是三次Hermite基函数，C_ij 是系数矩阵
        /// </summary>
        public override Point3d PointAt(double u, double v)
        {
            double u0 = DomainU.NormalizedParameterAt(u);
            double v0 = DomainV.NormalizedParameterAt(v);

            return new Point3d(
                HermiteBasisSum(u0, v0, _p00.X, _p10.X, _p01.X, _p11.X, _dU00.X, _dU10.X, _dU01.X, _dU11.X, _dV00.X, _dV10.X, _dV01.X, _dV11.X, _dUV00.X, _dUV10.X, _dUV01.X, _dUV11.X),
                HermiteBasisSum(u0, v0, _p00.Y, _p10.Y, _p01.Y, _p11.Y, _dU00.Y, _dU10.Y, _dU01.Y, _dU11.Y, _dV00.Y, _dV10.Y, _dV01.Y, _dV11.Y, _dUV00.Y, _dUV10.Y, _dUV01.Y, _dUV11.Y),
                HermiteBasisSum(u0, v0, _p00.Z, _p10.Z, _p01.Z, _p11.Z, _dU00.Z, _dU10.Z, _dU01.Z, _dU11.Z, _dV00.Z, _dV10.Z, _dV01.Z, _dV11.Z, _dUV00.Z, _dUV10.Z, _dUV01.Z, _dUV11.Z));
        }

        /// <summary>
        /// 计算双三次Hermite基函数的标量和
        /// </summary>
        private static double HermiteBasisSum(double u, double v,
            double p00, double p10, double p01, double p11,
            double du00, double du10, double du01, double du11,
            double dv00, double dv10, double dv01, double dv11,
            double duv00, double duv10, double duv01, double duv11)
        {
            double h00u = H00(u), h10u = H10(u), h01u = H01(u), h11u = H11(u);
            double h00v = H00(v), h10v = H10(v), h01v = H01(v), h11v = H11(v);

            return h00u * h00v * p00 + h01u * h00v * p10
                 + h00u * h01v * p01 + h01u * h01v * p11
                 + h10u * h00v * du00 + h11u * h00v * du10
                 + h10u * h01v * du01 + h11u * h01v * du11
                 + h00u * h10v * dv00 + h01u * h10v * dv10
                 + h00u * h11v * dv01 + h01u * h11v * dv11
                 + h10u * h10v * duv00 + h11u * h10v * duv10
                 + h10u * h11v * duv01 + h11u * h11v * duv11;
        }

        /// <summary>Hermite基函数 H00(t) = 2t³ - 3t² + 1</summary>
        private static double H00(double t) { double t2 = t * t, t3 = t2 * t; return 2 * t3 - 3 * t2 + 1; }
        /// <summary>Hermite基函数 H10(t) = t³ - 2t² + t</summary>
        private static double H10(double t) { double t2 = t * t, t3 = t2 * t; return t3 - 2 * t2 + t; }
        /// <summary>Hermite基函数 H01(t) = -2t³ + 3t²</summary>
        private static double H01(double t) { double t2 = t * t, t3 = t2 * t; return -2 * t3 + 3 * t2; }
        /// <summary>Hermite基函数 H11(t) = t³ - t²</summary>
        private static double H11(double t) { double t2 = t * t, t3 = t2 * t; return t3 - t2; }

        /// <summary>Hermite基函数导数 H00'(t) = 6t² - 6t</summary>
        private static double DH00(double t) { return 6 * t * t - 6 * t; }
        /// <summary>Hermite基函数导数 H10'(t) = 3t² - 4t + 1</summary>
        private static double DH10(double t) { return 3 * t * t - 4 * t + 1; }
        /// <summary>Hermite基函数导数 H01'(t) = -6t² + 6t</summary>
        private static double DH01(double t) { return -6 * t * t + 6 * t; }
        /// <summary>Hermite基函数导数 H11'(t) = 3t² - 2t</summary>
        private static double DH11(double t) { return 3 * t * t - 2 * t; }

        public override Vector3d NormalAt(double u, double v)
        {
            var su = DerivativeAt(u, v, 1, 0);
            var sv = DerivativeAt(u, v, 0, 1);
            var n = Vector3d.CrossProduct(su, sv);
            n.Unitize();
            return n;
        }

        public override Vector3d DerivativeAt(double u, double v, int derivativeOrderU, int derivativeOrderV)
        {
            double u0 = DomainU.NormalizedParameterAt(u);
            double v0 = DomainV.NormalizedParameterAt(v);
            double du = DomainU.Length;
            double dv = DomainV.Length;

            double dhu0, dhu1;
            double dhv0, dhv1;

            if (derivativeOrderU == 0) { dhu0 = H00(u0); dhu1 = H10(u0); }
            else if (derivativeOrderU == 1) { dhu0 = DH00(u0) / du; dhu1 = DH10(u0) / du; }
            else { dhu0 = 0; dhu1 = 0; }

            double dhu2 = derivativeOrderU == 0 ? H01(u0) : derivativeOrderU == 1 ? DH01(u0) / du : 0;
            double dhu3 = derivativeOrderU == 0 ? H11(u0) : derivativeOrderU == 1 ? DH11(u0) / du : 0;

            if (derivativeOrderV == 0) { dhv0 = H00(v0); dhv1 = H10(v0); }
            else if (derivativeOrderV == 1) { dhv0 = DH00(v0) / dv; dhv1 = DH10(v0) / dv; }
            else { dhv0 = 0; dhv1 = 0; }

            double dhv2 = derivativeOrderV == 0 ? H01(v0) : derivativeOrderV == 1 ? DH01(v0) / dv : 0;
            double dhv3 = derivativeOrderV == 0 ? H11(v0) : derivativeOrderV == 1 ? DH11(v0) / dv : 0;

            var hu = new[] { dhu0, dhu2, dhu1, dhu3 };
            var hv = new[] { dhv0, dhv2, dhv1, dhv3 };
            var coeffs = new Vector3d[] { new Vector3d(_p00), new Vector3d(_p10), new Vector3d(_p01), new Vector3d(_p11), _dU00, _dU10, _dU01, _dU11, _dV00, _dV10, _dV01, _dV11, _dUV00, _dUV10, _dUV01, _dUV11 };

            var result = Vector3d.Zero;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    result += hu[i] * hv[j] * coeffs[i * 4 + j];

            return result;
        }

        public override double Area
        {
            get
            {
                const int n = 20;
                double area = 0;
                double du = 1.0 / n, dv = 1.0 / n;
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        double u = (i + 0.5) * du, v = (j + 0.5) * dv;
                        var su = DerivativeAt(u, v, 1, 0);
                        var sv = DerivativeAt(u, v, 0, 1);
                        area += Vector3d.CrossProduct(su, sv).Length * du * dv;
                    }
                }
                return area;
            }
        }

        public override NurbsSurface ToNurbsSurface()
        {
            var cp = new ControlPoint[4, 4];
            cp[0, 0] = new ControlPoint(_p00);
            cp[3, 0] = new ControlPoint(_p10);
            cp[0, 3] = new ControlPoint(_p01);
            cp[3, 3] = new ControlPoint(_p11);

            cp[1, 0] = new ControlPoint(_p00 + _dU00 / 3.0);
            cp[2, 0] = new ControlPoint(_p10 - _dU10 / 3.0);
            cp[0, 1] = new ControlPoint(_p00 + _dV00 / 3.0);
            cp[0, 2] = new ControlPoint(_p01 - _dV01 / 3.0);
            cp[3, 1] = new ControlPoint(_p10 + _dV10 / 3.0);
            cp[3, 2] = new ControlPoint(_p11 - _dV11 / 3.0);
            cp[1, 3] = new ControlPoint(_p01 + _dU01 / 3.0);
            cp[2, 3] = new ControlPoint(_p11 - _dU11 / 3.0);

            cp[1, 1] = new ControlPoint(_p00 + _dU00 / 3.0 + _dV00 / 3.0 + _dUV00 / 9.0);
            cp[2, 1] = new ControlPoint(_p10 - _dU10 / 3.0 + _dV10 / 3.0 + _dUV10 / 9.0);
            cp[1, 2] = new ControlPoint(_p01 + _dU01 / 3.0 - _dV01 / 3.0 + _dUV01 / 9.0);
            cp[2, 2] = new ControlPoint(_p11 - _dU11 / 3.0 - _dV11 / 3.0 + _dUV11 / 9.0);

            var knots = new List<double> { 0, 0, 0, 0, 1, 1, 1, 1 };
            var surface = new NurbsSurface(3, 3, knots, knots, cp);
            surface.DomainU = DomainU;
            surface.DomainV = DomainV;
            return surface;
        }

        public override GeometryBase Duplicate()
        {
            return new HermiteSurface(
                _p00, _p10, _p01, _p11,
                _dU00, _dU10, _dU01, _dU11,
                _dV00, _dV10, _dV01, _dV11,
                _dUV00, _dUV10, _dUV01, _dUV11)
            { DomainU = DomainU, DomainV = DomainV };
        }

        public override bool Transform(Transform xform)
        {
            var p00 = _p00; p00.Transform(xform);
            var p10 = _p10; p10.Transform(xform);
            var p01 = _p01; p01.Transform(xform);
            var p11 = _p11; p11.Transform(xform);
            return true;
        }

        public override BoundingBox GetBoundingBox(bool accurate)
        {
            const int samples = 16;
            var points = new List<Point3d>();
            for (int i = 0; i <= samples; i++)
                for (int j = 0; j <= samples; j++)
                    points.Add(PointAt((double)i / samples, (double)j / samples));
            return new BoundingBox(points.ToArray().AsSpan());
        }
    }
}
