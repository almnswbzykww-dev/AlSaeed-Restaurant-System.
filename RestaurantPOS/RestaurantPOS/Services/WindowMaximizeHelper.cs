using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace RestaurantPOS.Services;

/// <summary>
/// Prevents custom WindowStyle="None" + WindowChrome windows from flickering,
/// overflowing the taskbar, or mis-sizing across DPI scales when maximized.
/// </summary>
public static class WindowMaximizeHelper
{
    private const int MsgGetMinMaxInfo = 0x0024;
    private const uint MonitorDefaultToNearest = 0x00000002;

    public static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) =>
        {
            ClampNormalSizeToWorkArea(window);
            var handle = new WindowInteropHelper(window).Handle;
            if (handle == IntPtr.Zero) return;
            var source = HwndSource.FromHwnd(handle);
            source?.AddHook((IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled) =>
            {
                if (msg == MsgGetMinMaxInfo)
                {
                    WmGetMinMaxInfo(window, hwnd, lParam);
                    handled = true;
                }
                return IntPtr.Zero;
            });
        };

        window.StateChanged += (_, _) =>
        {
            if (window.WindowState == WindowState.Normal)
            {
                ClampNormalSizeToWorkArea(window);
            }
        };
    }

    private static void ClampNormalSizeToWorkArea(Window window)
    {
        var work = SystemParameters.WorkArea;
        if (work.Width <= 0 || work.Height <= 0) return;

        if (window.MinWidth > work.Width - 20)
            window.MinWidth = Math.Max(640, work.Width - 20);
        if (window.MinHeight > work.Height - 20)
            window.MinHeight = Math.Max(480, work.Height - 20);

        if (window.WindowState == WindowState.Normal)
        {
            if (window.Width >= work.Width - 16)
                window.Width = Math.Max(window.MinWidth, work.Width - 60);
            if (window.Height >= work.Height - 16)
                window.Height = Math.Max(window.MinHeight, work.Height - 50);

            if (window.Left < work.Left || window.Left + window.Width > work.Right)
                window.Left = work.Left + Math.Max(0, (work.Width - window.Width) / 2);
            if (window.Top < work.Top || window.Top + window.Height > work.Bottom)
                window.Top = work.Top + Math.Max(0, (work.Height - window.Height) / 2);
        }
    }

    private static void WmGetMinMaxInfo(Window window, IntPtr hwnd, IntPtr lParam)
    {
        var mmi = Marshal.PtrToStructure<MINMAXINFO>(lParam);
        var monitor = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (monitor != IntPtr.Zero)
        {
            var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
            if (GetMonitorInfo(monitor, ref monitorInfo))
            {
                var workArea = monitorInfo.rcWork;
                var monitorArea = monitorInfo.rcMonitor;
                mmi.ptMaxPosition.X = Math.Abs(workArea.Left - monitorArea.Left);
                mmi.ptMaxPosition.Y = Math.Abs(workArea.Top - monitorArea.Top);
                mmi.ptMaxSize.X = Math.Abs(workArea.Right - workArea.Left);
                mmi.ptMaxSize.Y = Math.Abs(workArea.Bottom - workArea.Top);

                var source = PresentationSource.FromVisual(window);
                double dpiX = source?.CompositionTarget?.TransformToDevice.M11 ?? 1.0;
                double dpiY = source?.CompositionTarget?.TransformToDevice.M22 ?? 1.0;

                if (window.MinWidth > 0)
                    mmi.ptMinTrackSize.X = Math.Min(mmi.ptMaxSize.X, (int)Math.Ceiling(window.MinWidth * dpiX));
                if (window.MinHeight > 0)
                    mmi.ptMinTrackSize.Y = Math.Min(mmi.ptMaxSize.Y, (int)Math.Ceiling(window.MinHeight * dpiY));
            }
        }
        Marshal.StructureToPtr(mmi, lParam, true);
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT ptReserved;
        public POINT ptMaxSize;
        public POINT ptMaxPosition;
        public POINT ptMinTrackSize;
        public POINT ptMaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public int dwFlags;
    }
}
