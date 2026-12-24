using System.Runtime.InteropServices;

namespace SplitRatio;

static class Hotkeys
{
    public const int Modifiers = 0x0003;
    public const int NoRepeat = 0x4000;
    public const int LastId = 11;

    public static int VirtualKey(int index) => index switch
    {
        9 => 0x30,
        NumberRow.LastIndex => 0xBD,
        _ => 0x31 + index,
    };

    public static List<int> Register(nint hwnd)
    {
        Unregister(hwnd);
        var failed = new List<int>();
        for (var id = 1; id <= LastId; id++)
        {
            if (!RegisterHotKey(hwnd, id, Modifiers | NoRepeat, VirtualKey(id - 1)))
                failed.Add(id);
        }

        return failed;
    }

    public static void Unregister(nint hwnd)
    {
        for (var id = 1; id <= LastId; id++)
            UnregisterHotKey(hwnd, id);
    }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(nint hwnd, int id, int modifiers, int key);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(nint hwnd, int id);
}
