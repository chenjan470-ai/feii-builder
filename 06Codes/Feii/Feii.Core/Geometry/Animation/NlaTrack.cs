namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// NLA轨道实现
    /// 对标 Blender NlaTrack
    /// </summary>
    public class NlaTrack : INlaTrack
    {
        private string _name = string.Empty;
        private bool _isMuted;
        private bool _isLocked;
        private bool _isSelected;
        private readonly List<INlaStrip> _strips = new();

        /// <summary>轨道名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>是否静音</summary>
        public bool IsMuted { get => _isMuted; set => _isMuted = value; }

        /// <summary>是否锁定</summary>
        public bool IsLocked { get => _isLocked; set => _isLocked = value; }

        /// <summary>是否选中</summary>
        public bool IsSelected { get => _isSelected; set => _isSelected = value; }

        /// <summary>片段列表</summary>
        public IReadOnlyList<INlaStrip> Strips => _strips;

        public NlaTrack() { }

        public NlaTrack(string name)
        {
            _name = name ?? string.Empty;
        }

        /// <summary>
        /// 添加NLA片段
        /// </summary>
        public INlaStrip AddStrip(IAction action, double startFrame, double endFrame)
        {
            var strip = new NlaStrip(action, startFrame, endFrame);
            _strips.Add(strip);
            return strip;
        }

        /// <summary>
        /// 移除NLA片段
        /// </summary>
        public bool RemoveStrip(int index)
        {
            if (index < 0 || index >= _strips.Count) return false;
            _strips.RemoveAt(index);
            return true;
        }
    }
}
