using System.Runtime.InteropServices;

namespace SplitRatio;

static class CheckWindows
{
    const uint WsPopup = 0x80000000;
    const uint WsVisible = 0x10000000;
    const uint WsOverlappedWindow = 0x00CF0000;
    const uint ExToolWindow = 0x00000080;
    const uint ExNoActivate = 0x08000000;
    const uint ExTopmost = 0x00000008;
    const uint SwpShowWindow = 0x0040;
    const uint SwpNoActivate = 0x0010;
    const int SwShowNa = 8;

    public static (nint Left, nint Right) CreatePair()
    {
        var left = CreatePopup("CheckLeft");
        try
        {
            return (left, CreatePopup("CheckRight"));
        }
        catch
        {
            Destroy(left);
            throw;
        }
    }

    public static nint CreatePopup(string title)
    {
        var hwnd = CreateWindowExW(
            0,
            "Static",
            title,
            WsOverlappedWindow | WsVisible,
            0,
            0,
            100,
            100,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException("CreateWindowEx failed for " + title);
        ShowWindow(hwnd, SwShowNa);
        return hwnd;
    }

    public static nint CreateTopmostPopup(WindowBox box)
    {
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate | ExTopmost,
            "Static",
            "CheckPin",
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
            throw new InvalidOperationException("CreateWindowEx failed for the topmost popup");
        if (!SetWindowPos(hwnd, new nint(-1), box.Left, box.Top, box.Width, box.Height, SwpShowWindow | SwpNoActivate))
            throw new InvalidOperationException("SetWindowPos failed for the topmost popup");
        ShowWindow(hwnd, SwShowNa);
        return hwnd;
    }

    public static nint CreateMessageWindow()
    {
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate,
            "Static",
            "CheckHotkey",
            WsPopup,
            0,
            0,
            0,
            0,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException("CreateWindowEx failed for hotkey registration");
        return hwnd;
    }

    public static void PlaceHorizontal(nint left, nint right, WindowBox work, double ratio)
    {
        var split = work.Left + (int)Math.Round(ratio * work.Width, MidpointRounding.AwayFromZero);
        Desktop.Fit(left, new WindowBox(work.Left, work.Top, split, work.Bottom));
        Desktop.Fit(right, new WindowBox(split, work.Top, work.Right, work.Bottom));
    }

    public static void PlaceVertical(nint top, nint bottom, WindowBox work, double ratio)
    {
        var split = work.Top + (int)Math.Round(ratio * work.Height, MidpointRounding.AwayFromZero);
        Desktop.Fit(top, new WindowBox(work.Left, work.Top, work.Right, split));
        Desktop.Fit(bottom, new WindowBox(work.Left, split, work.Right, work.Bottom));
    }

    public static void Destroy(nint hwnd)
    {
        if (hwnd != 0)
            DestroyWindow(hwnd);
    }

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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern nint GetModuleHandleW(string? moduleName);
}
