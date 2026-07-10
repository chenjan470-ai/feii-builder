namespace Feii.Core.Geometry
{
    /// <summary>
    /// 置换参数
    /// 对标 Rhino.Geometry.DisplacementParameters
    /// 定义网格置换贴图的参数，控制置换强度、细分等级和边界行为
    /// </summary>
    public class DisplacementParameters : IEquatable<DisplacementParameters>
    {
        private double _displacementScale = 1.0;
        private int _subdivisionLevel = 2;
        private double _blackPoint;
        private double _whitePoint = 1.0;

        /// <summary>置换缩放系数，控制置换强度</summary>
        public double DisplacementScale
        {
            get => _displacementScale;
            set => _displacementScale = value;
        }

        /// <summary>细分等级（0~5），等级越高置换越精细</summary>
        public int SubdivisionLevel
        {
            get => _subdivisionLevel;
            set => _subdivisionLevel = Math.Max(0, Math.Min(5, value));
        }

        /// <summary>黑点值，纹理值低于此值时不产生置换</summary>
        public double BlackPoint
        {
            get => _blackPoint;
            set => _blackPoint = Math.Min(value, _whitePoint);
        }

        /// <summary>白点值，纹理值高于此值时置换达到最大</summary>
        public double WhitePoint
        {
            get => _whitePoint;
            set => _whitePoint = Math.Max(value, _blackPoint);
        }

        /// <summary>是否沿法线方向置换</summary>
        public bool AlongNormal { get; set; } = true;

        /// <summary>是否启用置换</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>是否在边界处保持连续</summary>
        public bool MaintainBoundary { get; set; } = true;

        /// <summary>置换方向（当AlongNormal为false时使用）</summary>
        public Vector3d CustomDirection { get; set; } = Vector3d.ZAxis;

        /// <summary>最小贴图值对应的置换距离</summary>
        public double MapChannel { get; set; } = 1.0;

        /// <summary>
        /// 默认构造
        /// </summary>
        public DisplacementParameters() { }

        /// <summary>
        /// 指定缩放和细分等级构造
        /// </summary>
        /// <param name="scale">置换缩放系数</param>
        /// <param name="subdivisionLevel">细分等级</param>
        public DisplacementParameters(double scale, int subdivisionLevel)
        {
            DisplacementScale = scale;
            SubdivisionLevel = subdivisionLevel;
        }

        /// <summary>
        /// 验证参数有效性
        /// </summary>
        public bool IsValid => _subdivisionLevel >= 0 && _subdivisionLevel <= 5 && _blackPoint <= _whitePoint;

        /// <summary>
        /// 计算纹理值到置换距离的映射
        /// </summary>
        /// <param name="textureValue">纹理值（0~1）</param>
        /// <returns>置换距离</returns>
        public double ComputeDisplacement(double textureValue)
        {
            if (textureValue <= _blackPoint) return 0.0;
            if (textureValue >= _whitePoint) return _displacementScale;
            double t = (textureValue - _blackPoint) / (_whitePoint - _blackPoint);
            return t * _displacementScale;
        }

        /// <summary>
        /// 创建默认置换参数
        /// </summary>
        public static DisplacementParameters Default => new();

        public bool Equals(DisplacementParameters? other)
        {
            if (other is null) return false;
            return _displacementScale == other._displacementScale
                && _subdivisionLevel == other._subdivisionLevel
                && _blackPoint == other._blackPoint
                && _whitePoint == other._whitePoint
                && AlongNormal == other.AlongNormal
                && Enabled == other.Enabled;
        }

        public override bool Equals(object? obj) => Equals(obj as DisplacementParameters);
        public override int GetHashCode() => HashCode.Combine(_displacementScale, _subdivisionLevel, _blackPoint, _whitePoint, AlongNormal, Enabled);
    }
}
