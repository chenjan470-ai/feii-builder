namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画槽实现
    /// 对标 Blender animrig Slot
    /// </summary>
    public class Slot : ISlot
    {
        private string _name = string.Empty;
        private SlotType _slotType;
        private readonly Guid _id;
        private readonly List<IFCurve> _curves = new();

        /// <summary>槽名称</summary>
        public string Name { get => _name; set => _name = value ?? string.Empty; }

        /// <summary>槽类型</summary>
        public SlotType SlotType { get => _slotType; set => _slotType = value; }

        /// <summary>槽标识符</summary>
        public Guid Id => _id;

        /// <summary>函数曲线列表</summary>
        public IReadOnlyList<IFCurve> Curves => _curves;

        public Slot()
        {
            _id = Guid.NewGuid();
        }

        public Slot(string name, SlotType slotType = SlotType.Action)
        {
            _name = name ?? string.Empty;
            _slotType = slotType;
            _id = Guid.NewGuid();
        }

        /// <summary>
        /// 添加函数曲线
        /// </summary>
        public IFCurve AddCurve(string dataPath, int arrayIndex = 0)
        {
            var curve = new FCurve(dataPath, arrayIndex);
            _curves.Add(curve);
            return curve;
        }

        /// <summary>
        /// 移除函数曲线
        /// </summary>
        public bool RemoveCurve(string dataPath, int arrayIndex)
        {
            for (int i = 0; i < _curves.Count; i++)
            {
                if (_curves[i].DataPath == dataPath && _curves[i].ArrayIndex == arrayIndex)
                {
                    _curves.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }
    }
}
