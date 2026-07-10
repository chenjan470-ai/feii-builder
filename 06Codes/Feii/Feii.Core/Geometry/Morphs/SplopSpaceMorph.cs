namespace Feii.Core.Geometry.Morphs
{
    /// <summary>
    /// 缩放旋转定位变形
    /// 对标 Rhino.Geometry.Morphs.SplopSpaceMorph
    /// 将几何体从源平面缩放旋转定位到目标平面
    /// </summary>
    public class SplopSpaceMorph : SpaceMorph
    {
        private readonly Plane _sourcePlane;
        private readonly Plane _targetPlane;
        private readonly double _scaleFactor;

        /// <summary>源平面</summary>
        public Plane SourcePlane => _sourcePlane;

        /// <summary>目标平面</summary>
        public Plane TargetPlane => _targetPlane;

        /// <summary>缩放因子</summary>
        public double ScaleFactor => _scaleFactor;

        /// <summary>
        /// 构造缩放旋转定位变形
        /// </summary>
        /// <param name="sourcePlane">源平面</param>
        /// <param name="targetPlane">目标平面</param>
        /// <param name="scaleFactor">缩放因子</param>
        public SplopSpaceMorph(Plane sourcePlane, Plane targetPlane, double scaleFactor = 1.0)
        {
            _sourcePlane = sourcePlane;
            _targetPlane = targetPlane;
            _scaleFactor = scaleFactor;
        }

        /// <summary>
        /// 缩放旋转定位变形一个点
        /// 将点从源平面坐标系映射到目标平面坐标系，并应用缩放
        /// </summary>
        public override Point3d MorphPoint(Point3d point)
        {
            if (!_sourcePlane.IsValid || !_targetPlane.IsValid)
                return point;

            Vector3d toPoint = point - _sourcePlane.Origin;
            double u = Vector3d.DotProduct(toPoint, _sourcePlane.XAxis);
            double v = Vector3d.DotProduct(toPoint, _sourcePlane.YAxis);
            double w = Vector3d.DotProduct(toPoint, _sourcePlane.ZAxis);

            u *= _scaleFactor;
            v *= _scaleFactor;
            w *= _scaleFactor;

            return _targetPlane.PointAt(u, v, w);
        }

        public override Transform MorphTransform()
        {
            return Transform.PlaneToPlane(_sourcePlane, _targetPlane);
        }
    }
}
