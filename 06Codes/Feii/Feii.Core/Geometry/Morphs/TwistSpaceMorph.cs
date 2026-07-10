namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 扭转变形
    /// 对标 Rhino.Geometry.Morphs.TwistSpaceMorph
    /// 沿扭转轴将空间中的点旋转指定角度
    /// 旋转角度沿轴线方向线性分布
    /// </summary>
    public class TwistSpaceMorph : SpaceMorph
    {
        private Line _twistLine;
        private double _twistAngle;
        private double _startParam;
        private double _endParam;

        /// <summary>扭转轴</summary>
        public Line TwistLine { get => _twistLine; set => _twistLine = value; }

        /// <summary>扭转角度（弧度）</summary>
        public double TwistAngle { get => _twistAngle; set => _twistAngle = value; }

        public TwistSpaceMorph(Line twistLine, double twistAngle)
        {
            _twistLine = twistLine;
            _twistAngle = twistAngle;
            _startParam = 0.0;
            _endParam = 1.0;
        }

        public TwistSpaceMorph(Line twistLine, double twistAngle, double startParam, double endParam)
        {
            _twistLine = twistLine;
            _twistAngle = twistAngle;
            _startParam = startParam;
            _endParam = endParam;
        }

        /// <summary>
        /// 扭转变形一个点
        /// 将点绕扭转轴旋转，旋转角度与点在轴上的投影位置成正比
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (!_twistLine.IsValid || Math.Abs(_twistAngle) < 1e-10)
                return point;

            Vector3d lineDir = _twistLine.Direction;
            double lineLength = lineDir.Length;
            if (lineLength < 1e-10)
                return point;

            lineDir.Unitize();

            Vector3d toPoint = point - _twistLine.From;
            double projLength = Vector3d.DotProduct(toPoint, lineDir);

            double t = projLength / lineLength;
            t = Math.Clamp(t, 0.0, 1.0);

            if (_startParam != _endParam)
            {
                double range = _endParam - _startParam;
                if (Math.Abs(range) > 1e-10)
                {
                    double localT = (t - _startParam) / range;
                    localT = Math.Clamp(localT, 0.0, 1.0);
                    t = localT;
                }
            }

            double angle = t * _twistAngle;

            Point3d closestOnLine = _twistLine.From + lineDir * projLength;
            Vector3d radial = point - closestOnLine;

            if (radial.Length < Tolerance)
                return point;

            Vector3d u = radial;
            u.Unitize();
            Vector3d v = Vector3d.CrossProduct(lineDir, u);
            if (v.Length < 1e-10)
                return point;
            v.Unitize();

            double r = radial.Length;
            double cosA = Math.Cos(angle);
            double sinA = Math.Sin(angle);

            Vector3d newRadial = u * (r * cosA) + v * (r * sinA);

            return closestOnLine + newRadial;
        }
    }
}
