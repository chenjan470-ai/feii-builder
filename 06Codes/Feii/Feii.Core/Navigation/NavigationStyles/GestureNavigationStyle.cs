namespace Feii.Core.Navigation.NavigationStyles
{
    /// <summary>
    /// 触屏手势导航模式
    /// <para>参照 FreeCAD Gesture Navigation，支持触屏和鼠标操作。</para>
    /// <para>单指拖动旋转，双指拖动平移，双指捏合缩放。</para>
    /// </summary>
    public sealed class GestureNavigationStyle : INavigationStyle
    {
        private bool _isActive;

        /// <summary>导航模式类型</summary>
        public NavigationStyleType Type => NavigationStyleType.Gesture;

        /// <summary>导航模式名称</summary>
        public string Name => "Gesture";

        /// <summary>是否激活</summary>
        public bool IsActive => _isActive;

        /// <summary>旋转操作：左键拖动</summary>
        public NavigationAction Rotate => new()
        {
            Button = NavigationMouseButton.Left,
            Modifiers = ModifierKeys.None,
            Description = "左键拖动旋转"
        };

        /// <summary>平移操作：右键拖动</summary>
        public NavigationAction Pan => new()
        {
            Button = NavigationMouseButton.Right,
            Modifiers = ModifierKeys.None,
            Description = "右键拖动平移"
        };

        /// <summary>缩放操作：滚轮</summary>
        public NavigationAction Zoom => new()
        {
            Button = NavigationMouseButton.Middle,
            Modifiers = ModifierKeys.None,
            Description = "滚轮缩放"
        };

        /// <summary>
        /// 激活触屏手势导航模式
        /// </summary>
        public void Activate()
        {
            _isActive = true;
        }

        /// <summary>
        /// 退出触屏手势导航模式
        /// </summary>
        public void Deactivate()
        {
            _isActive = false;
        }
    }
}
