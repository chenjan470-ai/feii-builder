namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画条带实现
    /// 对标 Blender animrig Strip
    /// </summary>
    public class Strip : IStrip
    {
        private string _name = string.Empty;
        private double _startFrame;
        private double _endFrame;
        private StripFlags _flags;
        private double _scale = 1.0;
        private double _offset;
        private readonly List<IFCurve> _fcurves = new();

        /// <summary>条带名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>起始帧</summary>
        public double StartFrame { get => _startFrame; set => _startFrame = value; }

        /// <summary>结束帧</summary>
        public double EndFrame { get => _endFrame; set => _endFrame = value; }

        /// <summary>条带标志</summary>
        public StripFlags Flags { get => _flags; set => _flags = value; }

        /// <summary>条带缩放</summary>
        public double Scale { get => _scale; set => _scale = Math.Max(0.001, value); }

        /// <summary>条带偏移</summary>
        public double Offset { get => _offset; set => _offset = value; }

        /// <summary>条带长度</summary>
        public double Length => (_endFrame - _startFrame) * _scale;

        /// <summary>函数曲线列表</summary>
        public IReadOnlyList<IFCurve> FCurves => _fcurves;

        public Strip() { }

        public Strip(string name, double startFrame, double endFrame)
        {
            _name = name ?? string.Empty;
            _startFrame = startFrame;
            _endFrame = endFrame;
        }

        /// <summary>
        /// 添加函数曲线
        /// </summary>
        public IFCurve AddFCurve(string dataPath, int arrayIndex = 0)
        {
            var fcurve = new FCurve(dataPath, arrayIndex);
            _fcurves.Add(fcurve);
            return fcurve;
        }
    }
}
