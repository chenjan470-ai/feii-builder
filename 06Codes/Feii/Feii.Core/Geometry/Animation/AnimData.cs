namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画数据
    /// 对标 Blender AnimData
    /// 包含动作、NLA轨道和驱动器的完整动画数据
    /// </summary>
    public class AnimData
    {
        private IAction? _action;
        private ISlot? _actionSlot;
        private readonly List<INlaTrack> _nlaTracks = new();
        private readonly List<IDriver> _drivers = new();

        /// <summary>当前动作</summary>
        public IAction? Action { get => _action; set => _action = value; }

        /// <summary>动作槽</summary>
        public ISlot? ActionSlot { get => _actionSlot; set => _actionSlot = value; }

        /// <summary>NLA轨道列表</summary>
        public List<INlaTrack> NlaTracks => _nlaTracks;

        /// <summary>驱动器列表</summary>
        public List<IDriver> Drivers => _drivers;

        public AnimData() { }

        /// <summary>
        /// 添加NLA轨道
        /// </summary>
        public INlaTrack AddNlaTrack(string name)
        {
            var track = new NlaTrack(name);
            _nlaTracks.Add(track);
            return track;
        }

        /// <summary>
        /// 添加驱动器
        /// </summary>
        public IDriver AddDriver(DriverType driverType = DriverType.Average)
        {
            var driver = new Driver(driverType);
            _drivers.Add(driver);
            return driver;
        }

        /// <summary>
        /// 在指定帧处求值
        /// 先求值NLA轨道，再叠加当前动作
        /// </summary>
        public void Evaluate(double frame)
        {
            foreach (var track in _nlaTracks)
            {
                if (track.IsMuted) continue;
                foreach (var strip in track.Strips)
                {
                    strip.Evaluate(frame);
                }
            }

            _action?.Evaluate(frame);
        }
    }
}
