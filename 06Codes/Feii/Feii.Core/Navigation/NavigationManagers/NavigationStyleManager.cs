using Feii.Core.Navigation.NavigationStyles;

namespace Feii.Core.Navigation.NavigationManagers
{
    /// <summary>
    /// 导航模式管理器
    /// <para>参照 FreeCAD 多导航模式设计，管理导航模式的注册和切换。</para>
    /// <para>默认注册 Blender、CAD、Gesture 三种导航模式，默认使用 CAD 模式。</para>
    /// </summary>
    public sealed class NavigationStyleManager
    {
        private readonly Dictionary<NavigationStyleType, INavigationStyle> _styles = [];
        private NavigationStyleType _currentStyle = NavigationStyleType.CAD;

        /// <summary>
        /// 导航模式切换事件
        /// </summary>
        public event EventHandler<NavigationStyleChangedEventArgs>? NavigationStyleChanged;

        /// <summary>
        /// 初始化导航模式管理器
        /// <para>注册内置导航模式：Blender、CAD（默认）、Gesture。</para>
        /// </summary>
        public NavigationStyleManager()
        {
            _styles[NavigationStyleType.Blender] = new BlenderNavigationStyle();
            _styles[NavigationStyleType.CAD] = new CADNavigationStyle();
            _styles[NavigationStyleType.Gesture] = new GestureNavigationStyle();
        }

        /// <summary>当前导航模式类型</summary>
        public NavigationStyleType CurrentStyle => _currentStyle;

        /// <summary>
        /// 当前导航模式实例
        /// </summary>
        /// <exception cref="InvalidOperationException">当前模式未注册</exception>
        public INavigationStyle CurrentNavigationStyle
        {
            get
            {
                if (_styles.TryGetValue(_currentStyle, out var style))
                    return style;
                throw new InvalidOperationException($"导航模式 {_currentStyle} 未注册");
            }
        }

        /// <summary>
        /// 注册自定义导航模式
        /// </summary>
        /// <param name="style">导航模式实例</param>
        /// <exception cref="ArgumentNullException">style 为 null</exception>
        public void RegisterStyle(INavigationStyle style)
        {
            ArgumentNullException.ThrowIfNull(style);
            _styles[style.Type] = style;
        }

        /// <summary>
        /// 切换导航模式
        /// <para>停用旧模式、激活新模式，并触发切换事件。</para>
        /// </summary>
        /// <param name="style">目标导航模式类型</param>
        /// <returns>切换成功返回 true；目标模式未注册时返回 false</returns>
        public bool SwitchStyle(NavigationStyleType style)
        {
            if (!_styles.TryGetValue(style, out var newStyle))
                return false;

            if (_currentStyle == style)
                return true;

            var previousStyle = _currentStyle;

            // 停用旧模式
            if (_styles.TryGetValue(previousStyle, out var oldStyle))
                oldStyle.Deactivate();

            // 激活新模式
            newStyle.Activate();
            _currentStyle = style;

            NavigationStyleChanged?.Invoke(this, new NavigationStyleChangedEventArgs(previousStyle, style));
            return true;
        }

        /// <summary>
        /// 获取所有已注册的导航模式类型
        /// </summary>
        /// <returns>已注册模式类型的只读列表</returns>
        public IReadOnlyList<NavigationStyleType> GetRegisteredStyles()
        {
            return [.. _styles.Keys];
        }

        /// <summary>
        /// 获取指定类型的导航模式
        /// </summary>
        /// <param name="style">导航模式类型</param>
        /// <returns>导航模式实例；未注册时返回 null</returns>
        public INavigationStyle? GetStyle(NavigationStyleType style)
        {
            return _styles.TryGetValue(style, out var s) ? s : null;
        }
    }

    /// <summary>
    /// 导航模式切换事件参数
    /// </summary>
    public sealed class NavigationStyleChangedEventArgs : EventArgs
    {
        /// <summary>切换前的导航模式</summary>
        public NavigationStyleType PreviousStyle { get; }

        /// <summary>切换后的导航模式</summary>
        public NavigationStyleType NewStyle { get; }

        /// <summary>
        /// 初始化导航模式切换事件参数
        /// </summary>
        /// <param name="previousStyle">切换前的导航模式</param>
        /// <param name="newStyle">切换后的导航模式</param>
        public NavigationStyleChangedEventArgs(NavigationStyleType previousStyle, NavigationStyleType newStyle)
        {
            PreviousStyle = previousStyle;
            NewStyle = newStyle;
        }
    }
}
