namespace Feii.Core.Navigation.NavigationStyles
{
    /// <summary>
    /// CAD导航模式
    /// <para>参照 FreeCAD CAD Navigation 和传统CAD软件操作方式。</para>
    /// <para>中键旋转，Shift+中键平移，滚轮缩放。左键用于选择物体。此为默认导航模式。</para>
    /// </summary>
    public sealed class CADNavigationStyle : INavigationStyle
    {
        private bool _isActive;

        /// <summary>导航模式类型</summary>
        public NavigationStyleType Type => NavigationStyleType.CAD;

        /// <summary>导航模式名称</summary>
        public string Name => "CAD";

        /// <summary>是否激活</summary>
        public bool IsActive => _isActive;

        /// <summary>旋转操作：中键+左键拖动</summary>
        public NavigationAction Rotate => new()
        {
            Button = NavigationMouseButton.Middle,
            Modifiers = ModifierKeys.Ctrl,
            Description = "Ctrl+中键拖动旋转"
        };

        /// <summary>平移操作：中键拖动</summary>
        public NavigationAction Pan => new()
        {
            Button = NavigationMouseButton.Middle,
            Modifiers = ModifierKeys.None,
            Description = "中键拖动平移"
        };

        /// <summary>缩放操作：滚轮</summary>
        public NavigationAction Zoom => new()
        {
            Button = NavigationMouseButton.Middle,
            Modifiers = ModifierKeys.None,
            Description = "滚轮缩放"
        };

        /// <summary>
        /// 激活CAD导航模式
        /// </summary>
        public void Activate()
        {
            _isActive = true;
        }

        /// <summary>
        /// 退出CAD导航模式
        /// </summary>
        public void Deactivate()
        {
            _isActive = false;
        }
    }
}
