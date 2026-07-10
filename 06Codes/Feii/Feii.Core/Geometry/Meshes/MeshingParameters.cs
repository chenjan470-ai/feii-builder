namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 网格化参数
    /// 对标 Rhino.Geometry.MeshingParameters
    /// 控制曲面转网格时的网格密度和精度
    /// </summary>
    public class MeshingParameters
    {
        private double _minimumEdgeLength;
        private double _maximumEdgeLength;
        private double _maximumAngle;
        private double _maximumAspectRatio;
        private double _minimumEdgeLengthRatio;
        private double _gridAmplification = 1.0;
        private double _gridAngle = Math.PI / 18.0;

        /// <summary>网格密度（0=粗糙, 1=精细）</summary>
        public double MeshDensity { get; set; } = 0.5;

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
            set => _maximumEdgeLength = Math.Max(0, value);
        }

        /// <summary>最大角度（弧度），超过此角度的面将被细分</summary>
        public double MaximumAngle
        {
            get => _maximumAngle;
            set => _maximumAngle = Math.Max(0, Math.Min(Math.PI, value));
        }

        /// <summary>最大长宽比，0表示不限制</summary>
        public double MaximumAspectRatio
        {
            get => _maximumAspectRatio;
            set => _maximumAspectRatio = Math.Max(0, value);
        }

        /// <summary>最小边长比例</summary>
        public double MinimumEdgeLengthRatio
        {
            get => _minimumEdgeLengthRatio;
            set => _minimumEdgeLengthRatio = Math.Max(0, Math.Min(1, value));
        }

        /// <summary>网格放大系数</summary>
        public double GridAmplification
        {
            get => _gridAmplification;
            set => _gridAmplification = Math.Max(0.01, value);
        }

        /// <summary>网格角度</summary>
        public double GridAngle
        {
            get => _gridAngle;
            set => _gridAngle = Math.Max(0, Math.Min(Math.PI / 2, value));
        }

        /// <summary>是否使用锯齿接缝</summary>
        public bool JaggedSeams { get; set; }

        /// <summary>是否细化网格</summary>
        public bool RefineGrid { get; set; } = true;

        /// <summary>是否对平面使用简化网格</summary>
        public bool SimplePlanes { get; set; }

        /// <summary>
        /// 默认构造
        /// </summary>
        public MeshingParameters() { }

        /// <summary>
        /// 指定密度构造
        /// </summary>
        /// <param name="density">网格密度（0=粗糙, 1=精细）</param>
        public MeshingParameters(double density)
        {
            MeshDensity = Math.Max(0, Math.Min(1, density));
        }

        /// <summary>
        /// 创建默认网格化参数
        /// </summary>
        public static MeshingParameters Default => new();

        /// <summary>
        /// 创建快速网格化参数（低精度）
        /// </summary>
        public static MeshingParameters Fast => new(0.0) { RefineGrid = false, SimplePlanes = true };

        /// <summary>
        /// 创建高质量网格化参数
        /// </summary>
        public static MeshingParameters Quality => new(1.0) { MaximumAngle = Math.PI / 36.0, RefineGrid = true };
    }
}
