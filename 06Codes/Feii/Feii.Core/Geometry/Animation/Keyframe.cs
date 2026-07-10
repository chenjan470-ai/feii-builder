namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 关键帧实现
    /// 对标 Blender Keyframe
    /// </summary>
    public class Keyframe : IKeyframe
    {
        private double _frame;
        private double _value;
        private InterpolationType _interpolation;
        private KeyframeType _keyframeType;
        private readonly BezTriple _bezTriple;

        /// <summary>帧位置</summary>
        public double Frame { get => _frame; set => _frame = value; }

        /// <summary>关键帧值</summary>
        public double Value { get => _value; set => _value = value; }

        /// <summary>插值类型</summary>
        public InterpolationType Interpolation { get => _interpolation; set => _interpolation = value; }

        /// <summary>关键帧类型</summary>
        public KeyframeType KeyframeType { get => _keyframeType; set => _keyframeType = value; }

        /// <summary>贝塞尔三元组</summary>
        public IBezTriple BezTriple => _bezTriple;

        public Keyframe()
        {
            _frame = 0.0;
            _value = 0.0;
            _interpolation = InterpolationType.Bezier;
            _keyframeType = KeyframeType.Keyframe;
            _bezTriple = new BezTriple();
        }

        public Keyframe(double frame, double value)
        {
            _frame = frame;
            _value = value;
            _interpolation = InterpolationType.Bezier;
            _keyframeType = KeyframeType.Keyframe;
            _bezTriple = new BezTriple(frame, value);
        }

        public Keyframe(double frame, double value, InterpolationType interpolation)
        {
            _frame = frame;
            _value = value;
            _interpolation = interpolation;
            _keyframeType = KeyframeType.Keyframe;
            _bezTriple = new BezTriple(frame, value);
        }
    }
}
