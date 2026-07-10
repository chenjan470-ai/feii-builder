namespace Feii.Core.Geometry.Animation
{
    /// <summary>
    /// NLA轨道接口
    /// 对标 Blender NlaTrack
    /// </summary>
    public interface INlaTrack
    {
        /// <summary>轨道名称</summary>
        string Name { get; set; }

        /// <summary>是否静音</summary>
        bool IsMuted { get; set; }

        /// <summary>是否锁定</summary>
        bool IsLocked { get; set; }

        /// <summary>是否选中</summary>
        bool IsSelected { get; set; }

        /// <summary>片段列表</summary>
        IReadOnlyList<INlaStrip> Strips { get; }

        /// <summary>
        /// 添加NLA片段
        /// </summary>
        INlaStrip AddStrip(IAction action, double startFrame, double endFrame);

        /// <summary>
        /// 移除NLA片段
        /// </summary>
        bool RemoveStrip(int index);
    }
}
