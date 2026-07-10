namespace Feii.Core.Geometry.MeshRefinements
{
    /// <summary>
    /// 网格细化设置
    /// 对标 Rhino.Geometry.MeshRefinementSettings
    /// 控制网格细化的参数，包括迭代次数、边长限制、角度限制、纵横比等
    /// 参考OCCT BRepMesh_IncrementalMesh和RhinoCommon的MeshRefinementSettings
    /// </summary>
    public sealed class RefinementSettings
    {
        private int _maxIterations = 10;
        private double _maxEdgeLength;
        private double _minEdgeLength = 0.001;
        private double _maxAngle = 0.5236;
        private double _refineAngle = 0.5236;
        private double _refineEdgeLength;
        private double _refineAspectRatio;
        private double _maxAspectRatio;
        private bool _refineFaces = true;
        private bool _refineEdges = true;
        private bool _snapToVertices = true;
        private double _gridAngle = Math.PI / 4.0;
        private double _gridAmplitude;
        private double _gridMaxCount;
        private double _tolerance = 0.001;

        /// <summary>最大迭代次数</summary>
        public int MaxIterations { get => _maxIterations; set => _maxIterations = value; }

        /// <summary>最大边长（0=不限制）</summary>
        public double MaxEdgeLength { get => _maxEdgeLength; set => _maxEdgeLength = value; }

        /// <summary>最小边长</summary>
        public double MinEdgeLength { get => _minEdgeLength; set => _minEdgeLength = value; }

        /// <summary>最大角度（弧度），超过此角度的边将被细分</summary>
        public double MaxAngle { get => _maxAngle; set => _maxAngle = value; }

        /// <summary>细化角度阈值（弧度）</summary>
        public double RefineAngle { get => _refineAngle; set => _refineAngle = value; }

        /// <summary>细化边长阈值（0=不限制）</summary>
        public double RefineEdgeLength { get => _refineEdgeLength; set => _refineEdgeLength = value; }

        /// <summary>细化纵横比阈值（0=不限制）</summary>
        public double RefineAspectRatio { get => _refineAspectRatio; set => _refineAspectRatio = value; }

        /// <summary>最大纵横比（0=不限制）</summary>
        public double MaxAspectRatio { get => _maxAspectRatio; set => _maxAspectRatio = value; }

        /// <summary>是否细化面</summary>
        public bool RefineFaces { get => _refineFaces; set => _refineFaces = value; }

        /// <summary>是否细化边</summary>
        public bool RefineEdges { get => _refineEdges; set => _refineEdges = value; }

        /// <summary>是否吸附到顶点</summary>
        public bool SnapToVertices { get => _snapToVertices; set => _snapToVertices = value; }

        /// <summary>网格角度</summary>
        public double GridAngle { get => _gridAngle; set => _gridAngle = value; }

        /// <summary>网格振幅</summary>
        public double GridAmplitude { get => _gridAmplitude; set => _gridAmplitude = value; }

        /// <summary>网格最大计数</summary>
        public double GridMaxCount { get => _gridMaxCount; set => _gridMaxCount = value; }

        /// <summary>容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        public RefinementSettings() { }

        /// <summary>
        /// 默认细化设置
        /// 适用于一般精度需求
        /// </summary>
        public static RefinementSettings Default()
        {
            return new RefinementSettings
            {
                _maxIterations = 10,
                _maxEdgeLength = 0.0,
                _minEdgeLength = 0.001,
                _maxAngle = 0.5236,
                _refineAngle = 0.5236,
                _refineEdgeLength = 0.0,
                _refineAspectRatio = 0.0,
                _maxAspectRatio = 0.0
            };
        }

        /// <summary>
        /// 粗糙细化设置
        /// 适用于快速预览，较少的细分
        /// </summary>
        public static RefinementSettings Coarse()
        {
            return new RefinementSettings
            {
                _maxIterations = 3,
                _maxEdgeLength = 0.0,
                _minEdgeLength = 0.01,
                _maxAngle = 0.7854,
                _refineAngle = 0.7854,
                _refineEdgeLength = 0.0,
                _refineAspectRatio = 0.0,
                _maxAspectRatio = 0.0
            };
        }

        /// <summary>
        /// 精细细化设置
        /// 适用于高质量渲染和分析，更多细分
        /// </summary>
        public static RefinementSettings Fine()
        {
            return new RefinementSettings
            {
                _maxIterations = 20,
                _maxEdgeLength = 0.0,
                _minEdgeLength = 0.0001,
                _maxAngle = 0.2618,
                _refineAngle = 0.2618,
                _refineEdgeLength = 0.0,
                _refineAspectRatio = 0.0,
                _maxAspectRatio = 0.0
            };
        }

        /// <summary>
        /// 验证设置是否有效
        /// </summary>
        /// <returns>有效返回true</returns>
        public bool IsValid()
        {
            if (_maxIterations < 1) return false;
            if (_maxEdgeLength < 0) return false;
            if (_minEdgeLength < 0) return false;
            if (_maxAngle < 0 || _maxAngle > Math.PI) return false;
            if (_refineAngle < 0 || _refineAngle > Math.PI) return false;
            if (_refineEdgeLength < 0) return false;
            if (_refineAspectRatio < 0) return false;
            if (_maxAspectRatio < 0) return false;
            if (_tolerance <= 0) return false;
            return true;
        }
    }
}
