namespace Feii.Core.Geometry.HiddenLine
{
    /// <summary>
    /// 隐藏线绘制参数
    /// 对标 Rhino.Geometry.HiddenLineDrawingParameters
    /// 控制隐藏线计算的行为
    /// </summary>
    public sealed class HiddenLineDrawingParameters
    {
        private Vector3d _viewDirection = new Vector3d(0, 0, -1);
        private Point3d _viewPoint = Point3d.Origin;
        private double _tolerance = 0.001;
        private bool _includeHiddenSegments;
        private bool _includeCreaseSegments = true;
        private bool _includeTangentSegments;
        private bool _includeSilhouetteSegments = true;
        private bool _includeBoundarySegments = true;
        private bool _includeSeamSegments;
        private bool _includeIntersectionSegments;
        private double _creaseAngle = Math.PI / 4.0;
        private bool _flattenOutput;
        private bool _projectPointsOntoPlane;
        private Plane _projectionPlane = Plane.WorldXY;

        /// <summary>视图方向</summary>
        public Vector3d ViewDirection { get => _viewDirection; set => _viewDirection = value; }

        /// <summary>视点位置</summary>
        public Point3d ViewPoint { get => _viewPoint; set => _viewPoint = value; }

        /// <summary>计算容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>是否包含隐藏线段</summary>
        public bool IncludeHiddenSegments { get => _includeHiddenSegments; set => _includeHiddenSegments = value; }

        /// <summary>是否包含折痕线段</summary>
        public bool IncludeCreaseSegments { get => _includeCreaseSegments; set => _includeCreaseSegments = value; }

        /// <summary>是否包含切线线段</summary>
        public bool IncludeTangentSegments { get => _includeTangentSegments; set => _includeTangentSegments = value; }

        /// <summary>是否包含轮廓线段</summary>
        public bool IncludeSilhouetteSegments { get => _includeSilhouetteSegments; set => _includeSilhouetteSegments = value; }

        /// <summary>是否包含边界线段</summary>
        public bool IncludeBoundarySegments { get => _includeBoundarySegments; set => _includeBoundarySegments = value; }

        /// <summary>是否包含接缝线段</summary>
        public bool IncludeSeamSegments { get => _includeSeamSegments; set => _includeSeamSegments = value; }

        /// <summary>是否包含交线线段</summary>
        public bool IncludeIntersectionSegments { get => _includeIntersectionSegments; set => _includeIntersectionSegments = value; }

        /// <summary>折痕角度阈值（弧度）</summary>
        public double CreaseAngle { get => _creaseAngle; set => _creaseAngle = value; }

        /// <summary>是否展平输出到2D</summary>
        public bool FlattenOutput { get => _flattenOutput; set => _flattenOutput = value; }

        /// <summary>是否将点投影到平面</summary>
        public bool ProjectPointsOntoPlane { get => _projectPointsOntoPlane; set => _projectPointsOntoPlane = value; }

        /// <summary>投影平面</summary>
        public Plane ProjectionPlane { get => _projectionPlane; set => _projectionPlane = value; }

        public HiddenLineDrawingParameters() { }

        public HiddenLineDrawingParameters(Vector3d viewDirection, double tolerance)
        {
            _viewDirection = viewDirection;
            _tolerance = tolerance;
        }

        /// <summary>
        /// 创建透视投影参数
        /// </summary>
        /// <param name="viewPoint">视点</param>
        /// <param name="tolerance">容差</param>
        /// <returns>透视投影参数</returns>
        public static HiddenLineDrawingParameters Perspective(Point3d viewPoint, double tolerance)
        {
            return new HiddenLineDrawingParameters
            {
                _viewPoint = viewPoint,
                _tolerance = tolerance,
                _includeHiddenSegments = false,
                _includeCreaseSegments = true,
                _includeSilhouetteSegments = true,
                _includeBoundarySegments = true
            };
        }

        /// <summary>
        /// 创建平行投影参数
        /// </summary>
        /// <param name="viewDirection">视图方向</param>
        /// <param name="tolerance">容差</param>
        /// <returns>平行投影参数</returns>
        public static HiddenLineDrawingParameters Parallel(Vector3d viewDirection, double tolerance)
        {
            return new HiddenLineDrawingParameters(viewDirection, tolerance);
        }
    }
}
