namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动作实现
    /// 对标 Blender animrig Action
    /// </summary>
    public class Action : IAction
    {
        private string _name = string.Empty;
        private readonly Guid _id;
        private readonly List<ILayer> _layers = new();
        private readonly List<ISlot> _slots = new();
        private double _frameStart;
        private double _frameEnd = 250.0;

        /// <summary>动作名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>动作标识符</summary>
        public Guid Id => _id;

        /// <summary>层列表</summary>
        public IReadOnlyList<ILayer> Layers => _layers;

        /// <summary>槽列表</summary>
        public IReadOnlyList<ISlot> Slots => _slots;

        /// <summary>帧范围起始</summary>
        public double FrameStart { get => _frameStart; set => _frameStart = value; }

        /// <summary>帧范围结束</summary>
        public double FrameEnd { get => _frameEnd; set => _frameEnd = value; }

        public Action()
        {
            _id = Guid.NewGuid();
        }

        public Action(string name)
        {
            _name = name ?? string.Empty;
            _id = Guid.NewGuid();
        }

        /// <summary>
        /// 添加层
        /// </summary>
        public ILayer AddLayer(string name)
        {
            var layer = new Layer(name);
            _layers.Add(layer);
            return layer;
        }

        /// <summary>
        /// 添加槽
        /// </summary>
        public ISlot AddSlot(string name)
        {
            var slot = new Slot(name);
            _slots.Add(slot);
            return slot;
        }

        /// <summary>
        /// 在指定帧处求值
        /// <para>★ [2026-07-04实现] 真实求值逻辑：</para>
        /// <para>1. 遍历所有非静音层（按声明顺序）</para>
        /// <para>2. 遍历每个层中在 frame 范围内且未静音的条带</para>
        /// <para>3. 将全局帧映射到条带局部帧：(frame - StartFrame - Offset) * Scale</para>
        /// <para>4. 对每个FCurve调用 Evaluate(localFrame) 求值</para>
        /// <para>5. 按 LayerBlendMode 和 Influence 合并相同 DataPath 的结果</para>
        /// </summary>
        /// <param name="frame">全局帧号</param>
        /// <returns>DataPath 到求值值的映射（空字典表示无动画数据或所有层被静音）</returns>
        public IReadOnlyDictionary<string, double> Evaluate(double frame)
        {
            var result = new Dictionary<string, double>();

            foreach (var layer in _layers)
            {
                if (layer.IsMuted) continue;

                foreach (var strip in layer.Strips)
                {
                    if (strip.Flags.HasFlag(StripFlags.Muted)) continue;
                    if (frame < strip.StartFrame || frame > strip.EndFrame) continue;

                    // 全局帧映射到条带局部帧
                    double localFrame = (frame - strip.StartFrame - strip.Offset) * strip.Scale;

                    foreach (var fcurve in strip.FCurves)
                    {
                        double value = fcurve.Evaluate(localFrame);
                        string dataPath = fcurve.DataPath;

                        if (!result.TryGetValue(dataPath, out double existing))
                        {
                            // 首次遇到该 DataPath：直接应用层影响权重
                            result[dataPath] = value * layer.Influence;
                        }
                        else
                        {
                            // 后续层：按 BlendMode 合并
                            result[dataPath] = BlendValues(existing, value, layer.BlendMode, layer.Influence);
                        }
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// 按层混合模式合并两个值
        /// </summary>
        private static double BlendValues(double baseValue, double layerValue, LayerBlendMode mode, double influence)
        {
            return mode switch
            {
                LayerBlendMode.Replace => layerValue * influence + baseValue * (1.0 - influence),
                LayerBlendMode.Overlay => baseValue * (1.0 - influence) + layerValue * influence,
                LayerBlendMode.Add => baseValue + layerValue * influence,
                LayerBlendMode.Subtract => baseValue - layerValue * influence,
                LayerBlendMode.Multiply => baseValue * (1.0 + (layerValue - 1.0) * influence),
                _ => layerValue
            };
        }
    }
}
