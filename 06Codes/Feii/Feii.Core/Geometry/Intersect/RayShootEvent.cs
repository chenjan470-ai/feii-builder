namespace Feii.Core.Geometry.Intersect
{
    /// <summary>
    /// 射线投射事件
    /// 对标 Rhino.Geometry.Intersect.RayShootEvent
    /// 描述射线与网格面的相交事件
    /// </summary>
    public class RayShootEvent
    {
        private readonly Point3d _point;
        private readonly double _distance;
        private readonly int _faceIndex;
        private readonly Point3d _barycentricCoordinates;

        /// <summary>交点位置</summary>
        public Point3d Point => _point;

        /// <summary>射线起点到交点的距离</summary>
        public double Distance => _distance;

        /// <summary>相交面索引</summary>
        public int FaceIndex => _faceIndex;

        /// <summary>交点在三角形内的重心坐标</summary>
        public Point3d BarycentricCoordinates => _barycentricCoordinates;

        internal RayShootEvent(Point3d point, double distance, int faceIndex, Point3d barycentricCoordinates)
        {
            _point = point;
            _distance = distance;
            _faceIndex = faceIndex;
            _barycentricCoordinates = barycentricCoordinates;
        }
    }
}
