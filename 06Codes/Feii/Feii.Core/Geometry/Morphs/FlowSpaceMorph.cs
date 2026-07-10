namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 沿曲线流动变形
    /// 对标 Rhino.Geometry.Morphs.FlowSpaceMorph
    /// 将直线上的点映射到曲线上对应位置
    /// </summary>
    public class FlowSpaceMorph : SpaceMorph
    {
        private Line _baseLine;
        private Curves.Curve _curve;

        /// <summary>基线</summary>
        public Line BaseLine { get => _baseLine; set => _baseLine = value; }

        /// <summary>目标曲线</summary>
        public Curves.Curve Curve { get => _curve; set => _curve = value; }

        public FlowSpaceMorph(Line baseLine, Curves.Curve curve)
        {
            _baseLine = baseLine;
            _curve = curve;
        }

        public FlowSpaceMorph(Curves.Curve curve)
        {
            _baseLine = new Line(Point3d.Origin, Point3d.Origin + Vector3d.XAxis);
            _curve = curve;
        }

        /// <summary>
        /// 沿曲线流动变形一个点
        /// 将点从基线的局部坐标系映射到曲线的局部坐标系
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (_curve == null || !_baseLine.IsValid)
                return point;

            Vector3d lineDir = _baseLine.Direction;
            double lineLength = lineDir.Length;
            if (lineLength < 1e-10)
                return point;

            lineDir.Unitize();

            Vector3d toPoint = point - _baseLine.From;
            double projLength = Vector3d.DotProduct(toPoint, lineDir);
            Vector3d perpComponent = toPoint - lineDir * projLength;

            double t = projLength / lineLength;
            t = Math.Clamp(t, 0.0, 1.0);

            double curveParam = _curve.Domain.T0 + t * (_curve.Domain.T1 - _curve.Domain.T0);

            Point3d curvePoint = _curve.PointAt(curveParam);
            Vector3d tangent = _curve.TangentAt(curveParam);

            if (tangent.Length < 1e-10)
                return point;

            tangent.Unitize();

            Vector3d normal;
            Vector3d binormal;

            Vector3d secondDeriv = _curve.DerivativesAt(curveParam, 2)[1];
            Vector3d crossDir = Vector3d.CrossProduct(tangent, secondDeriv);

            if (crossDir.Length > 1e-10)
            {
                binormal = crossDir.Normalized;
                normal = Vector3d.CrossProduct(binormal, tangent).Normalized;
            }
            else
            {
                Vector3d up = Math.Abs(tangent.Z) < 0.9 ? new Vector3d(0, 0, 1) : new Vector3d(1, 0, 0);
                normal = Vector3d.CrossProduct(tangent, up).Normalized;
                binormal = Vector3d.CrossProduct(tangent, normal).Normalized;
            }

            double perpX = Vector3d.DotProduct(perpComponent, normal);
            double perpY = Vector3d.DotProduct(perpComponent, binormal);

            Point3d result = curvePoint + normal * perpX + binormal * perpY;

            return result;
        }
    }
}
