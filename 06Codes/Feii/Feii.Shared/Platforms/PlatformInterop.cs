using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace Feii.Shared.Platforms
{
    /// <summary>
    /// 系统度量枚举，对应 Win32 GetSystemMetrics 参数
    /// </summary>
    public enum SystemMetric
    {
        CxScreen = 0,
        CyScreen = 1,
        CxVScroll = 2,
        CyHScroll = 3,
        CyCaption = 4,
        CxBorder = 5,
        CyBorder = 6,
        CxFixedFrame = 7,
        CyFixedFrame = 8,

        /// <summary>SM_REMOTESESSION=0x1000，非0表示当前会话为远程桌面(RDP)</summary>
        RemoteSession = 0x1000,
    }

    /// <summary>
    /// 平台互操作封装，提供常用系统原生调用的跨平台抽象
    /// </summary>
    public static partial class PlatformInterop
    {
#if WINDOWS
        private static partial class NativeMethods
        {
            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial uint GetDpiForWindow(IntPtr hWnd);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial int GetSystemMetrics(int nIndex);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial IntPtr GetDC(IntPtr hWnd);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial int ReleaseDC(IntPtr hWnd, IntPtr hDC);

            [LibraryImport("gdi32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial int GetDeviceCaps(IntPtr hdc, int index);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial IntPtr MonitorFromPoint(POINT pt, int dwFlags);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            public static partial IntPtr MonitorFromRect(ref RECT lprc, int dwFlags);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static partial bool GetMonitorInfoW(IntPtr hMonitor, ref MONITORINFOEXW info);

            [LibraryImport("user32.dll")]
            [SupportedOSPlatform("windows")]
            [return: MarshalAs(UnmanagedType.Bool)]
            public static partial bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip, MonitorEnumProc lpfnEnum, IntPtr dwData);

            [LibraryImport("shcore.dll")]
            [SupportedOSPlatform("windows")]
            public static partial int GetDpiForMonitor(IntPtr hmonitor, int dpiType, ref uint dpiX, ref uint dpiY);
        }

        /// <summary>EnumDisplayMonitors 回调委托</summary>
        /// <returns>继续枚举返回 true，停止枚举返回 false</returns>
        public delegate bool MonitorEnumProc(IntPtr hMonitor, IntPtr hdcMonitor, ref RECT lprcMonitor, IntPtr dwData);

        [StructLayout(LayoutKind.Sequential)]
        public struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        /// <summary>MONITORINFOEXW 结构体，包含显示器信息</summary>
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct MONITORINFOEXW
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string szDevice;
        }

        /// <summary>MONITORINFOF_PRIMARY 常量，表示主显示器</summary>
        [SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Win32 API 标准命名")]
        public const uint MONITORINFOF_PRIMARY = 1;

        /// <summary>MONITOR_DEFAULTTONEAREST 常量</summary>
        [SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Win32 API 标准命名")]
        public const int MONITOR_DEFAULTTONEAREST = 2;

        /// <summary>MONITOR_DEFAULTTOPRIMARY 常量</summary>
        [SuppressMessage("Naming", "CA1707:Identifiers should not contain underscores", Justification = "Win32 API 标准命名")]
        public const int MONITOR_DEFAULTTOPRIMARY = 1;

        /// <summary>
        /// 设备上下文安全句柄，释放时自动调用 ReleaseDC
        /// </summary>
        public sealed class SafeDcHandle : SafeHandle
        {
            private readonly IntPtr _ownerHwnd;

            public SafeDcHandle(IntPtr ownerHwnd, IntPtr hDC) : base(IntPtr.Zero, true)
            {
                _ownerHwnd = ownerHwnd;
                SetHandle(hDC);
            }

            public override bool IsInvalid => handle == IntPtr.Zero;

            protected override bool ReleaseHandle()
            {
                return NativeMethods.ReleaseDC(_ownerHwnd, handle) == 1;
            }
        }
#endif

        /// <summary>
        /// 获取指定窗口的 DPI 值，非 Windows 平台返回默认值 96
        /// </summary>
        public static uint GetDpiForWindow(IntPtr hWnd)
        {
#if WINDOWS
            return NativeMethods.GetDpiForWindow(hWnd);
#else
            return 96;
#endif
        }

        /// <summary>
        /// 获取系统度量值，非 Windows 平台返回 0
        /// </summary>
        public static int GetSystemMetrics(SystemMetric metric)
        {
#if WINDOWS
            return NativeMethods.GetSystemMetrics((int)metric);
#else
            return 0;
#endif
        }

#if WINDOWS
        /// <summary>
        /// 获取指定窗口的设备上下文，返回安全句柄
        /// </summary>
        [SupportedOSPlatform("windows")]
        public static SafeDcHandle GetDeviceContext(IntPtr hWnd)
        {
            var hDC = NativeMethods.GetDC(hWnd);
            return new SafeDcHandle(hWnd, hDC);
        }

        /// <summary>
        /// 获取设备上下文的设备能力值
        /// </summary>
        [SupportedOSPlatform("windows")]
        public static int GetDeviceCaps(IntPtr hdc, int index)
        {
            return NativeMethods.GetDeviceCaps(hdc, index);
        }

        /// <summary>
        /// 根据屏幕坐标点获取显示器句柄
        /// </summary>
        [SupportedOSPlatform("windows")]
        public static IntPtr MonitorFromPoint(POINT pt, int dwFlags)
        {
            return NativeMethods.MonitorFromPoint(pt, dwFlags);
        }

        /// <summary>
        /// 获取指定显示器的DPI值
        /// </summary>
        [SupportedOSPlatform("windows")]
        public static int GetDpiForMonitor(IntPtr hmonitor, int dpiType, ref uint dpiX, ref uint dpiY)
        {
            return NativeMethods.GetDpiForMonitor(hmonitor, dpiType, ref dpiX, ref dpiY);
        }

        /// <summary>
        /// 根据屏幕矩形获取显示器句柄
        /// </summary>
        /// <param name="rect">屏幕矩形</param>
        /// <param name="dwFlags">查找标志</param>
        /// <returns>显示器句柄</returns>
        [SupportedOSPlatform("windows")]
        public static IntPtr MonitorFromRect(ref RECT rect, int dwFlags)
        {
            return NativeMethods.MonitorFromRect(ref rect, dwFlags);
        }

        /// <summary>
        /// 获取指定显示器的详细信息
        /// </summary>
        /// <param name="hMonitor">显示器句柄</param>
        /// <param name="info">接收显示器信息的结构体</param>
        /// <returns>是否成功获取</returns>
        [SupportedOSPlatform("windows")]
        public static bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEXW info)
        {
            info.cbSize = Marshal.SizeOf<MONITORINFOEXW>();
            return NativeMethods.GetMonitorInfoW(hMonitor, ref info);
        }

        /// <summary>
        /// 枚举所有显示器
        /// </summary>
        /// <param name="callback">枚举回调</param>
        /// <returns>是否成功枚举</returns>
        [SupportedOSPlatform("windows")]
        public static bool EnumDisplayMonitors(MonitorEnumProc callback)
        {
            return NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, callback, IntPtr.Zero);
        }
#endif
    }
}
