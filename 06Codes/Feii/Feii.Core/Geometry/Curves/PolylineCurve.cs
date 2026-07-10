namespace Feii.Core.Geometry.Curves
{
    /// <summary>
    /// 折线曲线
    /// 对标 Rhino.Geometry.PolylineCurve
    /// 折线曲线本质上是1次NURBS曲线的特殊形式
    /// 参数域为[0, n-1]，其中n为顶点数，整数参数对应顶点位置
    /// </summary>
    public class PolylineCurve : Curve
    {
        private Polyline _polyline;

        /// <summary>曲线类型</summary>
        public override CurveType CurveType => CurveType.PolylineCurve;

        /// <summary>曲线长度</summary>
        public override double Length => _polyline.Length;

        /// <summary>是否闭合</summary>
        public override bool IsClosed => _polyline.IsClosed;

        /// <summary>曲线度数（折线恒为1）</summary>
        public override int Degree => 1;

        /// <summary>内部折线对象</summary>
        public Polyline Polyline => _polyline;

        /// <summary>顶点数量</summary>
        public int PointCount => _polyline.Count;

        /// <summary>
        /// 从折线对象构造折线曲线
        /// </summary>
        /// <param name="polyline">折线对象</param>
        public PolylineCurve(Polyline polyline)
        {
            ArgumentNullException.ThrowIfNull(polyline);
            _polyline = polyline;
            Domain = new Interval(0.0, Math.Max(0, polyline.Count - 1));
        }

        /// <summary>
        /// 从点集构造折线曲线
        /// </summary>
        /// <param name="points">点集</param>
        public PolylineCurve(IEnumerable<Point3d> points)
        {
            ArgumentNullException.ThrowIfNull(points);
            _polyline = new Polyline(points);
            Domain = new Interval(0.0, Math.Max(0, _polyline.Count - 1));
        }

        /// <summary>
        /// 在参数t处求点
        /// 参数t为浮点段索引，整数对应顶点位置
        /// </summary>
        public override Point3d PointAt(double t) => _polyline.PointAt(t);

        /// <summary>
        /// 在参数t处求一阶导数（单位切线向量）
        /// 折线曲线的导数在各段内为常向量
        /// </summary>
        public override Vector3d DerivativeAt(double t)
        {
            if (_polyline.Count < 2) return Vector3d.Zero;

            int seg = Math.Clamp((int)Math.Floor(t), 0, _polyline.Count - 2);
            var dir = _polyline[seg + 1] - _polyline[seg];
            double segLen = dir.Length;
            if (segLen < GeometryMath.Epsilon)
                return Vector3d.Zero;

            // 导数 = 方向/参数域长度，折线每段参数域长度为1
            return dir / 1.0;
        }

        /// <summary>
        /// 在参数t处求n阶导数
        /// 折线曲线的二阶及以上导数为零
        /// </summary>
        public override Vector3d[] DerivativesAt(double t, int derivativeCount)
        {
            var result = new Vector3d[derivativeCount + 1];
            result[0] = new Vector3d(PointAt(t));
            if (derivativeCount >= 1)
                result[1] = DerivativeAt(t);
            // 二阶及以上导数为零
            for (int i = 2; i <= derivativeCount; i++)
                result[i] = Vector3d.Zero;
            return result;
        }

        /// <summary>
        /// 在参数t处求切线
        /// </summary>
        public override Vector3d TangentAt(double t)
        {
            return _polyline.TangentAt(t);
        }

        /// <summary>
        /// 分割折线曲线
        /// 在参数t处将折线分割为两段
        /// </summary>
        /// <param name="t">分割参数</param>
        /// <returns>分割后的两段折线曲线，失败返回null</returns>
        public new PolylineCurve[]? Split(double t)
        {
            if (t <= Domain.T0 || t >= Domain.T1)
                return null;

            Point3d splitPoint = PointAt(t);

            // 左段：从起点到分割点
            var leftPoints = new List<Point3d>();
            int seg = (int)Math.Floor(t);
            for (int i = 0; i <= seg && i < _polyline.Count; i++)
                leftPoints.Add(_polyline[i]);
            leftPoints.Add(splitPoint);

            // 右段：从分割点到终点
            var rightPoints = new List<Point3d> { splitPoint };
            for (int i = seg + 1; i < _polyline.Count; i++)
                rightPoints.Add(_polyline[i]);

            if (leftPoints.Count < 2 || rightPoints.Count < 2)
                return null;

            return new[] { new PolylineCurve(leftPoints), new PolylineCurve(rightPoints) };
        }

        /// <summary>
        /// 变换曲线
        /// </summary>
        public override bool Transform(Transform xform)
        {
            for (int i = 0; i < _polyline.Count; i++)
            {
                var p = _polyline[i];
                p.Transform(xform);
                _polyline[i] = p;
            }
            return true;
        }

        /// <summary>
        /// 将折线曲线转换为1次NURBS曲线
        /// 参考GShark的PolyLine.ToNurbs()实现
        /// 折线的每个顶点成为NURBS曲线的控制点，权重均为1.0
        /// 节点向量按弧长参数化归一化到[0,1]区间
        /// </summary>
        /// <returns>与折线等价的1次NURBS曲线</returns>
        public override NurbsCurve ToNurbsCurve()
        {
            if (_polyline.Count < 2)
                throw new InvalidOperationException("折线曲线至少需要2个顶点才能转换为NURBS曲线");

            int n = _polyline.Count;
            int degree = 1;

            // 计算累积弧长用于弧长参数化
            double lengthSum = 0.0;
            var cumulativeLengths = new double[n];
            cumulativeLengths[0] = 0.0;

            for (int i = 1; i < n; i++)
            {
                lengthSum += _polyline[i].DistanceTo(_polyline[i - 1]);
                cumulativeLengths[i] = lengthSum;
            }

            double totalLength = lengthSum;
            if (totalLength < GeometryMath.Epsilon)
                totalLength = 1.0;

            // 构建弧长参数化的节点向量
            var knots = new List<double> { 0.0, 0.0 };
            for (int i = 1; i < n - 1; i++)
                knots.Add(cumulativeLengths[i] / totalLength);
            knots.Add(1.0);
            knots.Add(1.0);

            // 控制点
            var controlPoints = new List<ControlPoint>();
            for (int i = 0; i < n; i++)
                controlPoints.Add(new ControlPoint(_polyline[i], 1.0));

            return new NurbsCurve(degree, knots, controlPoints);
        }

        /// <summary>
        /// 深拷贝
        /// </summary>
        public override GeometryBase Duplicate() => new PolylineCurve(new Polyline(_polyline));
    }
}
