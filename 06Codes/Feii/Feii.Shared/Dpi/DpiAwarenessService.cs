using Feii.Shared.Logging;
using IPlatformInfo = Feii.Shared.Platforms.IPlatformInfo;
using PInterop = Feii.Shared.Platforms.PlatformInterop;

namespace Feii.Shared.Dpi
{

    /// <summary>
    /// DPI感知服务实现类，提供DPI查询和逻辑/物理像素转换
    /// </summary>
    public sealed class DpiAwarenessService : IDpiAwarenessService
    {
        private static readonly ILogger _logger = LoggerFactory.GetStaticLogger(nameof(DpiAwarenessService));
        private readonly IPlatformInfo _platformInfo;
        private float _primaryDpi = 96.0f;
        private float _userScaleFactor = 1.0f;
        private readonly object _lock = new();

        /// <summary>主显示器DPI</summary>
        public float PrimaryDpi
        {
            get
            {
                lock (_lock) { return _primaryDpi; }
            }
        }

        /// <summary>系统DPI缩放因子（= PrimaryDpi / 96.0f）</summary>
        public float ScaleFactor
        {
            get
            {
                lock (_lock) { return _primaryDpi / 96.0f; }
            }
        }

        /// <summary>用户UI缩放因子</summary>
        public float UserScaleFactor
        {
            get
            {
                lock (_lock) { return _userScaleFactor; }
            }
        }

        /// <summary>有效缩放因子（= ScaleFactor × UserScaleFactor），用于UI布局尺寸缩放</summary>
        /// <remarks>
        /// ★ [S1-4] 此值通过事件驱动机制反映主窗口当前所在显示器的DPI：
        /// 主窗口跨显示器移动触发 <c>NativeWindow.OnDpiChanged</c>，
        /// 进而调用 <see cref="UpdatePrimaryDpi"/> 更新 <see cref="PrimaryDpi"/>。
        /// </remarks>
        public float EffectiveScaleFactor
        {
            get
            {
                lock (_lock) { return (_primaryDpi / 96.0f) * _userScaleFactor; }
            }
        }

        /// <summary>DPI变更事件</summary>
        public event EventHandler<DpiChangedEventArgs>? DpiChanged;

        public event Action<float>? DpiScaleChanged;

        /// <summary>
        /// 初始化DPI感知服务
        /// </summary>
        /// <param name="platformInfo">平台信息</param>
        public DpiAwarenessService(IPlatformInfo platformInfo)
        {
#if DEBUG
            _logger.LogDebug("[DpiAwarenessService] 初始化开始...");
#endif

            _platformInfo = platformInfo;
            _primaryDpi = DetectPrimaryDpi();

#if DEBUG
            _logger.LogDebug($"[DpiAwarenessService] 初始化完成，PrimaryDpi={_primaryDpi}");
#endif
        }

        /// <summary>
        /// 获取指定窗口的DPI
        /// </summary>
        /// <param name="windowHandle">窗口句柄</param>
        /// <returns>窗口DPI值</returns>
        public float GetWindowDpi(IntPtr windowHandle)
        {
            if (windowHandle == IntPtr.Zero)
                return _primaryDpi;

            return _platformInfo.Platform switch
            {
                Feii.Shared.Platforms.Platform.Windows => GetWindowsWindowDpi(windowHandle),
                Feii.Shared.Platforms.Platform.macOS => 96.0f,
                Feii.Shared.Platforms.Platform.Linux => 96.0f,
                _ => 96.0f
            };
        }

        /// <summary>
        /// 获取指定屏幕坐标处的DPI
        /// </summary>
        /// <param name="x">屏幕X坐标</param>
        /// <param name="y">屏幕Y坐标</param>
        /// <returns>该坐标处的DPI值</returns>
        public float GetDpiAtPoint(int x, int y)
        {
            return _platformInfo.Platform switch
            {
                Feii.Shared.Platforms.Platform.Windows => GetWindowsDpiAtPoint(x, y),
                Feii.Shared.Platforms.Platform.macOS => 96.0f,
                Feii.Shared.Platforms.Platform.Linux => 96.0f,
                _ => 96.0f
            };
        }

        /// <summary>
        /// 逻辑像素转物理像素
        /// </summary>
        /// <param name="logicalPixels">逻辑像素值</param>
        /// <param name="dpi">目标DPI</param>
        /// <returns>物理像素值</returns>
        public int LogicalToPhysical(float logicalPixels, float dpi)
        {
            return (int)(logicalPixels * dpi / 96.0f);
        }

        /// <summary>
        /// 物理像素转逻辑像素
        /// </summary>
        /// <param name="physicalPixels">物理像素值</param>
        /// <param name="dpi">源DPI</param>
        /// <returns>逻辑像素值</returns>
        public float PhysicalToLogical(int physicalPixels, float dpi)
        {
            return physicalPixels * 96.0f / dpi;
        }

        public float ToPhysicalPixels(float logicalPixels)
        {
            return logicalPixels * ScaleFactor;
        }

        public float ToLogicalPixels(float physicalPixels)
        {
            return ScaleFactor > 0 ? physicalPixels / ScaleFactor : physicalPixels;
        }

        /// <summary>
        /// 更新主显示器DPI值
        /// </summary>
        /// <param name="newDpi">新的DPI值</param>
        public void UpdatePrimaryDpi(float newDpi)
        {
            float oldDpi;
            float oldEffective;
            float newEffective;
            lock (_lock)
            {
                oldDpi = _primaryDpi;
                oldEffective = (oldDpi / 96.0f) * _userScaleFactor;
                _primaryDpi = newDpi;
                newEffective = (newDpi / 96.0f) * _userScaleFactor;
            }

            // 系统DPI变化时触发DpiChanged事件
            if (Math.Abs(oldDpi - newDpi) > 0.01f)
            {
                DpiChanged?.Invoke(this, new DpiChangedEventArgs(oldDpi, newDpi));
            }

            // 有效缩放因子变化时触发DpiScaleChanged事件（通知UI重布局）
            if (Math.Abs(oldEffective - newEffective) > 0.01f)
            {
                DpiScaleChanged?.Invoke(newEffective);
            }
        }

        /// <summary>
        /// 设置用户UI缩放因子
        /// </summary>
        /// <param name="factor">用户缩放因子，自动限制在0.5f~3.0f范围内</param>
        public void SetUserScaleFactor(float factor)
        {
            var clampedFactor = Math.Clamp(factor, 0.5f, 3.0f);
            float oldEffective;
            float newEffective;
            lock (_lock)
            {
                oldEffective = (_primaryDpi / 96.0f) * _userScaleFactor;
                _userScaleFactor = clampedFactor;
                newEffective = (_primaryDpi / 96.0f) * _userScaleFactor;
            }

            if (Math.Abs(oldEffective - newEffective) > 0.01f)
            {
                DpiScaleChanged?.Invoke(newEffective);
            }
        }

        private float DetectPrimaryDpi()
        {
            return _platformInfo.Platform switch
            {
                Feii.Shared.Platforms.Platform.Windows => DetectWindowsPrimaryDpi(),
                Feii.Shared.Platforms.Platform.macOS => 96.0f,
                Feii.Shared.Platforms.Platform.Linux => 96.0f,
                _ => 96.0f
            };
        }

    #if WINDOWS
        private static float DetectWindowsPrimaryDpi()
        {
            // 优先使用 MonitorFromPoint + GetDpiForMonitor（窗口级API，多显示器场景准确）
            // 启动时尚无窗口，使用坐标(0,0) + MONITOR_DEFAULTTOPRIMARY 获取主显示器句柄
            try
            {
                var primaryMonitor = PInterop.MonitorFromPoint(
                    new PInterop.POINT { X = 0, Y = 0 },
                    1 /* MONITOR_DEFAULTTOPRIMARY */);
                if (primaryMonitor != IntPtr.Zero)
                {
                    uint dpiX = 96, dpiY = 96;
                    int hr = PInterop.GetDpiForMonitor(primaryMonitor, 0, ref dpiX, ref dpiY);
                    if (hr == 0 && dpiX > 0)
                        return dpiX;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarn($"[DpiAwarenessService] MonitorFromPoint+GetDpiForMonitor 失败: {ex.Message}");
            }

            // 降级到 GetDeviceCaps（系统级API，仅返回主显示器DC的DPI）
            try
            {
                using var hdc = PInterop.GetDeviceContext(IntPtr.Zero);
                if (!hdc.IsInvalid)
                {
                    int dpiX = PInterop.GetDeviceCaps(hdc.DangerousGetHandle(), 88);
                    if (dpiX > 0)
                        return dpiX;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarn($"[DpiAwarenessService] GetDeviceCaps 降级查询失败: {ex.Message}");
            }
            return 96.0f;
        }

        private static float GetWindowsWindowDpi(IntPtr windowHandle)
        {
            try
            {
                uint dpi = PInterop.GetDpiForWindow(windowHandle);
                if (dpi > 0)
                    return dpi;
            }
            catch (Exception ex)
            {
                _logger.LogWarn($"[DpiAwarenessService] GetDpiForWindow(0x{windowHandle:X}) 失败: {ex.Message}");
            }
            return 96.0f;
        }

        private static float GetWindowsDpiAtPoint(int x, int y)
        {
            try
            {
                var monitor = PInterop.MonitorFromPoint(new PInterop.POINT { X = x, Y = y }, 2);
                if (monitor != IntPtr.Zero)
                {
                    uint dpiX = 96;
                    uint dpiY = 96;
                    int hr = PInterop.GetDpiForMonitor(monitor, 0, ref dpiX, ref dpiY);
                    if (hr == 0 && dpiX > 0)
                        return dpiX;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarn($"[DpiAwarenessService] GetDpiAtPoint({x},{y}) 失败: {ex.Message}");
            }
            return 96.0f;
        }
    #else
        private static float DetectWindowsPrimaryDpi() => 96.0f;
        private static float GetWindowsWindowDpi(IntPtr windowHandle) => 96.0f;
        private static float GetWindowsDpiAtPoint(int x, int y) => 96.0f;
    #endif
    }

}
