namespace Feii.Core.Geometry.Meshes
{
    /// <summary>
    /// 四边形重网格化对称轴
    /// 对标 Rhino.Geometry.QuadRemeshSymmetryAxis
    /// </summary>
    public enum QuadRemeshSymmetryAxis
    {
        None = 0,
        X = 1,
        Y = 2,
        Z = 3
    }

    /// <summary>
    /// 三角形策略
    /// 控制四边形重网格化时对三角形的处理方式
    /// </summary>
    public enum TrianglePolicy
    {
        /// <summary>不允许三角形</summary>
        Disallowed = 0,
        /// <summary>允许三角形</summary>
        Allowed = 1,
        /// <summary>自动决定</summary>
        Auto = 2
    }

    /// <summary>
    /// 平滑类型
    /// </summary>
    public enum SmoothType
    {
        /// <summary>拉普拉斯平滑</summary>
        Laplacian = 0,
        /// <summary>Catmull-Clark平滑</summary>
        CatmullClark = 1
    }

    /// <summary>
    /// 四边形重网格化参数
    /// 对标 Rhino.Geometry.QuadRemeshParameters
    /// 对标架构文档4.10.7节 G12
    /// </summary>
    public class QuadRemeshParameters
    {
        private double _targetEdgeLength;
        private int _targetFaceCount;
        private double _adaptivity;
        private double _targetQuadRatio = 1.0;
        private double _sharpEdgeAngle = Math.PI / 6.0;
        private int _smoothingIterations = 3;

        /// <summary>目标边长（0表示自动）</summary>
        public double TargetEdgeLength
        {
            get => _targetEdgeLength;
            set => _targetEdgeLength = Math.Max(0, value);
        }

        /// <summary>目标面数（0表示自动）</summary>
        public int TargetFaceCount
        {
            get => _targetFaceCount;
            set => _targetFaceCount = Math.Max(0, value);
        }

        /// <summary>自适应度（0-1），越高越保留特征</summary>
        public double Adaptivity
        {
            get => _adaptivity;
            set => _adaptivity = Math.Max(0, Math.Min(1, value));
        }

        /// <summary>三角形策略</summary>
        public TrianglePolicy TrianglePolicy { get; set; } = TrianglePolicy.Auto;

        /// <summary>目标四边形比例（0-1）</summary>
        public double TargetQuadRatio
        {
            get => _targetQuadRatio;
            set => _targetQuadRatio = Math.Max(0, Math.Min(1, value));
        }

        /// <summary>是否保留锐边</summary>
        public bool PreserveSharpEdges { get; set; } = true;

        /// <summary>锐边角度阈值（弧度）</summary>
        public double SharpEdgeAngle
        {
            get => _sharpEdgeAngle;
            set => _sharpEdgeAngle = Math.Max(0, Math.Min(Math.PI, value));
        }

        /// <summary>是否保留边界</summary>
        public bool PreserveBoundaries { get; set; } = true;

        /// <summary>平滑迭代次数</summary>
        public int SmoothingIterations
        {
            get => _smoothingIterations;
            set => _smoothingIterations = Math.Max(0, value);
        }

        /// <summary>平滑类型</summary>
        public SmoothType SmoothType { get; set; } = SmoothType.Laplacian;

        /// <summary>对称轴</summary>
        public QuadRemeshSymmetryAxis SymmetryAxis { get; set; } = QuadRemeshSymmetryAxis.None;

        /// <summary>是否使用网格尺寸作为目标</summary>
        public bool UseMeshSizeAsTarget => _targetEdgeLength <= 0 && _targetFaceCount <= 0;

        /// <summary>
        /// 默认构造
        /// </summary>
        public QuadRemeshParameters() { }

        /// <summary>
        /// 指定目标边长构造
        /// </summary>
        /// <param name="targetEdgeLength">目标边长</param>
        public QuadRemeshParameters(double targetEdgeLength)
        {
            TargetEdgeLength = targetEdgeLength;
        }
    }
}
