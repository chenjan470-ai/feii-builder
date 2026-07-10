namespace Feii.Shared.Dpi
{

    /// <summary>
    /// DPI感知服务接口，提供系统DPI查询、用户UI缩放和逻辑/物理像素转换
    /// </summary>
    /// <remarks>
    /// <see cref="ScaleFactor"/> 仅反映系统DPI缩放（用于物理像素级操作，如视口渲染分辨率）；
    /// <see cref="EffectiveScaleFactor"/> 为系统DPI与用户缩放的合成因子（用于UI布局尺寸缩放）。
    /// </remarks>
    public interface IDpiAwarenessService
    {
        /// <summary>主显示器DPI</summary>
        float PrimaryDpi { get; }

        /// <summary>系统DPI缩放因子（= PrimaryDpi / 96.0f），仅用于物理像素级操作</summary>
        float ScaleFactor { get; }

        /// <summary>用户UI缩放因子（默认1.0f，范围0.5f~3.0f）</summary>
        float UserScaleFactor { get; }

        /// <summary>有效缩放因子（= ScaleFactor × UserScaleFactor），用于UI布局尺寸缩放</summary>
        /// <remarks>
        /// ★ [S1-4] 此值通过事件驱动机制反映主窗口当前所在显示器的DPI：
        /// 主窗口跨显示器移动触发 <c>NativeWindow.OnDpiChanged</c>，
        /// 进而调用 <see cref="UpdatePrimaryDpi"/> 更新 <see cref="PrimaryDpi"/>，
        /// 使 <see cref="EffectiveScaleFactor"/> 自动反映新显示器DPI。
        /// 需要查询非主窗口DPI时，请使用 <see cref="GetWindowDpi"/> 显式查询。
        /// </remarks>
        float EffectiveScaleFactor { get; }

        /// <summary>获取指定窗口的DPI</summary>
        /// <param name="windowHandle">窗口句柄</param>
        /// <returns>窗口DPI值</returns>
        float GetWindowDpi(IntPtr windowHandle);

        /// <summary>获取指定屏幕坐标处的DPI</summary>
        /// <param name="x">屏幕X坐标</param>
        /// <param name="y">屏幕Y坐标</param>
        /// <returns>该坐标处的DPI值</returns>
        float GetDpiAtPoint(int x, int y);

        /// <summary>逻辑像素转物理像素（使用指定DPI）</summary>
        /// <param name="logicalPixels">逻辑像素值</param>
        /// <param name="dpi">目标DPI</param>
        /// <returns>物理像素值</returns>
        int LogicalToPhysical(float logicalPixels, float dpi);

        /// <summary>物理像素转逻辑像素（使用指定DPI）</summary>
        /// <param name="physicalPixels">物理像素值</param>
        /// <param name="dpi">源DPI</param>
        /// <returns>逻辑像素值</returns>
        float PhysicalToLogical(int physicalPixels, float dpi);

        /// <summary>逻辑像素转物理像素（使用主DPI，不含用户缩放）</summary>
        /// <param name="logicalPixels">逻辑像素值</param>
        /// <returns>物理像素值</returns>
        float ToPhysicalPixels(float logicalPixels);

        /// <summary>物理像素转逻辑像素（使用主DPI，不含用户缩放）</summary>
        /// <param name="physicalPixels">物理像素值</param>
        /// <returns>逻辑像素值</returns>
        float ToLogicalPixels(float physicalPixels);

        /// <summary>更新主显示器DPI值（窗口跨显示器移动时调用）</summary>
        /// <param name="newDpi">新的DPI值</param>
        void UpdatePrimaryDpi(float newDpi);

        /// <summary>
        /// 设置用户UI缩放因子，触发 <see cref="DpiScaleChanged"/> 事件以通知UI重布局
        /// </summary>
        /// <param name="factor">用户缩放因子，自动限制在0.5f~3.0f范围内</param>
        void SetUserScaleFactor(float factor);

        /// <summary>系统DPI变更事件（窗口跨显示器移动时触发）</summary>
        event EventHandler<DpiChangedEventArgs> DpiChanged;

        /// <summary>有效缩放因子变更事件（系统DPI或用户缩放变化时触发，参数为新的EffectiveScaleFactor）</summary>
        event Action<float> DpiScaleChanged;
    }

}
