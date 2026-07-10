namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画层实现
    /// 对标 Blender animrig Layer
    /// </summary>
    public class Layer : ILayer
    {
        private string _name = string.Empty;
        private LayerBlendMode _blendMode;
        private double _influence = 1.0;
        private bool _isMuted;
        private bool _isSelected;
        private readonly List<IStrip> _strips = new();

        /// <summary>层名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>层混合模式</summary>
        public LayerBlendMode BlendMode { get => _blendMode; set => _blendMode = value; }

        /// <summary>层影响权重（0~1）</summary>
        public double Influence { get => _influence; set => _influence = Math.Clamp(value, 0.0, 1.0); }

        /// <summary>是否静音</summary>
        public bool IsMuted { get => _isMuted; set => _isMuted = value; }

        /// <summary>是否选中</summary>
        public bool IsSelected { get => _isSelected; set => _isSelected = value; }

        /// <summary>条带列表</summary>
        public IReadOnlyList<IStrip> Strips => _strips;

        public Layer() { }

        public Layer(string name, LayerBlendMode blendMode = LayerBlendMode.Replace)
        {
            _name = name ?? string.Empty;
            _blendMode = blendMode;
        }

        /// <summary>
        /// 添加条带
        /// </summary>
        public IStrip AddStrip(string name, double startFrame, double endFrame)
        {
            var strip = new Strip(name, startFrame, endFrame);
            _strips.Add(strip);
            return strip;
        }

        /// <summary>
        /// 移除条带
        /// </summary>
        public bool RemoveStrip(int index)
        {
            if (index < 0 || index >= _strips.Count) return false;
            _strips.RemoveAt(index);
            return true;
        }
    }
}
