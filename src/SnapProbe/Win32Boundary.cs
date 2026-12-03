using System.Runtime.InteropServices;

namespace SnapProbe;

static class Win32
{
    const uint EventMoveSizeStart = 0x000A;
    const uint EventMoveSizeEnd = 0x000B;
    const uint EventLocationChange = 0x800B;
    const int ObjIdWindow = 0;
    const int ChildIdSelf = 0;
    const uint GaRoot = 2;
    const uint MonitorDefaultToPrimary = 1;
    const uint MonitorDefaultToNearest = 2;
    const uint WinEventOutOfContext = 0;
    const uint WmQuit = 0x0012;
    const uint PmNoRemove = 0;
    const uint PmRemove = 1;
    const int DwmwaExtendedFrameBounds = 9;
    const int DwmwaCloaked = 14;
    const uint WsPopup = 0x80000000;
    const uint ExToolWindow = 0x00000080;
    const uint ExNoActivate = 0x08000000;
    const uint SwpShowWindow = 0x0040;
    const uint SwpNoActivate = 0x0010;
    const int SwShowNa = 8;
    const int GwlExStyle = -20;
    const int WsExTopmost = 0x00000008;

    static Action<string, nint>? _onEvent;
    static WinEventProc? _winEventProc;

    public static void EnableDpiAwareness()
    {
        SetProcessDpiAwarenessContext((nint)(-4));
    }

    public static uint CurrentThreadId => GetCurrentThreadId();

    public static WindowBox PrimaryWorkArea()
    {
        var monitor = MonitorFromPoint(new POINT(), MonitorDefaultToPrimary);
        if (monitor == 0 || !TryMonitorWork(monitor, out var work))
            throw new InvalidOperationException("读不到主屏幕工作区");

        return work;
    }

    public static bool TryWorkArea(WindowBox box, out WindowBox work)
    {
        var rect = ToRect(box);
        var monitor = MonitorFromRect(ref rect, MonitorDefaultToNearest);
        if (monitor == 0)
        {
            work = default;
            return false;
        }

        return TryMonitorWork(monitor, out work);
    }

    public static bool IsTopLevelWindow(nint hwnd) =>
        hwnd != 0 && IsWindow(hwnd) && GetAncestor(hwnd, GaRoot) == hwnd;

    public static bool TryRead(nint hwnd, out WindowFacts facts)
    {
        facts = default;
        if (!IsTopLevelWindow(hwnd) || !GetWindowRect(hwnd, out var windowRect))
            return false;

        var placement = new WINDOWPLACEMENT { length = Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (!GetWindowPlacement(hwnd, ref placement))
            return false;

        facts = new WindowFacts(
            (long)hwnd,
            IsWindowVisible(hwnd) && !IsCloaked(hwnd),
            IsIconic(hwnd),
            ToBox(windowRect),
            TryExtendedFrame(hwnd),
            ToBox(placement.rcNormalPosition),
            placement.showCmd,
            IsTopmost(hwnd));
        return true;
    }

    public static List<nint> TopLevelHandles()
    {
        var handles = new List<nint>();
        EnumWindows((hwnd, _) =>
        {
            if (IsTopLevelWindow(hwnd))
                handles.Add(hwnd);
            return true;
        }, 0);
        return handles;
    }

    public static nint CreateTopmostPopup(WindowBox box)
    {
        const uint exTopmost = 0x00000008;
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate | exTopmost,
            "Static",
            "SnapProbePin",
            WsPopup,
            box.Left,
            box.Top,
            box.Width,
            box.Height,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException(Win32Message("CreateWindowEx"));
        if (!SetWindowPos(hwnd, new nint(-1), box.Left, box.Top, box.Width, box.Height, SwpShowWindow | SwpNoActivate))
            throw new InvalidOperationException(Win32Message("SetWindowPos"));
        ShowWindow(hwnd, SwShowNa);
        return hwnd;
    }

    public static (nint Left, nint Right) CreatePair()
    {
        var left = CreatePopup();
        try
        {
            var right = CreatePopup();
            return (left, right);
        }
        catch
        {
            Destroy(left);
            throw;
        }
    }

    public static void PlaceHorizontal(nint left, nint right, WindowBox work, Ratio ratio)
    {
        var split = ratio.Scale(work.Width);
        if (split <= 0 || split >= work.Width)
            throw new InvalidOperationException($"分割像素 {split} 不在工作区宽度 {work.Width} 之内");

        Fit(left, new WindowBox(work.Left, work.Top, work.Left + split, work.Bottom));
        Fit(right, new WindowBox(work.Left + split, work.Top, work.Right, work.Bottom));
    }

    public static void Destroy(nint hwnd)
    {
        if (hwnd != 0)
            DestroyWindow(hwnd);
    }

    public static nint[] InstallHooks(Action<string, nint> onEvent)
    {
        _onEvent = onEvent;
        _winEventProc = OnWinEvent;
        uint[] events = [EventMoveSizeStart, EventMoveSizeEnd, EventLocationChange];
        var hooks = new nint[events.Length];
        for (var i = 0; i < events.Length; i++)
        {
            hooks[i] = SetWinEventHook(events[i], events[i], 0, _winEventProc, 0, 0, WinEventOutOfContext);
            if (hooks[i] != 0)
                continue;

            var error = Marshal.GetLastWin32Error();
            Unhook(hooks);
            throw new InvalidOperationException($"SetWinEventHook 失败，事件 0x{events[i]:X4}，Win32 错误 {error}");
        }

        return hooks;
    }

    public static void Unhook(nint[] hooks)
    {
        foreach (var hook in hooks)
        {
            if (hook != 0)
                UnhookWinEvent(hook);
        }
    }

    public static void EnsureMessageQueue()
    {
        PeekMessage(out _, 0, 0, 0, PmNoRemove);
    }

    public static int PumpUntilQuit()
    {
        while (true)
        {
            var status = GetMessage(out var message, 0, 0, 0);
            if (status == 0)
                return 0;
            if (status < 0)
                throw new InvalidOperationException(Win32Message("GetMessage"));

            TranslateMessage(ref message);
            DispatchMessage(ref message);
        }
    }

    public static void RequestQuit(uint threadId)
    {
        PostThreadMessage(threadId, WmQuit, 0, 0);
    }

    static void Fit(nint hwnd, WindowBox target)
    {
        Move(hwnd, target);
        for (var attempt = 0; attempt < 5; attempt++)
        {
            Settle();
            if (!TryRead(hwnd, out var facts))
                throw new InvalidOperationException("读不到刚摆好的窗口");

            var frame = facts.Outer;
            if (frame == target)
                return;

            var window = facts.GetWindowRect;
            var next = new WindowBox(
                window.Left + (target.Left - frame.Left),
                window.Top + (target.Top - frame.Top),
                window.Right + (target.Right - frame.Right),
                window.Bottom + (target.Bottom - frame.Bottom));
            if (next == window)
                return;

            Move(hwnd, next);
        }
    }

    static void Move(nint hwnd, WindowBox box)
    {
        if (box.Width <= 0 || box.Height <= 0)
            throw new InvalidOperationException($"窗口尺寸无效 {box.Width}x{box.Height}");
        if (!SetWindowPos(hwnd, 0, box.Left, box.Top, box.Width, box.Height, SwpShowWindow | SwpNoActivate))
            throw new InvalidOperationException(Win32Message("SetWindowPos"));

        ShowWindow(hwnd, SwShowNa);
    }

    static void Settle()
    {
        DwmFlush();
        var drained = 0;
        while (drained < 32 && PeekMessage(out var message, 0, 0, 0, PmRemove))
        {
            TranslateMessage(ref message);
            DispatchMessage(ref message);
            drained++;
        }
    }

    static nint CreatePopup()
    {
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate,
            "Static",
            "SnapProbe",
            WsPopup,
            0,
            0,
            100,
            100,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException(Win32Message("CreateWindowEx"));

        return hwnd;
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
        if (!GetMonitorInfoW(monitor, ref info))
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

    static string? EventName(uint eventType) => eventType switch
    {
        EventMoveSizeStart => "EVENT_SYSTEM_MOVESIZESTART",
        EventMoveSizeEnd => "EVENT_SYSTEM_MOVESIZEEND",
        EventLocationChange => "EVENT_OBJECT_LOCATIONCHANGE",
        _ => null,
    };

    static void OnWinEvent(
        nint hook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint eventThread,
        uint eventTime)
    {
        if (idObject != ObjIdWindow || idChild != ChildIdSelf || hwnd == 0)
            return;
        if (EventName(eventType) is not string name || !IsTopLevelWindow(hwnd))
            return;

        _onEvent?.Invoke(name, hwnd);
    }

    static string Win32Message(string action) =>
        $"{action} 失败，Win32 错误 {Marshal.GetLastWin32Error()}";

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    delegate void WinEventProc(
        nint hWinEventHook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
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
    struct MSG
    {
        public nint hwnd;
        public uint message;
        public nint wParam;
        public nint lParam;
        public uint time;
        public POINT pt;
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
    struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    static extern bool SetProcessDpiAwarenessContext(nint value);

    [DllImport("user32.dll")]
    static extern nint MonitorFromPoint(POINT pt, uint flags);

    [DllImport("user32.dll")]
    static extern nint MonitorFromRect(ref RECT rect, uint flags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern bool GetMonitorInfoW(nint monitor, ref MONITORINFO info);

    [DllImport("user32.dll")]
    static extern bool IsWindow(nint hwnd);

    [DllImport("user32.dll")]
    static extern nint GetAncestor(nint hwnd, uint flags);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowRect(nint hwnd, out RECT rect);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowPlacement(nint hwnd, ref WINDOWPLACEMENT placement);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint hwnd);

    [DllImport("user32.dll")]
    static extern bool IsIconic(nint hwnd);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr(nint hwnd, int index);

    [DllImport("user32.dll")]
    static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern nint CreateWindowExW(
        uint exStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint param);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool DestroyWindow(nint hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(nint hwnd, nint insertAfter, int x, int y, int width, int height, uint flags);

    [DllImport("user32.dll")]
    static extern bool ShowWindow(nint hwnd, int command);

    [DllImport("user32.dll", SetLastError = true)]
    static extern nint SetWinEventHook(
        uint eventMin,
        uint eventMax,
        nint module,
        WinEventProc callback,
        uint processId,
        uint threadId,
        uint flags);

    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hook);

    [DllImport("user32.dll", SetLastError = true)]
    static extern int GetMessage(out MSG message, nint hwnd, uint min, uint max);

    [DllImport("user32.dll")]
    static extern bool PeekMessage(out MSG message, nint hwnd, uint min, uint max, uint remove);

    [DllImport("user32.dll")]
    static extern bool TranslateMessage(ref MSG message);

    [DllImport("user32.dll")]
    static extern nint DispatchMessage(ref MSG message);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool PostThreadMessage(uint threadId, uint message, nint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern nint GetModuleHandleW(string? moduleName);

    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    static extern int DwmGetWindowAttributeRect(nint hwnd, int attribute, out RECT rect, int size);

    [DllImport("dwmapi.dll", EntryPoint = "DwmGetWindowAttribute")]
    static extern int DwmGetWindowAttributeInt(nint hwnd, int attribute, out int value, int size);

    [DllImport("dwmapi.dll")]
    static extern int DwmFlush();
}
