namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// NLA片段实现
    /// 对标 Blender NlaStrip
    /// </summary>
    public class NlaStrip : INlaStrip
    {
        private string _name = string.Empty;
        private IAction? _action;
        private double _startFrame;
        private double _endFrame;
        private NlaBlendMode _blendMode;
        private bool _isMuted;
        private bool _isLocked;
        private double _actionFrameStart;
        private double _actionFrameEnd;

        /// <summary>片段名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>关联动作</summary>
        public IAction? Action { get => _action; set => _action = value; }

        /// <summary>起始帧</summary>
        public double StartFrame { get => _startFrame; set => _startFrame = value; }

        /// <summary>结束帧</summary>
        public double EndFrame { get => _endFrame; set => _endFrame = value; }

        /// <summary>混合模式</summary>
        public NlaBlendMode BlendMode { get => _blendMode; set => _blendMode = value; }

        /// <summary>是否静音</summary>
        public bool IsMuted { get => _isMuted; set => _isMuted = value; }

        /// <summary>是否锁定</summary>
        public bool IsLocked { get => _isLocked; set => _isLocked = value; }

        /// <summary>动作重映射起始帧</summary>
        public double ActionFrameStart { get => _actionFrameStart; set => _actionFrameStart = value; }

        /// <summary>动作重映射结束帧</summary>
        public double ActionFrameEnd { get => _actionFrameEnd; set => _actionFrameEnd = value; }

        public NlaStrip() { }

        public NlaStrip(IAction action, double startFrame, double endFrame)
        {
            _action = action;
            _startFrame = startFrame;
            _endFrame = endFrame;
            _actionFrameStart = action.FrameStart;
            _actionFrameEnd = action.FrameEnd;
            _blendMode = NlaBlendMode.Replace;
        }

        /// <summary>
        /// 在指定帧处求值
        /// 将全局帧映射到动作帧，然后调用动作求值
        /// </summary>
        public void Evaluate(double frame)
        {
            if (_isMuted || _action == null) return;
            if (frame < _startFrame || frame > _endFrame) return;

            double stripLength = _endFrame - _startFrame;
            double actionLength = _actionFrameEnd - _actionFrameStart;
            if (stripLength < 1e-10 || actionLength < 1e-10) return;

            double localT = (frame - _startFrame) / stripLength;
            double actionFrame = _actionFrameStart + localT * actionLength;

            _action.Evaluate(actionFrame);
        }
    }
}
