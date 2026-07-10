using Feii.Core.Geometry.Curves;
using Feii.Shared.Errors;

namespace Feii.Core.Geometry.Surfaces
{
    /// <summary>
    /// 可展曲面
    /// 对标 Rhino.Geometry.DevelopableSrf
    /// 可展曲面是高斯曲率处处为零的曲面，可以在不拉伸的情况下展平为平面
    /// 包括柱面、锥面和切线面三种基本类型
    /// </summary>
    public class DevelopableSrf : Surface
    {
        private readonly Curve _rail0;
        private readonly Curve _rail1;
        private readonly DevelopableSrfType _srfType;

        public override ObjectType ObjectType => ObjectType.Surface;
        public override int DegreeU => Math.Max(_rail0.Degree, _rail1.Degree);
        public override int DegreeV => 1;
        public override bool IsClosedU => _rail0.IsClosed && _rail1.IsClosed;
        public override bool IsClosedV => false;
        public override bool IsPeriodicU => _rail0.IsPeriodic && _rail1.IsPeriodic;
        public override bool IsPeriodicV => false;
        public override SurfaceType SurfaceType => SurfaceType.Developable;

        /// <summary>第一条导轨曲线</summary>
        public Curve Rail0 => _rail0;

        /// <summary>第二条导轨曲线</summary>
        public Curve Rail1 => _rail1;

        /// <summary>可展曲面类型</summary>
        public DevelopableSrfType DevelopableType => _srfType;

        /// <summary>
        /// 从两条导轨曲线构造可展曲面
        /// </summary>
        /// <param name="rail0">第一条导轨曲线</param>
        /// <param name="rail1">第二条导轨曲线</param>
        /// <param name="srfType">可展曲面类型</param>
        public DevelopableSrf(Curve rail0, Curve rail1, DevelopableSrfType srfType = DevelopableSrfType.General)
        {
            ArgumentNullException.ThrowIfNull(rail0);
            ArgumentNullException.ThrowIfNull(rail1);
            _rail0 = rail0;
            _rail1 = rail1;
            _srfType = srfType;
            DomainU = rail0.Domain;
            DomainV = new Interval(0.0, 1.0);
        }

        /// <summary>
        /// 计算曲面在参数(u,v)处的点
        /// v=0时在rail0上，v=1时在rail1上，中间为线性插值
        /// </summary>
        public override Point3d PointAt(double u, double v)
        {
            Point3d p0 = _rail0.PointAt(u);
            Point3d p1 = _rail1.PointAt(u);
            return p0 + (p1 - p0) * v;
        }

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
            if (derivativeOrderU == 0 && derivativeOrderV == 0)
            {
                return new Vector3d(PointAt(u, v));
            }

            if (derivativeOrderV == 0)
            {
                Vector3d dU0 = _rail0.DerivativeAt(u);
                Vector3d dU1 = _rail1.DerivativeAt(u);
                return dU0 + (dU1 - dU0) * v;
            }

            if (derivativeOrderU == 0 && derivativeOrderV == 1)
            {
                Point3d p0 = _rail0.PointAt(u);
                Point3d p1 = _rail1.PointAt(u);
                return p1 - p0;
            }

            if (derivativeOrderU == 1 && derivativeOrderV == 1)
            {
                Vector3d dU0 = _rail0.DerivativeAt(u);
                Vector3d dU1 = _rail1.DerivativeAt(u);
                return dU1 - dU0;
            }

            return Vector3d.Zero;
        }

        public override double Area
        {
            get
            {
                const int n = 50;
                double area = 0;
                double du = DomainU.Length / n;
                double dv = 1.0 / n;
                for (int i = 0; i < n; i++)
                {
                    for (int j = 0; j < n; j++)
                    {
                        double u = DomainU.T0 + (i + 0.5) * du;
                        double v = (j + 0.5) * dv;
                        var su = DerivativeAt(u, v, 1, 0);
                        var sv = DerivativeAt(u, v, 0, 1);
                        area += Vector3d.CrossProduct(su, sv).Length * du * dv;
                    }
                }
                return area;
            }
        }

        /// <summary>
        /// 计算高斯曲率（可展曲面恒为零）
        /// </summary>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <returns>高斯曲率（恒为零）</returns>
        public override double GaussianCurvatureAt(double u, double v) => 0.0;

        /// <summary>
        /// 计算平均曲率
        /// </summary>
        /// <param name="u">U参数</param>
        /// <param name="v">V参数</param>
        /// <returns>平均曲率</returns>
        public override double MeanCurvatureAt(double u, double v)
        {
            var su = DerivativeAt(u, v, 1, 0);
            var sv = DerivativeAt(u, v, 0, 1);
            var suu = DerivativeAt(u, v, 2, 0);
            var svv = DerivativeAt(u, v, 0, 2);

            var n = Vector3d.CrossProduct(su, sv);
            double nLen = n.Length;
            if (nLen < 1e-15) return 0;

            double E = Vector3d.DotProduct(su, su);
            double G = Vector3d.DotProduct(sv, sv);
            double L = Vector3d.DotProduct(suu, n) / nLen;
            double N = Vector3d.DotProduct(svv, n) / nLen;

            double denom = E * G;
            if (Math.Abs(denom) < 1e-15) return 0;
            return (L * G + N * E) / (2.0 * denom);
        }

        /// <summary>
        /// 验证曲面是否为可展曲面（高斯曲率处处为零）
        /// </summary>
        /// <param name="sampleCount">采样点数</param>
        /// <param name="tolerance">容差</param>
        /// <returns>是否为可展曲面</returns>
        public bool ValidateDevelopable(int sampleCount = 50, double tolerance = 1e-6)
        {
            for (int i = 0; i <= sampleCount; i++)
            {
                double u = DomainU.ParameterAt((double)i / sampleCount);
                for (int j = 0; j <= sampleCount; j++)
                {
                    double v = (double)j / sampleCount;
                    var su = DerivativeAt(u, v, 1, 0);
                    var sv = DerivativeAt(u, v, 0, 1);
                    var suu = DerivativeAt(u, v, 2, 0);
                    var svv = DerivativeAt(u, v, 0, 2);
                    var suv = DerivativeAt(u, v, 1, 1);

                    var n = Vector3d.CrossProduct(su, sv);
                    double nLen = n.Length;
                    if (nLen < 1e-15) continue;

                    double L = Vector3d.DotProduct(suu, n) / nLen;
                    double M = Vector3d.DotProduct(suv, n) / nLen;
                    double N = Vector3d.DotProduct(svv, n) / nLen;

                    double K = (L * N - M * M) / (Vector3d.DotProduct(su, su) * Vector3d.DotProduct(sv, sv));
                    if (Math.Abs(K) > tolerance)
                        return false;
                }
            }
            return true;
        }

        /// <summary>
        /// 将可展曲面展平为平面
        /// </summary>
        /// <param name="sampleCount">采样密度</param>
        /// <returns>展平后的2D点阵列和对应的3D点阵列</returns>
        public (Point2d[] FlatPoints, Point3d[] SourcePoints) Unroll(int sampleCount = 100)
        {
            var sourcePoints = new List<Point3d>();
            var flatPoints = new List<Point2d>();

            double totalLength = 0;
            Point2d currentFlat = new Point2d(0, 0);
            double prevAngle = 0;

            for (int i = 0; i <= sampleCount; i++)
            {
                double u = DomainU.ParameterAt((double)i / sampleCount);
                Point3d p0 = _rail0.PointAt(u);
                Point3d p1 = _rail1.PointAt(u);

                sourcePoints.Add(p0);
                sourcePoints.Add(p1);

                if (i == 0)
                {
                    flatPoints.Add(new Point2d(0, 0));
                    flatPoints.Add(new Point2d(0, p0.DistanceTo(p1)));
                }
                else
                {
                    double uPrev = DomainU.ParameterAt((double)(i - 1) / sampleCount);
                    Point3d p0Prev = _rail0.PointAt(uPrev);
                    double segLen = p0Prev.DistanceTo(p0);
                    totalLength += segLen;

                    Vector3d dir = p1 - p0;
                    Vector3d dirPrev = _rail1.PointAt(uPrev) - p0Prev;
                    double angle = Math.Atan2(dir.Y, dir.X);
                    double angleDiff = angle - prevAngle;

                    double railLen = p0.DistanceTo(p1);
                    double cosA = Math.Cos(angleDiff);
                    double sinA = Math.Sin(angleDiff);

                    flatPoints.Add(new Point2d(currentFlat.X + segLen * cosA, currentFlat.Y + segLen * sinA));
                    flatPoints.Add(new Point2d(currentFlat.X + segLen * cosA - railLen * sinA, currentFlat.Y + segLen * sinA + railLen * cosA));
                }

                currentFlat = flatPoints[^2];
                Vector3d dirCur = p1 - p0;
                prevAngle = Math.Atan2(dirCur.Y, dirCur.X);
            }

            return (flatPoints.ToArray(), sourcePoints.ToArray());
        }

        public override NurbsSurface ToNurbsSurface()
        {
            const int sampleCount = 50;
            var rail0Pts = new List<Point3d>();
            var rail1Pts = new List<Point3d>();
            for (int i = 0; i <= sampleCount; i++)
            {
                double u = DomainU.ParameterAt((double)i / sampleCount);
                rail0Pts.Add(_rail0.PointAt(u));
                rail1Pts.Add(_rail1.PointAt(u));
            }

            var cp = new ControlPoint[sampleCount + 1, 2];
            var knotsU = new List<double>(new double[sampleCount + 1 + sampleCount + 1]);
            for (int i = 0; i <= sampleCount; i++)
            {
                cp[i, 0] = new ControlPoint(rail0Pts[i]);
                cp[i, 1] = new ControlPoint(rail1Pts[i]);
                knotsU[i] = DomainU.ParameterAt((double)i / sampleCount);
                knotsU[i + sampleCount + 1] = DomainU.ParameterAt((double)i / sampleCount);
            }

            var knotsV = new List<double> { 0, 0, 1, 1 };
            var surface = new NurbsSurface(sampleCount, 1, knotsU, knotsV, cp);
            surface.DomainU = DomainU;
            surface.DomainV = new Interval(0.0, 1.0);
            return surface;
        }

        public override GeometryBase Duplicate()
        {
            return new DevelopableSrf((Curve)_rail0.Duplicate(), (Curve)_rail1.Duplicate(), _srfType)
            { DomainU = DomainU, DomainV = DomainV };
        }

        public override bool Transform(Transform xform)
        {
            _rail0.Transform(xform);
            _rail1.Transform(xform);
            return true;
        }
    }

    /// <summary>
    /// 可展曲面类型
    /// </summary>
    public enum DevelopableSrfType
    {
        /// <summary>通用可展曲面</summary>
        General = 0,
        /// <summary>柱面</summary>
        Cylinder = 1,
        /// <summary>锥面</summary>
        Cone = 2,
        /// <summary>切线面</summary>
        Tangent = 3
    }
}
