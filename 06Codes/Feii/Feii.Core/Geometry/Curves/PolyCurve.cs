namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 组合曲线
    /// 对标 Rhino.Geometry.PolyCurve
    /// 由多条曲线段拼接而成
    /// </summary>
    public class PolyCurve : Curve
    {
        private readonly List<Curve> _segments = [];

        public override CurveType CurveType => CurveType.PolyCurve;
        public override bool IsClosed => _segments.Count > 0 && _segments[0].PointAtStart.DistanceTo(_segments[^1].PointAtEnd) < 1e-10;
        public int SegmentCount => _segments.Count;
        public IReadOnlyList<Curve> Segments => _segments;

        public override double Length => _segments.Sum(s => s.Length);

        public PolyCurve() { }

        /// <summary>
        /// 追加曲线段
        /// </summary>
        /// <param name="curve">要追加的曲线</param>
        public void Append(Curve curve)
        {
            _segments.Add(curve);
            UpdateDomain();
        }

        /// <summary>
        /// 获取指定索引的曲线段
        /// </summary>
        /// <param name="index">段索引</param>
        /// <returns>曲线段</returns>
        public Curve Segment(int index) => index >= 0 && index < _segments.Count ? _segments[index] : throw new ArgumentOutOfRangeException(nameof(index));

        /// <summary>
        /// 移除指定索引的曲线段
        /// </summary>
        /// <param name="index">段索引</param>
        /// <returns>是否成功</returns>
        public bool RemoveSegment(int index)
        {
            if (index < 0 || index >= _segments.Count) return false;
            _segments.RemoveAt(index);
            UpdateDomain();
            return true;
        }

        /// <summary>
        /// 尝试获取圆弧
        /// </summary>
        public override bool TryGetArc(out Arc arc) { arc = default; return false; }

        /// <summary>
        /// 尝试获取直线
        /// </summary>
        public override bool TryGetLine(out Line line) { line = default; return false; }

        /// <summary>
        /// 尝试获取折线
        /// </summary>
        public override bool TryGetPolyline(out Polyline polyline) { polyline = default!; return false; }

        /// <summary>
        /// 将全局参数映射到段索引和段内局部参数
        /// </summary>
        /// <param name="t">全局参数</param>
        /// <param name="segmentIndex">输出段索引</param>
        /// <param name="segmentT">输出段内局部参数</param>
        /// <returns>是否成功映射</returns>
        public bool SegmentParameter(double t, out int segmentIndex, out double segmentT)
        {
            segmentIndex = -1;
            segmentT = 0.0;

            if (_segments.Count == 0)
                return false;

            double remaining = t;
            for (int i = 0; i < _segments.Count; i++)
            {
                double segLen = _segments[i].Length;
                if (remaining <= segLen || i == _segments.Count - 1)
                {
                    segmentIndex = i;
                    double normalizedParam = segLen > GeometryMath.Epsilon ? remaining / segLen : 0.0;
                    normalizedParam = Math.Clamp(normalizedParam, 0.0, 1.0);
                    segmentT = _segments[i].Domain.ParameterAt(normalizedParam);
                    return true;
                }
                remaining -= segLen;
            }

            segmentIndex = _segments.Count - 1;
            segmentT = _segments[^1].Domain.T1;
            return true;
        }

        private void UpdateDomain()
        {
            if (_segments.Count == 0) { Domain = new Interval(0, 0); return; }
            double totalLength = _segments.Sum(s => s.Length);
            Domain = new Interval(0, totalLength);
        }

        public override Point3d PointAt(double t)
        {
            double remaining = t;
            foreach (var seg in _segments)
            {
                if (remaining <= seg.Length) return seg.PointAt(seg.Domain.ParameterAt(remaining / seg.Length));
                remaining -= seg.Length;
            }
            return _segments.Count > 0 ? _segments[^1].PointAtEnd : Point3d.Unset;
        }

        public override Vector3d DerivativeAt(double t)
        {
            (Curve? segment, double localT) = FindSegmentAndLocalParameter(t);
            return segment?.DerivativeAt(localT) ?? Vector3d.Zero;
        }

        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            (Curve? segment, double localT) = FindSegmentAndLocalParameter(t);
            return segment?.DerivativesAt(localT, derivativeCount) ?? new Vector3d[derivativeCount + 1];
        }

        /// <summary>
        /// 应用变换矩阵
        /// 创建变换后的副本，避免修改原始曲线段
        /// </summary>
        /// <param name="xform">4×4变换矩阵</param>
        /// <returns>是否成功</returns>
        public override bool Transform(Transform xform)
        {
            // 创建变换后的副本，避免修改原始曲线段
            var transformedSegments = new List<Curve>(_segments.Count);
            foreach (var seg in _segments)
            {
                var copy = seg.Duplicate() as Curve;
                if (copy != null)
                {
                    copy.Transform(xform);
                    transformedSegments.Add(copy);
                }
            }
            // 替换内部段列表
            _segments.Clear();
            _segments.AddRange(transformedSegments);
            return true;
        }

        public override NurbsCurve ToNurbsCurve()
        {
            if (_segments.Count == 0)
                throw new InvalidOperationException("无法将空PolyCurve转换为NurbsCurve");

            if (_segments.Count == 1)
                return _segments[0].ToNurbsCurve();

            var nurbsCurves = new List<NurbsCurve>();
            foreach (var segment in _segments)
            {
                var nurbs = segment.ToNurbsCurve();
                if (nurbs != null)
                    nurbsCurves.Add(nurbs);
            }

            if (nurbsCurves.Count == 0)
                throw new InvalidOperationException("无法将任何段转换为NurbsCurve");

            if (nurbsCurves.Count == 1)
                return nurbsCurves[0];

            return JoinNurbsCurves(nurbsCurves);
        }

        private (Curve? segment, double localT) FindSegmentAndLocalParameter(double t)
        {
            double remaining = t;
            foreach (var seg in _segments)
            {
                if (remaining <= seg.Length)
                {
                    double normalizedParam = remaining / seg.Length;
                    double localT = seg.Domain.ParameterAt(normalizedParam);
                    return (seg, localT);
                }
                remaining -= seg.Length;
            }

            if (_segments.Count > 0)
            {
                var lastSeg = _segments[^1];
                return (lastSeg, lastSeg.Domain.T1);
            }

            return (null, 0.0);
        }

        private static NurbsCurve JoinNurbsCurves(List<NurbsCurve> curves)
        {
            int maxDegree = curves.Max(c => c.Degree);

            var controlPoints = new List<ControlPoint>();
            var knots = new List<double>();

            double knotOffset = 0.0;

            for (int i = 0; i < curves.Count; i++)
            {
                var curve = curves[i];

                if (i == 0)
                {
                    for (int j = 0; j < curve.ControlPointCount; j++)
                        controlPoints.Add(curve.ControlPoints[j]);

                    for (int j = 0; j < curve.KnotCount; j++)
                        knots.Add(curve.Knots[j] + knotOffset);
                }
                else
                {
                    for (int j = 1; j < curve.ControlPointCount; j++)
                        controlPoints.Add(curve.ControlPoints[j]);

                    for (int j = curve.Degree + 1; j < curve.KnotCount; j++)
                        knots.Add(curve.Knots[j] + knotOffset);
                }

                if (i < curves.Count - 1)
                    knotOffset = knots[^1];
            }

            return new NurbsCurve(maxDegree, knots, controlPoints);
        }

        public override GeometryBase Duplicate()
        {
            var pc = new PolyCurve();
            foreach (var seg in _segments) pc.Append((Curve)seg.Duplicate());
            return pc;
        }
    }
}
