namespace Feii.Core.Geometry
{
    /// <summary>
    /// 网格检查参数
    /// 对标 Rhino.Geometry.MeshCheckParameters
    /// 定义网格质量检查的规则和容差，用于检测网格中的各种缺陷
    /// </summary>
    public class MeshCheckParameters : IEquatable<MeshCheckParameters>
    {
        private double _minimumEdgeLength = 1e-6;
        private double _maximumEdgeLength = double.MaxValue;
        private double _minimumAngle;
        private double _maximumAngle = Math.PI;
        private double _tolerance = 1e-6;

        /// <summary>是否检查退化面（面积为0的面）</summary>
        public bool CheckDegenerateFaces { get; set; } = true;

        /// <summary>是否检查非流形边</summary>
        public bool CheckNonManifoldEdges { get; set; } = true;

        /// <summary>是否检查裸露边</summary>
        public bool CheckNakedEdges { get; set; } = true;

        /// <summary>是否检查重复面</summary>
        public bool CheckDuplicateFaces { get; set; } = true;

        /// <summary>是否检查自交面</summary>
        public bool CheckSelfIntersections { get; set; } = true;

        /// <summary>是否检查法线方向一致性</summary>
        public bool CheckConsistentNormals { get; set; } = true;

        /// <summary>是否检查顶点索引有效性</summary>
        public bool CheckInvalidVertexIndices { get; set; } = true;

        /// <summary>是否检查极端长宽比的面</summary>
        public bool CheckExtremeAspectRatio { get; set; } = true;

        /// <summary>最小边长</summary>
        public double MinimumEdgeLength
        {
            get => _minimumEdgeLength;
            set => _minimumEdgeLength = Math.Max(0, value);
        }

        /// <summary>最大边长</summary>
        public double MaximumEdgeLength
        {
            get => _maximumEdgeLength;
            set => _maximumEdgeLength = Math.Max(_minimumEdgeLength, value);
        }

        /// <summary>最小内角（弧度），低于此值视为针状面</summary>
        public double MinimumAngle
        {
            get => _minimumAngle;
            set => _minimumAngle = Math.Max(0, Math.Min(Math.PI, value));
        }

        /// <summary>最大内角（弧度），超过此值视为不良面</summary>
        public double MaximumAngle
        {
            get => _maximumAngle;
            set => _maximumAngle = Math.Max(_minimumAngle, Math.Min(Math.PI, value));
        }

        /// <summary>极端长宽比阈值</summary>
        public double ExtremeAspectRatioThreshold { get; set; } = 100.0;

        /// <summary>检查容差</summary>
        public double Tolerance
        {
            get => _tolerance;
            set => _tolerance = Math.Max(1e-15, value);
        }

        /// <summary>
        /// 默认构造
        /// </summary>
        public MeshCheckParameters() { }

        /// <summary>
        /// 验证参数有效性
        /// </summary>
        public bool IsValid => _minimumEdgeLength >= 0 && _maximumEdgeLength >= _minimumEdgeLength
            && _minimumAngle >= 0 && _maximumAngle >= _minimumAngle && _tolerance > 0;

        /// <summary>
        /// 创建默认检查参数
        /// </summary>
        public static MeshCheckParameters Default => new();

        /// <summary>
        /// 创建严格检查参数（所有检查项开启，严格容差）
        /// </summary>
        public static MeshCheckParameters Strict => new()
        {
            CheckDegenerateFaces = true,
            CheckNonManifoldEdges = true,
            CheckNakedEdges = true,
            CheckDuplicateFaces = true,
            CheckSelfIntersections = true,
            CheckConsistentNormals = true,
            CheckInvalidVertexIndices = true,
            CheckExtremeAspectRatio = true,
            ExtremeAspectRatioThreshold = 50.0,
            Tolerance = 1e-8
        };

        /// <summary>
        /// 判断给定长宽比是否为极端值
        /// </summary>
        /// <param name="aspectRatio">长宽比</param>
        /// <returns>是否为极端长宽比</returns>
        public bool IsExtremeAspectRatio(double aspectRatio) => aspectRatio > ExtremeAspectRatioThreshold;

        /// <summary>
        /// 判断给定内角是否在有效范围内
        /// </summary>
        /// <param name="angle">内角（弧度）</param>
        /// <returns>是否在有效范围</returns>
        public bool IsAngleValid(double angle) => angle >= _minimumAngle && angle <= _maximumAngle;

        public bool Equals(MeshCheckParameters? other)
        {
            if (other is null) return false;
            return CheckDegenerateFaces == other.CheckDegenerateFaces
                && CheckNonManifoldEdges == other.CheckNonManifoldEdges
                && CheckNakedEdges == other.CheckNakedEdges
                && CheckDuplicateFaces == other.CheckDuplicateFaces
                && CheckSelfIntersections == other.CheckSelfIntersections
                && CheckConsistentNormals == other.CheckConsistentNormals
                && CheckInvalidVertexIndices == other.CheckInvalidVertexIndices
                && CheckExtremeAspectRatio == other.CheckExtremeAspectRatio
                && _minimumEdgeLength == other._minimumEdgeLength
                && _maximumEdgeLength == other._maximumEdgeLength
                && _tolerance == other._tolerance;
        }

        public override bool Equals(object? obj) => Equals(obj as MeshCheckParameters);
        public override int GetHashCode() => HashCode.Combine(
            CheckDegenerateFaces, CheckNonManifoldEdges, CheckNakedEdges,
            CheckDuplicateFaces, CheckSelfIntersections, _tolerance);
    }
}
