namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 直线曲线
    /// 对标 Rhino.Geometry.LineCurve
    /// </summary>
    public class LineCurve : Curve
    {
        private Line _line;

        public override CurveType CurveType => CurveType.LineCurve;
        public override double Length => _line.Length;
        public override bool IsClosed => false;

        /// <summary>直线对象</summary>
        public Line Line { get => _line; set => _line = value; }

        /// <summary>方向向量</summary>
        public Vector3d Direction => _line.Direction;

        public LineCurve(Line line) { _line = line; Domain = new Interval(0.0, _line.Length); }
        public LineCurve(Point3d from, Point3d to) : this(new Line(from, to)) { }

        public override Point3d PointAt(double t)
        {
            double param = Domain.T0 == Domain.T1 ? 0.0 : (t - Domain.T0) / (Domain.T1 - Domain.T0);
            return _line.PointAt(param);
        }

        public override Vector3d DerivativeAt(double t) => _line.Direction;

        /// <summary>
        /// 计算直线曲线在参数t处的各阶导数
        /// </summary>
        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            var result = new Vector3d[derivativeCount + 1];
            var pt = PointAt(t);
            result[0] = new Vector3d(pt.X, pt.Y, pt.Z);
            result[1] = _line.Direction;
            for (int i = 2; i <= derivativeCount; i++) result[i] = Vector3d.Zero;
            return result;
        }

        public override Vector3d TangentAt(double t)
        {
            var dir = _line.Direction;
            dir.Unitize();
            return dir;
        }

        public override bool Transform(Transform xform) { _line.Transform(xform); return true; }

        public override NurbsCurve ToNurbsCurve() => NurbsCurve.CreateFromLine(_line);

        public override GeometryBase Duplicate() => new LineCurve(_line);

        /// <summary>
        /// 直线不是圆弧
        /// </summary>
        public override bool IsArc(double tolerance = 1e-6) => false;

        /// <summary>
        /// 直线不是圆
        /// </summary>
        public override bool IsCircle(double tolerance = 1e-6) => false;

        /// <summary>
        /// 直线不是椭圆
        /// </summary>
        public override bool IsEllipse(double tolerance = 1e-6) => false;

        /// <summary>
        /// 直线解析弧长：O(1)公式
        /// Length = |EndPoint - StartPoint| * normalizedLength
        /// </summary>
        protected override double ComputeAnalyticalArcLength(double t0, double t1)
        {
            // 直线长度 = 参数差 × 参数域长度对应的物理长度
            double paramRange = Domain.T1 - Domain.T0;
            if (Math.Abs(paramRange) < GeometryMath.Epsilon)
                return 0.0;

            double normalizedRange = (t1 - t0) / paramRange;
            return Math.Abs(normalizedRange) * Length;
        }
    }
}
