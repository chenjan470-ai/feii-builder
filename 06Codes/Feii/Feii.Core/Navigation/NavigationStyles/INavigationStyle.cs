namespace Feii.Core.Navigation.NavigationStyles
{
    /// <summary>
    /// 导航模式类型枚举
    /// <para>参照 FreeCAD Navigation Style，支持多种导航模式切换。</para>
    /// </summary>
    public enum NavigationStyleType
    {
        /// <summary>Blender导航：中键旋转，Shift+中键平移，滚轮缩放</summary>
        Blender,
        /// <summary>CAD导航（默认）：中键平移，中键+左键旋转，滚轮缩放</summary>
        CAD,
        /// <summary>触屏手势导航</summary>
        Gesture,
        /// <summary>OpenCascade导航</summary>
        OpenCascade,
        /// <summary>Inventor导航</summary>
        Inventor,
        /// <summary>Revit导航</summary>
        Revit,
        /// <summary>TinkerCAD导航（简化操作）</summary>
        TinkerCAD,
        /// <summary>自定义导航</summary>
        Custom
    }

    /// <summary>
    /// 鼠标按钮枚举
    /// </summary>
    public enum NavigationMouseButton
    {
        /// <summary>无按钮</summary>
        None,
        /// <summary>左键</summary>
        Left,
        /// <summary>中键</summary>
        Middle,
        /// <summary>右键</summary>
        Right
    }

    /// <summary>
    /// 修饰键枚举（可组合使用）
    /// </summary>
    [Flags]
    public enum ModifierKeys
    {
        /// <summary>无修饰键</summary>
        None = 0,
        /// <summary>Shift键</summary>
        Shift = 1,
        /// <summary>Ctrl键</summary>
        Ctrl = 2,
        /// <summary>Alt键</summary>
        Alt = 4
    }

    /// <summary>
    /// 导航操作定义
    /// <para>描述一个导航操作（旋转/平移/缩放）的触发方式和描述。</para>
    /// </summary>
    public sealed class NavigationAction
    {
        /// <summary>触发操作的鼠标按钮</summary>
        public NavigationMouseButton Button { get; set; } = NavigationMouseButton.None;

        /// <summary>触发操作的修饰键组合</summary>
        public ModifierKeys Modifiers { get; set; } = ModifierKeys.None;

        /// <summary>操作描述（用于UI显示）</summary>
        public string Description { get; set; } = string.Empty;
    }

    /// <summary>
    /// 导航模式接口
    /// <para>参照 FreeCAD Navigation Style 设计。</para>
    /// <para>每种导航模式定义旋转、平移、缩放三种基本操作的触发方式。</para>
    /// </summary>
    public interface INavigationStyle
    {
        /// <summary>导航模式类型</summary>
        NavigationStyleType Type { get; }

        /// <summary>导航模式名称</summary>
        string Name { get; }

        /// <summary>是否激活</summary>
        bool IsActive { get; }

        /// <summary>旋转操作</summary>
        NavigationAction Rotate { get; }

        /// <summary>平移操作</summary>
        NavigationAction Pan { get; }

        /// <summary>缩放操作</summary>
        NavigationAction Zoom { get; }

        /// <summary>
        /// 激活此导航模式
        /// </summary>
        void Activate();

        /// <summary>
        /// 退出此导航模式
        /// </summary>
        void Deactivate();
    }
}
