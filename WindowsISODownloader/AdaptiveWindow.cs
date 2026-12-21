using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
namespace WindowsISODownloader;
internal static class AdaptiveWindow
{
    [StructLayout(LayoutKind.Sequential)] private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Auto)] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    public static void Attach(Window window, double initialWidth = 1300, double initialHeight = 850,
        double minimumWidth = 720, double minimumHeight = 450, bool centerOwner = false)
    {
        HwndSource? source = null;
        Rect? lastArea = null;
        double lastDpiScale = 0;
        DispatcherOperation? pendingFit = null;
        void Fit(bool initial)
        {
            if (window.WindowState != WindowState.Normal) return;
            var area = SystemParameters.WorkArea;
            var handle = new WindowInteropHelper(window).Handle;
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (source?.CompositionTarget != null && GetMonitorInfo(MonitorFromWindow(handle, 2), ref info))
            {
                var transform = source.CompositionTarget.TransformFromDevice;
                var topLeft = transform.Transform(new Point(info.Work.Left, info.Work.Top));
                var bottomRight = transform.Transform(new Point(info.Work.Right, info.Work.Bottom));
                area = new Rect(topLeft, bottomRight);
            }
            // Work area excludes taskbars; WPF coordinates are DIPs.
            var availableWidth = Math.Max(1, area.Width - 24);
            var availableHeight = Math.Max(1, area.Height - 24);
            var dpiScale = source?.CompositionTarget?.TransformToDevice.M11 ?? 1;
            var displayChanged = lastArea != area || Math.Abs(lastDpiScale - dpiScale) > 0.001;
            // Do not reapply Width/Height/Left/Top after ordinary drag or resize.
            // Only initial positioning and a real monitor/DPI/work-area change may fit.
            if (!initial && !displayChanged) return;
            var minWidth = Math.Min(minimumWidth, availableWidth);
            var minHeight = Math.Min(minimumHeight, availableHeight);
            window.MinWidth = minWidth;
            window.MinHeight = minHeight;
            var desiredWidth = initial ? Math.Min(initialWidth, availableWidth) : Math.Clamp(window.ActualWidth, minWidth, availableWidth);
            var desiredHeight = initial ? Math.Min(initialHeight, availableHeight) : Math.Clamp(window.ActualHeight, minHeight, availableHeight);
            if (Math.Abs(window.ActualWidth - desiredWidth) > 0.5 || initial) window.Width = desiredWidth;
            if (Math.Abs(window.ActualHeight - desiredHeight) > 0.5 || initial) window.Height = desiredHeight;
            if (initial)
            {
                var center = centerOwner && window.Owner is { IsLoaded: true } owner
                    ? new Point(owner.Left + owner.ActualWidth / 2, owner.Top + owner.ActualHeight / 2)
                    : new Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
                window.Left = Math.Clamp(center.X - desiredWidth / 2, area.Left, Math.Max(area.Left, area.Right - desiredWidth));
                window.Top = Math.Clamp(center.Y - desiredHeight / 2, area.Top, Math.Max(area.Top, area.Bottom - desiredHeight));
            }
            else
            {
                // Preserve the user's placement unless a monitor transition leaves
                // the window outside the new monitor's work area.
                double newLeft = Math.Clamp(window.Left, area.Left, Math.Max(area.Left, area.Right - desiredWidth));
                double newTop = Math.Clamp(window.Top, area.Top, Math.Max(area.Top, area.Bottom - desiredHeight));
                if (Math.Abs(window.Left - newLeft) > 0.5) window.Left = newLeft;
                if (Math.Abs(window.Top - newTop) > 0.5) window.Top = newTop;
            }
            lastArea = area;
            lastDpiScale = dpiScale;
        }
        IntPtr Hook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // DPI, monitor/work-area changes, and the end of a move/resize operation.
            if (message is 0x02E0 or 0x007E or 0x001A or 0x0232)
            {
                pendingFit?.Abort();
                pendingFit = window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Fit(false)));
            }
            return IntPtr.Zero;
        }
        window.SourceInitialized += (_, _) =>
        {
            source = HwndSource.FromHwnd(new WindowInteropHelper(window).Handle);
            source?.AddHook(Hook);
        };
        window.Loaded += (_, _) => Fit(true);
        window.StateChanged += (_, _) => { if (window.WindowState == WindowState.Normal) window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() => Fit(false))); };
        window.Closed += (_, _) => { pendingFit?.Abort(); source?.RemoveHook(Hook); };
    }
}
