namespace Feii.Core.Geometry
{
    /// <summary>
    /// 穿线曲线信息
    /// 对标 Rhino.Geometry.ShutLiningCurveInfo
    /// 定义穿线（凹槽）沿曲线的参数，包括半径、分段数和横截面形状
    /// </summary>
    public class ShutLiningCurveInfo : IEquatable<ShutLiningCurveInfo>
    {
        private double _radius = 0.5;
        private int _profileSegments = 8;
        private double _relativeTolerance = 0.01;

        /// <summary>关联曲线的ID</summary>
        public Guid CurveId { get; set; }

        /// <summary>穿线半径</summary>
        public double Radius
        {
            get => _radius;
            set => _radius = Math.Max(0, value);
        }

        /// <summary>横截面分段数</summary>
        public int ProfileSegments
        {
            get => _profileSegments;
            set => _profileSegments = Math.Max(3, value);
        }

        /// <summary>穿线横截面类型</summary>
        public ShutLiningProfileType ProfileType { get; set; } = ShutLiningProfileType.Round;

        /// <summary>是否启用此穿线</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>是否在穿线两端加盖</summary>
        public bool Cap { get; set; } = true;

        /// <summary>是否自动修剪穿线与网格的交叉</summary>
        public bool AutoTrim { get; set; } = true;

        /// <summary>相对容差</summary>
        public double RelativeTolerance
        {
            get => _relativeTolerance;
            set => _relativeTolerance = Math.Max(1e-10, value);
        }

        /// <summary>穿线偏移距离（沿法线方向）</summary>
        public double Offset { get; set; }

        /// <summary>
        /// 默认构造
        /// </summary>
        public ShutLiningCurveInfo() { }

        /// <summary>
        /// 指定曲线ID和半径构造
        /// </summary>
        /// <param name="curveId">关联曲线ID</param>
        /// <param name="radius">穿线半径</param>
        public ShutLiningCurveInfo(Guid curveId, double radius)
        {
            CurveId = curveId;
            Radius = radius;
        }

        /// <summary>
        /// 验证参数有效性
        /// </summary>
        public bool IsValid => CurveId != Guid.Empty && _radius > 0 && _profileSegments >= 3;

        /// <summary>
        /// 生成穿线横截面轮廓点
        /// </summary>
        /// <param name="center">轮廓中心</param>
        /// <param name="normal">轮廓法线方向</param>
        /// <param name="binormal">轮廓副法线方向</param>
        /// <returns>轮廓点列表</returns>
        public List<Point3d> GenerateProfilePoints(Point3d center, Vector3d normal, Vector3d binormal)
        {
            var points = new List<Point3d>(_profileSegments + 1);
            for (int i = 0; i <= _profileSegments; i++)
            {
                double angle = 2.0 * Math.PI * i / _profileSegments;
                double r = ProfileType == ShutLiningProfileType.Round ? _radius : _radius * Math.Abs(Math.Cos(angle));
                double x = r * Math.Cos(angle);
                double y = r * Math.Sin(angle);
                points.Add(center + normal * x + binormal * y);
            }
            return points;
        }

        public bool Equals(ShutLiningCurveInfo? other)
        {
            if (other is null) return false;
            return CurveId == other.CurveId
                && _radius == other._radius
                && _profileSegments == other._profileSegments
                && ProfileType == other.ProfileType
                && Enabled == other.Enabled
                && Cap == other.Cap
                && AutoTrim == other.AutoTrim;
        }

        public override bool Equals(object? obj) => Equals(obj as ShutLiningCurveInfo);
        public override int GetHashCode() => HashCode.Combine(CurveId, _radius, _profileSegments, ProfileType, Enabled, Cap);
    }

    /// <summary>
    /// 穿线横截面类型
    /// </summary>
    public enum ShutLiningProfileType
    {
        /// <summary>圆形截面</summary>
        Round = 0,
        /// <summary>方形截面</summary>
        Square = 1,
        /// <summary>凹槽截面</summary>
        Groove = 2
    }
}
