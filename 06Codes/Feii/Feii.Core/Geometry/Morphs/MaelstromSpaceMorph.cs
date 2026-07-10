namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 大漩涡变形
    /// 对标 Rhino.Geometry.Morphs.MaelstromSpaceMorph
    /// 在指定平面内创建漩涡/螺旋旋转变形
    /// </summary>
    public class MaelstromSpaceMorph : SpaceMorph
    {
        private readonly Plane _plane;
        private readonly double _radius0;
        private readonly double _radius1;
        private readonly double _angle;

        /// <summary>变形平面</summary>
        public Plane MorphPlane => _plane;

        /// <summary>内半径</summary>
        public double Radius0 => _radius0;

        /// <summary>外半径</summary>
        public double Radius1 => _radius1;

        /// <summary>最大旋转角度（弧度）</summary>
        public double Angle => _angle;

        /// <summary>
        /// 构造大漩涡变形
        /// </summary>
        /// <param name="plane">变形平面</param>
        /// <param name="radius0">内半径</param>
        /// <param name="radius1">外半径</param>
        /// <param name="angle">最大旋转角度（弧度）</param>
        public MaelstromSpaceMorph(Plane plane, double radius0, double radius1, double angle)
        {
            _plane = plane;
            _radius0 = Math.Max(0, radius0);
            _radius1 = Math.Max(0, radius1);
            _angle = angle;
        }

        /// <summary>
        /// 对点执行漩涡变形
        /// 将点投影到变形平面，根据到圆心的距离计算旋转角度
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            Vector3d toPoint = point - _plane.Origin;
            double z = Vector3d.DotProduct(toPoint, _plane.ZAxis);
            double x = Vector3d.DotProduct(toPoint, _plane.XAxis);
            double y = Vector3d.DotProduct(toPoint, _plane.YAxis);

            double r = Math.Sqrt(x * x + y * y);

            if (r < GeometryMath.Epsilon)
                return point;

            double rotationAngle = ComputeRotationAngle(r);

            double cosA = Math.Cos(rotationAngle);
            double sinA = Math.Sin(rotationAngle);
            double newX = x * cosA - y * sinA;
            double newY = x * sinA + y * cosA;

            return _plane.Origin + _plane.XAxis * newX + _plane.YAxis * newY + _plane.ZAxis * z;
        }

        private double ComputeRotationAngle(double r)
        {
            if (Math.Abs(_radius0 - _radius1) < GeometryMath.Epsilon)
            {
                if (_radius0 < GeometryMath.Epsilon)
                    return _angle;
                return _angle * (r / _radius0);
            }

            if (_radius0 < _radius1)
            {
                if (r <= _radius0)
                    return 0.0;
                if (r >= _radius1)
                    return _angle;
                double t = (r - _radius0) / (_radius1 - _radius0);
                t = t * t * (3.0 - 2.0 * t);
                return _angle * t;
            }
            else
            {
                if (r >= _radius0)
                    return 0.0;
                if (r <= _radius1)
                    return _angle;
                double t = (_radius0 - r) / (_radius0 - _radius1);
                t = t * t * (3.0 - 2.0 * t);
                return _angle * t;
            }
        }
    }
}
