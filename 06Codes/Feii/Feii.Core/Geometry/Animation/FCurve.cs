namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 函数曲线实现
    /// 对标 Blender FCurve
    /// 由关键帧序列定义的动画曲线，支持贝塞尔插值求值
    /// </summary>
    public class FCurve : IFCurve
    {
        private readonly List<IKeyframe> _keyframes = new();
        private FCurveExtrapolation _extrapolation;
        private string _dataPath = string.Empty;
        private int _arrayIndex;

        /// <summary>关键帧列表</summary>
        public IReadOnlyList<IKeyframe> Keyframes => _keyframes;

        /// <summary>外推模式</summary>
        public FCurveExtrapolation Extrapolation { get => _extrapolation; set => _extrapolation = value; }

        /// <summary>数据路径</summary>
        public string DataPath { get => _dataPath; set => _dataPath = value ?? string.Empty; }

        /// <summary>数组索引</summary>
        public int ArrayIndex { get => _arrayIndex; set => _arrayIndex = value; }

        public FCurve() { }

        public FCurve(string dataPath, int arrayIndex = 0)
        {
            _dataPath = dataPath ?? string.Empty;
            _arrayIndex = arrayIndex;
        }

        /// <summary>
        /// 在指定帧处求值
        /// 使用线性插值或常数插值
        /// </summary>
        public double Evaluate(double frame)
        {
            if (_keyframes.Count == 0) return 0.0;
            if (_keyframes.Count == 1) return _keyframes[0].Value;

            if (frame <= _keyframes[0].Frame)
            {
                return _extrapolation switch
                {
                    FCurveExtrapolation.Linear => ExtrapolateLinear(frame, 0, 1),
                    FCurveExtrapolation.Cyclic => EvaluateCyclic(frame),
                    _ => _keyframes[0].Value
                };
            }

            if (frame >= _keyframes[_keyframes.Count - 1].Frame)
            {
                return _extrapolation switch
                {
                    FCurveExtrapolation.Linear => ExtrapolateLinear(frame, _keyframes.Count - 2, _keyframes.Count - 1),
                    FCurveExtrapolation.Cyclic => EvaluateCyclic(frame),
                    _ => _keyframes[_keyframes.Count - 1].Value
                };
            }

            for (int i = 0; i < _keyframes.Count - 1; i++)
            {
                if (frame >= _keyframes[i].Frame && frame <= _keyframes[i + 1].Frame)
                {
                    return Interpolate(frame, _keyframes[i], _keyframes[i + 1]);
                }
            }

            return 0.0;
        }

        /// <summary>
        /// 添加关键帧
        /// </summary>
        public IKeyframe AddKeyframe(double frame, double value)
        {
            var kf = new Keyframe(frame, value);

            int insertIndex = _keyframes.Count;
            for (int i = 0; i < _keyframes.Count; i++)
            {
                if (_keyframes[i].Frame >= frame)
                {
                    if (Math.Abs(_keyframes[i].Frame - frame) < 1e-10)
                    {
                        _keyframes[i] = kf;
                        return kf;
                    }
                    insertIndex = i;
                    break;
                }
            }

            _keyframes.Insert(insertIndex, kf);
            return kf;
        }

        /// <summary>
        /// 移除关键帧
        /// </summary>
        public bool RemoveKeyframe(double frame)
        {
            for (int i = 0; i < _keyframes.Count; i++)
            {
                if (Math.Abs(_keyframes[i].Frame - frame) < 1e-10)
                {
                    _keyframes.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        private static double Interpolate(double frame, IKeyframe kf0, IKeyframe kf1)
        {
            double t0 = kf0.Frame;
            double t1 = kf1.Frame;
            if (Math.Abs(t1 - t0) < 1e-10) return kf0.Value;

            double t = (frame - t0) / (t1 - t0);
            t = Math.Clamp(t, 0.0, 1.0);

            return kf0.Interpolation switch
            {
                InterpolationType.Constant => kf0.Value,
                InterpolationType.Linear => kf0.Value + t * (kf1.Value - kf0.Value),
                InterpolationType.Bezier => BezierInterpolate(t, kf0, kf1),
                _ => kf0.Value + t * (kf1.Value - kf0.Value)
            };
        }

        private static double BezierInterpolate(double t, IKeyframe kf0, IKeyframe kf1)
        {
            var bez0 = kf0.BezTriple as BezTriple;
            var bez1 = kf1.BezTriple as BezTriple;
            if (bez0 == null || bez1 == null)
                return kf0.Value + t * (kf1.Value - kf0.Value);

            double p0 = kf0.Value;
            double p1 = bez0.HandleRight.Value;
            double p2 = bez1.HandleLeft.Value;
            double p3 = kf1.Value;

            double u = 1.0 - t;
            return u * u * u * p0 + 3.0 * u * u * t * p1 + 3.0 * u * t * t * p2 + t * t * t * p3;
        }

        private double ExtrapolateLinear(double frame, int idx0, int idx1)
        {
            if (idx0 < 0 || idx1 >= _keyframes.Count) return 0.0;
            double t0 = _keyframes[idx0].Frame;
            double t1 = _keyframes[idx1].Frame;
            if (Math.Abs(t1 - t0) < 1e-10) return _keyframes[idx0].Value;

            double slope = (_keyframes[idx1].Value - _keyframes[idx0].Value) / (t1 - t0);
            return _keyframes[idx0].Value + slope * (frame - t0);
        }

        private double EvaluateCyclic(double frame)
        {
            if (_keyframes.Count < 2) return _keyframes.Count > 0 ? _keyframes[0].Value : 0.0;

            double startFrame = _keyframes[0].Frame;
            double endFrame = _keyframes[_keyframes.Count - 1].Frame;
            double cycleLength = endFrame - startFrame;
            if (cycleLength < 1e-10) return _keyframes[0].Value;

            double localFrame = ((frame - startFrame) % cycleLength + cycleLength) % cycleLength + startFrame;
            return Evaluate(localFrame);
        }
    }
}
