namespace Feii.Core.Geometry
{
    /// <summary>
    /// 曲线管道参数
    /// 对标 Rhino.Geometry.CurvePipingParameters
    /// 定义沿曲线生成管道的参数，包括半径、分段数和端盖类型
    /// </summary>
    public class CurvePipingParameters : IEquatable<CurvePipingParameters>
    {
        private double _radius = 1.0;
        private int _segments = 16;
        private double _relativeTolerance = 0.01;

        /// <summary>管道半径</summary>
        public double Radius
        {
            get => _radius;
            set => _radius = Math.Max(0, value);
        }

        /// <summary>管道横截面分段数（至少3段）</summary>
        public int Segments
        {
            get => _segments;
            set => _segments = Math.Max(3, value);
        }

        /// <summary>管道端盖类型</summary>
        public PipingCapType CapType { get; set; } = PipingCapType.Flat;

        /// <summary>是否在管道端部加盖</summary>
        public bool Cap { get; set; } = true;

        /// <summary>相对容差</summary>
        public double RelativeTolerance
        {
            get => _relativeTolerance;
            set => _relativeTolerance = Math.Max(1e-10, value);
        }

        /// <summary>是否启用管道</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>管道壁厚（0表示实心）</summary>
        public double WallThickness { get; set; }

        /// <summary>是否在折角处添加圆角</summary>
        public bool Faceted { get; set; }

        /// <summary>默认构造</summary>
        public CurvePipingParameters() { }

        /// <summary>
        /// 指定半径和分段数构造
        /// </summary>
        /// <param name="radius">管道半径</param>
        /// <param name="segments">横截面分段数</param>
        public CurvePipingParameters(double radius, int segments)
        {
            Radius = radius;
            Segments = segments;
        }

        /// <summary>
        /// 验证参数有效性
        /// </summary>
        /// <returns>参数是否有效</returns>
        public bool IsValid => _radius > 0 && _segments >= 3 && _relativeTolerance > 0;

        /// <summary>
        /// 创建默认管道参数
        /// </summary>
        public static CurvePipingParameters Default => new();

        public bool Equals(CurvePipingParameters? other)
        {
            if (other is null) return false;
            return _radius == other._radius
                && _segments == other._segments
                && CapType == other.CapType
                && Cap == other.Cap
                && Enabled == other.Enabled
                && WallThickness == other.WallThickness
                && Faceted == other.Faceted;
        }

        public override bool Equals(object? obj) => Equals(obj as CurvePipingParameters);
        public override int GetHashCode() => HashCode.Combine(_radius, _segments, CapType, Cap, Enabled, WallThickness, Faceted);
    }

    /// <summary>
    /// 管道端盖类型
    /// </summary>
    public enum PipingCapType
    {
        /// <summary>平盖</summary>
        Flat = 0,
        /// <summary>圆盖</summary>
        Dome = 1,
        /// <summary>无盖</summary>
        None = 2
    }
}
