namespace Feii.Core.Geometry
{
    /// <summary>
    /// 边缘软化参数
    /// 对标 Rhino.Geometry.EdgeSofteningParameters
    /// 定义网格边缘软化的参数，将锐利边缘转化为圆角过渡
    /// </summary>
    public class EdgeSofteningParameters : IEquatable<EdgeSofteningParameters>
    {
        private double _softeningRadius = 0.5;
        private int _chamferSegments = 8;
        private double _relativeTolerance = 0.01;

        /// <summary>软化半径</summary>
        public double SofteningRadius
        {
            get => _softeningRadius;
            set => _softeningRadius = Math.Max(0, value);
        }

        /// <summary>倒角分段数（至少1段）</summary>
        public int ChamferSegments
        {
            get => _chamferSegments;
            set => _chamferSegments = Math.Max(1, value);
        }

        /// <summary>是否对边角进行圆角处理</summary>
        public bool SmoothCorners { get; set; } = true;

        /// <summary>是否对尖锐边进行软化</summary>
        public bool SoftenEdges { get; set; } = true;

        /// <summary>是否修复相邻面</summary>
        public bool FixAdjacentFaces { get; set; } = true;

        /// <summary>是否强制对所有边进行软化</summary>
        public bool ForceSoftening { get; set; }

        /// <summary>相对容差</summary>
        public double RelativeTolerance
        {
            get => _relativeTolerance;
            set => _relativeTolerance = Math.Max(1e-10, value);
        }

        /// <summary>是否启用边缘软化</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>
        /// 默认构造
        /// </summary>
        public EdgeSofteningParameters() { }

        /// <summary>
        /// 指定软化半径和分段数构造
        /// </summary>
        /// <param name="radius">软化半径</param>
        /// <param name="segments">倒角分段数</param>
        public EdgeSofteningParameters(double radius, int segments)
        {
            SofteningRadius = radius;
            ChamferSegments = segments;
        }

        /// <summary>
        /// 验证参数有效性
        /// </summary>
        public bool IsValid => _softeningRadius >= 0 && _chamferSegments >= 1 && _relativeTolerance > 0;

        /// <summary>
        /// 计算指定角度处的圆弧插值点
        /// </summary>
        /// <param name="angle">角度（弧度），0到两平面夹角之间</param>
        /// <param name="edgeStart">边缘起点</param>
        /// <param name="edgeDir1">第一个面的法向</param>
        /// <param name="edgeDir2">第二个面的法向</param>
        /// <returns>插值点坐标</returns>
        public Point3d ComputeSoftenedPoint(double angle, Point3d edgeStart, Vector3d edgeDir1, Vector3d edgeDir2)
        {
            double halfAngle = angle / 2.0;
            double r = _softeningRadius;
            double dist = r / Math.Tan(halfAngle);
            Vector3d bisector = (edgeDir1 + edgeDir2);
            bisector.Unitize();
            return edgeStart + bisector * dist;
        }

        /// <summary>
        /// 创建默认边缘软化参数
        /// </summary>
        public static EdgeSofteningParameters Default => new();

        public bool Equals(EdgeSofteningParameters? other)
        {
            if (other is null) return false;
            return _softeningRadius == other._softeningRadius
                && _chamferSegments == other._chamferSegments
                && SmoothCorners == other.SmoothCorners
                && SoftenEdges == other.SoftenEdges
                && FixAdjacentFaces == other.FixAdjacentFaces
                && ForceSoftening == other.ForceSoftening
                && Enabled == other.Enabled;
        }

        public override bool Equals(object? obj) => Equals(obj as EdgeSofteningParameters);
        public override int GetHashCode() => HashCode.Combine(_softeningRadius, _chamferSegments, SmoothCorners, SoftenEdges, FixAdjacentFaces, ForceSoftening, Enabled);
    }
}
