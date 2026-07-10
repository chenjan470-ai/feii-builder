namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// 动画槽接口
    /// 对标 Blender animrig Slot
    /// </summary>
    public interface ISlot
    {
        /// <summary>槽名称</summary>
        string Name { get; set; }

        /// <summary>槽类型</summary>
        SlotType SlotType { get; set; }

        /// <summary>槽标识符</summary>
        Guid Id { get; }

        /// <summary>函数曲线列表</summary>
        IReadOnlyList<IFCurve> Curves { get; }

        /// <summary>
        /// 添加函数曲线
        /// </summary>
        IFCurve AddCurve(string dataPath, int arrayIndex = 0);

        /// <summary>
        /// 移除函数曲线
        /// </summary>
        bool RemoveCurve(string dataPath, int arrayIndex);
    }
}
