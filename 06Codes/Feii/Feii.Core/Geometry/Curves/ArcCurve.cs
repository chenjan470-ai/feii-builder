namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 圆弧曲线
    /// 对标 Rhino.Geometry.ArcCurve
    /// </summary>
    public class ArcCurve : Curve
    {
        private Arc _arc;

        public override CurveType CurveType => CurveType.ArcCurve;
        public override double Length => _arc.Length;
        public override bool IsClosed => _arc.IsCircle;

        /// <summary>圆弧对象</summary>
        public Arc Arc { get => _arc; set => _arc = value; }

        /// <summary>是否为完整圆</summary>
        public bool IsCompleteCircle => _arc.IsCircle;

        /// <summary>圆弧半径</summary>
        public double Radius => _arc.Radius;

        /// <summary>角度域</summary>
        public Interval AngleDomain => _arc.AngleDomain;

        /// <summary>圆心</summary>
        public Point3d Center => _arc.Center;

        /// <summary>法向量</summary>
        public Vector3d Normal => _arc.Plane.ZAxis;

        public ArcCurve(Arc arc) { _arc = arc; Domain = _arc.AngleDomain; }
        public ArcCurve(Circle circle) { _arc = new Arc(circle.Plane, circle.Radius, GeometryMath.TwoPI); Domain = _arc.AngleDomain; }

        public override Point3d PointAt(double t) => _arc.PointAt(t);
        public override Vector3d DerivativeAt(double t) => _arc.TangentAt(t) * _arc.Radius;

        /// <summary>
        /// 计算圆弧曲线在参数t处的各阶导数
        /// </summary>
        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            var result = new Vector3d[derivativeCount + 1];
            var pt = PointAt(t);
            result[0] = new Vector3d(pt.X, pt.Y, pt.Z);
            result[1] = DerivativeAt(t);
            if (derivativeCount >= 2)
            {
                Vector3d tangent = _arc.TangentAt(t);
                Vector3d d2 = -(_arc.Radius > 0 ? 1.0 / _arc.Radius : 0.0) * _arc.Radius * tangent;
                result[2] = d2;
            }
            for (int i = 3; i <= derivativeCount; i++) result[i] = Vector3d.Zero;
            return result;
        }

        public override Vector3d TangentAt(double t) => _arc.TangentAt(t);

        public override bool Transform(Transform xform) { var plane = _arc.Plane; plane.Transform(xform); _arc = new Arc(plane, _arc.Radius, _arc.AngleDomain); return true; }

        public override NurbsCurve ToNurbsCurve() => NurbsCurve.CreateFromArc(_arc);

        public override GeometryBase Duplicate() => new ArcCurve(_arc);

        /// <summary>
        /// 判断是否为圆弧
        /// </summary>
        public override bool IsArc(double tolerance = 1e-6) => _arc.IsValid;

        /// <summary>
        /// 判断是否为完整圆
        /// </summary>
        public override bool IsCircle(double tolerance = 1e-6) => _arc.IsCircle;

        /// <summary>
        /// 判断是否为椭圆（圆弧不是椭圆，除非是完整圆）
        /// </summary>
        public override bool IsEllipse(double tolerance = 1e-6) => false;

        /// <summary>
        /// 圆弧解析弧长：O(1)公式
        /// Length = Radius × SweepAngle
        /// </summary>
        protected override double ComputeAnalyticalArcLength(double t0, double t1)
        {
            double paramRange = Domain.T1 - Domain.T0;
            if (Math.Abs(paramRange) < GeometryMath.Epsilon)
                return 0.0;

            double normalizedRange = (t1 - t0) / paramRange;
            double sweepAngle = Arc.AngleDomain.Length;
            return Math.Abs(normalizedRange) * Arc.Radius * Math.Abs(sweepAngle);
        }
    }
}
