namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 贝塞尔三元组实现
    /// 对标 Blender BezTriple
    /// 由控制点和左右控制柄定义的贝塞尔关键点
    /// </summary>
    public class BezTriple : IBezTriple
    {
        private (double Frame, double Value) _co;
        private (double Frame, double Value) _handleLeft;
        private (double Frame, double Value) _handleRight;
        private InterpolationType _interpolation;
        private KeyframeType _keyframeType;

        /// <summary>控制点位置（帧, 值）</summary>
        public (double Frame, double Value) Co { get => _co; set => _co = value; }

        /// <summary>左侧控制柄</summary>
        public (double Frame, double Value) HandleLeft { get => _handleLeft; set => _handleLeft = value; }

        /// <summary>右侧控制柄</summary>
        public (double Frame, double Value) HandleRight { get => _handleRight; set => _handleRight = value; }

        /// <summary>插值类型</summary>
        public InterpolationType Interpolation { get => _interpolation; set => _interpolation = value; }

        /// <summary>关键帧类型</summary>
        public KeyframeType KeyframeType { get => _keyframeType; set => _keyframeType = value; }

        public BezTriple()
        {
            _co = (0.0, 0.0);
            _handleLeft = (0.0, 0.0);
            _handleRight = (0.0, 0.0);
            _interpolation = InterpolationType.Bezier;
            _keyframeType = KeyframeType.Keyframe;
        }

        public BezTriple(double frame, double value)
        {
            _co = (frame, value);
            _handleLeft = (frame - 1.0, value);
            _handleRight = (frame + 1.0, value);
            _interpolation = InterpolationType.Bezier;
            _keyframeType = KeyframeType.Keyframe;
        }

        public BezTriple(double frame, double value, double handleLeftFrame, double handleLeftValue, double handleRightFrame, double handleRightValue)
        {
            _co = (frame, value);
            _handleLeft = (handleLeftFrame, handleLeftValue);
            _handleRight = (handleRightFrame, handleRightValue);
            _interpolation = InterpolationType.Bezier;
            _keyframeType = KeyframeType.Keyframe;
        }

        /// <summary>
        /// 自动计算控制柄（自动平滑）
        /// </summary>
        public void AutoHandles()
        {
            _handleLeft = (_co.Frame - 1.0, _co.Value);
            _handleRight = (_co.Frame + 1.0, _co.Value);
        }
    }
}
