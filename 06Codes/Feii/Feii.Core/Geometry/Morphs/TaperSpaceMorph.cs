namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 锥形变形
    /// 对标 Rhino.Geometry.Morphs.TaperSpaceMorph
    /// 沿锥形轴将空间中的点缩放，缩放因子沿轴线方向线性变化
    /// </summary>
    public class TaperSpaceMorph : SpaceMorph
    {
        private Line _taperLine;
        private double _startRadius;
        private double _endRadius;
        private bool _symmetric;

        /// <summary>锥形轴</summary>
        public Line TaperLine { get => _taperLine; set => _taperLine = value; }

        /// <summary>起始半径</summary>
        public double StartRadius { get => _startRadius; set => _startRadius = value; }

        /// <summary>结束半径</summary>
        public double EndRadius { get => _endRadius; set => _endRadius = value; }

        /// <summary>是否对称</summary>
        public bool Symmetric { get => _symmetric; set => _symmetric = value; }

        public TaperSpaceMorph(Line taperLine, double startRadius, double endRadius)
        {
            _taperLine = taperLine;
            _startRadius = startRadius;
            _endRadius = endRadius;
            _symmetric = false;
        }

        public TaperSpaceMorph(Line taperLine, double startRadius, double endRadius, bool symmetric)
        {
            _taperLine = taperLine;
            _startRadius = startRadius;
            _endRadius = endRadius;
            _symmetric = symmetric;
        }

        /// <summary>
        /// 锥形变形一个点
        /// 将点沿锥形轴方向缩放，缩放因子从起始半径到结束半径线性插值
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (!_taperLine.IsValid)
                return point;

            if (Math.Abs(_startRadius - _endRadius) < 1e-10)
                return point;

            Vector3d lineDir = _taperLine.Direction;
            double lineLength = lineDir.Length;
            if (lineLength < 1e-10)
                return point;

            lineDir.Unitize();

            Vector3d toPoint = point - _taperLine.From;
            double projLength = Vector3d.DotProduct(toPoint, lineDir);
            Vector3d perpComponent = toPoint - lineDir * projLength;

            double t = projLength / lineLength;
            t = Math.Clamp(t, 0.0, 1.0);

            double scaleFactor;
            if (Math.Abs(_startRadius) < 1e-10)
                scaleFactor = _endRadius;
            else
                scaleFactor = _startRadius + t * (_endRadius - _startRadius);

            double scaleRatio = scaleFactor / _startRadius;

            Point3d closestOnLine = _taperLine.From + lineDir * projLength;
            Vector3d scaledPerp = perpComponent * scaleRatio;

            return closestOnLine + scaledPerp;
        }
    }
}
