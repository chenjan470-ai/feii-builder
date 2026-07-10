using Feii.Core.Geometry.Curves;

namespace Feii.Core.Geometry.Breps
{
    /// <summary>
    /// Brep修剪
    /// 对标 Rhino.Geometry.BrepTrim
    /// 表示面在3D边上的2D参数域修剪，定义面的有效区域
    /// </summary>
    public class BrepTrim : IValidable
    {
        private int _edgeIndex;
        private int _loopIndex;
        private int _faceIndex;
        private int _curve2dIndex;
        private IsoStatus _isoStatus;
        private BrepTrimType _trimType;
        private bool _isReversed;
        private double _tolerance;
        private Curve? _trimCurve2d;
        private Interval _domain;

        /// <summary>修剪在Brep中的索引</summary>
        public int TrimIndex { get; internal set; } = -1;

        /// <summary>关联边的索引（-1表示奇异修剪）</summary>
        public int EdgeIndex { get => _edgeIndex; set => _edgeIndex = value; }

        /// <summary>所属环的索引</summary>
        public int LoopIndex { get => _loopIndex; set => _loopIndex = value; }

        /// <summary>所属面的索引</summary>
        public int FaceIndex { get => _faceIndex; set => _faceIndex = value; }

        /// <summary>2D参数域曲线在Curves2d列表中的索引</summary>
        public int Curve2dIndex { get => _curve2dIndex; set => _curve2dIndex = value; }

        /// <summary>ISO状态（修剪是否在曲面边界上）</summary>
        public IsoStatus IsoStatus { get => _isoStatus; set => _isoStatus = value; }

        /// <summary>修剪类型（边界/配对/接缝/奇异）</summary>
        public BrepTrimType TrimType { get => _trimType; set => _trimType = value; }

        /// <summary>修剪方向是否与边方向相反</summary>
        public bool IsReversed { get => _isReversed; set => _isReversed = value; }

        /// <summary>修剪容差</summary>
        public double Tolerance { get => _tolerance; set => _tolerance = value; }

        /// <summary>2D参数域修剪曲线</summary>
        public Curve? TrimCurve2d { get => _trimCurve2d; set => _trimCurve2d = value; }

        /// <summary>修剪参数域</summary>
        public Interval Domain { get => _domain; set => _domain = value; }

        /// <summary>修剪是否有效：2D曲线非空</summary>
        public bool IsValid => _trimCurve2d != null;

        /// <summary>
        /// 构造Brep修剪
        /// </summary>
        /// <param name="edgeIndex">关联边的索引</param>
        /// <param name="loopIndex">所属环的索引</param>
        /// <param name="trimCurve2d">2D参数域修剪曲线</param>
        /// <param name="isReversed">修剪方向是否与边方向相反</param>
        public BrepTrim(int edgeIndex, int loopIndex, Curve? trimCurve2d, bool isReversed)
        {
            _edgeIndex = edgeIndex;
            _loopIndex = loopIndex;
            _faceIndex = -1;
            _curve2dIndex = -1;
            _trimCurve2d = trimCurve2d;
            _domain = trimCurve2d?.Domain ?? new Interval();
            _isReversed = isReversed;
            _isoStatus = IsoStatus.None;
            _trimType = BrepTrimType.Unknown;
            _tolerance = 0.0;
        }
    }
}
