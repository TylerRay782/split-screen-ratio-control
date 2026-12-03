using System.Runtime.InteropServices;
using SnapProbe;

namespace SplitRatio;

static class Desktop
{
    const uint GaRoot = 2;
    const uint MonitorDefaultToNearest = 2;
    const int DwmwaExtendedFrameBounds = 9;
    const int DwmwaCloaked = 14;
    const int DwmwaBackdrop = 38;
    const int DwmwaDarkMode = 20;
    const uint SwpShowWindow = 0x0040;
    const uint SwpNoActivate = 0x0010;
    const int SwShowNa = 8;
    const int SwMinimize = 6;
    const int SwRestore = 9;
    const int GwlExStyle = -20;
    const int WsExTopmost = 0x00000008;

    public static void EnableDpi() => SetProcessDpiAwarenessContext((nint)(-4));

    public static nint Foreground() => GetForegroundWindow();

    public static bool TryWorkAreaAtCursor(out WindowBox work)
    {
        var point = default(POINT);
        if (!GetCursorPos(out point))
        {
            work = default;
            return false;
        }

        var monitor = MonitorFromPoint(point, MonitorDefaultToNearest);
        return TryMonitorWork(monitor, out work);
    }

    public static bool TryWorkArea(WindowBox box, out WindowBox work)
    {
        var rect = ToRect(box);
        var monitor = MonitorFromRect(ref rect, MonitorDefaultToNearest);
        return TryMonitorWork(monitor, out work);
    }

    public static List<WindowFacts> TopLevel()
    {
        var found = new List<WindowFacts>();
        EnumWindows((hwnd, _) =>
        {
            if (TryRead(hwnd, out var facts))
                found.Add(facts);
            return true;
        }, 0);
        return found;
    }

    public static bool TryRead(nint hwnd, out WindowFacts facts)
    {
        facts = default;
        if (hwnd == 0 || !IsWindow(hwnd) || GetAncestor(hwnd, GaRoot) != hwnd)
            return false;
        if (!GetWindowRect(hwnd, out var windowRect))
            return false;

        var placement = new WINDOWPLACEMENT { length = Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (!GetWindowPlacement(hwnd, ref placement))
            return false;

        facts = new WindowFacts(
            hwnd,
            IsWindowVisible(hwnd) && !IsCloaked(hwnd),
            IsIconic(hwnd),
            ToBox(windowRect),
            TryExtendedFrame(hwnd),
            ToBox(placement.rcNormalPosition),
            placement.showCmd,
            IsTopmost(hwnd));
        return true;
    }

    public static void Fit(nint hwnd, WindowBox target)
    {
        Move(hwnd, target);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            DwmFlush();
            if (!TryRead(hwnd, out var facts))
                return;

            var frame = facts.Outer;
            if (frame == target)
                return;

            var window = facts.GetWindowRect;
            var next = new WindowBox(
                window.Left + (target.Left - frame.Left),
                window.Top + (target.Top - frame.Top),
                window.Right + (target.Right - frame.Right),
                window.Bottom + (target.Bottom - frame.Bottom));
            if (next.Width <= 0 || next.Height <= 0 || next == window)
                return;

            Move(hwnd, next);
        }
    }

    public static void Minimize(nint hwnd) => ShowWindow(hwnd, SwMinimize);

    public static void Restore(nint hwnd) => ShowWindow(hwnd, SwRestore);

    public static void ApplyBackdrop(nint hwnd)
    {
        var backdrop = 3;
        var dark = 1;
        DwmSetWindowAttribute(hwnd, DwmwaBackdrop, ref backdrop, sizeof(int));
        DwmSetWindowAttribute(hwnd, DwmwaDarkMode, ref dark, sizeof(int));
        var margins = new MARGINS { Left = -1, Right = -1, Top = -1, Bottom = -1 };
        DwmExtendFrameIntoClientArea(hwnd, ref margins);
    }

    static void Move(nint hwnd, WindowBox box)
    {
        if (box.Width <= 0 || box.Height <= 0)
            return;
        SetWindowPos(hwnd, 0, box.Left, box.Top, box.Width, box.Height, SwpShowWindow | SwpNoActivate);
        ShowWindow(hwnd, SwShowNa);
    }

    static WindowBox? TryExtendedFrame(nint hwnd)
    {
        if (DwmGetWindowAttributeRect(hwnd, DwmwaExtendedFrameBounds, out var rect, Marshal.SizeOf<RECT>()) != 0)
            return null;
        var box = ToBox(rect);
        return box.Width > 0 && box.Height > 0 ? box : null;
    }

    static bool IsCloaked(nint hwnd) =>
        DwmGetWindowAttributeInt(hwnd, DwmwaCloaked, out var cloaked, sizeof(int)) == 0 && cloaked != 0;

    static bool IsTopmost(nint hwnd) => (GetWindowLongPtr(hwnd, GwlExStyle) & WsExTopmost) != 0;

    static bool TryMonitorWork(nint monitor, out WindowBox work)
    {
        var info = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (monitor == 0 || !GetMonitorInfoW(monitor, ref info))
        {
            work = default;
            return false;
        }

        work = ToBox(info.rcWork);
        return work.Width > 0 && work.Height > 0;
    }

    static WindowBox ToBox(RECT rect) => new(rect.Left, rect.Top, rect.Right, rect.Bottom);

    static RECT ToRect(WindowBox box) => new()
    {
        Left = box.Left,
        Top = box.Top,
        Right = box.Right,
        Bottom = box.Bottom,
    };

    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(nint value);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT point);
    [DllImport("user32.dll")] static extern nint MonitorFromPoint(POINT point, uint flags);
    [DllImport("user32.dll")] static extern nint MonitorFromRect(ref RECT rect, uint flags);
    [DllImport("user32.dll")] static extern bool GetMonitorInfoW(nint monitor, ref MONITORINFO info);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);
    [DllImport("user32.dll")] static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] static extern nint GetAncestor(nint hwnd, uint flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(nint hwnd, out RECT rect);
    [DllImport("user32.dll")] static extern bool GetWindowPlacement(nint hwnd, ref WINDOWPLACEMENT placement);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hwnd, int command);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmGetWindowAttributeRect(nint hwnd, int attribute, out RECT value, int size);
    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")] static extern int DwmGetWindowAttributeInt(nint hwnd, int attribute, out int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd, int attribute, ref int value, int size);
    [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(nint hwnd, ref MARGINS margins);
    [DllImport("dwmapi.dll")] static extern int DwmFlush();

    delegate bool EnumWindowsProc(nint hwnd, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct WINDOWPLACEMENT
    {
        public int length;
        public int flags;
        public int showCmd;
        public POINT ptMinPosition;
        public POINT ptMaxPosition;
        public RECT rcNormalPosition;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MARGINS
    {
        public int Left;
        public int Right;
        public int Top;
        public int Bottom;
    }
}
