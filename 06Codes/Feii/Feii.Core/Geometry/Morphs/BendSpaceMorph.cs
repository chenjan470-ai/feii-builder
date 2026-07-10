namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 弯曲变形
    /// 对标 Rhino.Geometry.Morphs.BendSpaceMorph
    /// 沿弯曲线将空间中的点弯曲指定角度
    /// </summary>
    public class BendSpaceMorph : SpaceMorph
    {
        private Line _bendLine;
        private double _bendAngle;
        private bool _symmetric;

        /// <summary>弯曲线</summary>
        public Line BendLine { get => _bendLine; set => _bendLine = value; }

        /// <summary>弯曲角度（弧度）</summary>
        public double BendAngle { get => _bendAngle; set => _bendAngle = value; }

        /// <summary>是否对称弯曲</summary>
        public bool Symmetric { get => _symmetric; set => _symmetric = value; }

        public BendSpaceMorph(Line bendLine, double bendAngle)
        {
            _bendLine = bendLine;
            _bendAngle = bendAngle;
            _symmetric = false;
        }

        public BendSpaceMorph(Line bendLine, double bendAngle, bool symmetric)
        {
            _bendLine = bendLine;
            _bendAngle = bendAngle;
            _symmetric = symmetric;
        }

        /// <summary>
        /// 弯曲变形一个点
        /// 将点沿弯曲线方向弯曲指定角度
        /// 弯曲半径 = 弯曲线长度 / 弯曲角度
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (!_bendLine.IsValid || Math.Abs(_bendAngle) < 1e-10)
                return point;

            Vector3d lineDir = _bendLine.Direction;
            double lineLength = lineDir.Length;
            if (lineLength < 1e-10)
                return point;

            lineDir.Unitize();

            Vector3d toPoint = point - _bendLine.From;
            double projLength = Vector3d.DotProduct(toPoint, lineDir);
            Vector3d perpComponent = toPoint - lineDir * projLength;

            double t = projLength / lineLength;
            t = Math.Clamp(t, 0.0, 1.0);

            double bendRadius = lineLength / _bendAngle;

            double angle = t * _bendAngle;
            double cosA = Math.Cos(angle);
            double sinA = Math.Sin(angle);

            double radialDist = perpComponent.Length;
            Vector3d perpDir = perpComponent;
            if (perpDir.Length > 1e-10)
                perpDir.Unitize();
            else
                perpDir = Vector3d.Zero;

            Vector3d binormal = Vector3d.CrossProduct(lineDir, perpDir);
            if (binormal.Length < 1e-10)
                return point;
            binormal.Unitize();

            double newRadialDist = bendRadius + radialDist;

            Point3d center = _bendLine.From + lineDir * bendRadius * sinA + binormal * (bendRadius - bendRadius * cosA);

            Point3d result = center + perpDir * (newRadialDist * cosA) + binormal * (newRadialDist * sinA);

            return result;
        }
    }
}
