using System.Runtime.InteropServices;
using SnapProbe;

namespace SplitRatio;

static class Hotkeys
{
    public const int NoRepeat = 0x4000;
    public const int LastId = 13;
    public const int LeftId = 12;
    public const int RightId = 13;

    public static int VirtualKey(int index) => index switch
    {
        9 => 0x30,
        NumberRow.LastIndex => 0xBD,
        _ => 0x31 + index,
    };

    public static List<string>? Register(nint hwnd, Settings settings)
    {
        Unregister(hwnd);
        settings.EnsureBinds();
        if (settings.HotkeyModifiers() == 0 && !HasAnyModifier(settings))
            return null;

        var failed = new List<string>();
        for (var id = 1; id <= LastId; id++)
        {
            var chord = settings.Bind(id);
            if (chord.Modifiers() == 0 || !RegisterHotKey(hwnd, id, chord.Modifiers() | NoRepeat, chord.Key))
                failed.Add(chord.Text());
        }

        return failed;
    }

    public static bool TryRegisterOne(nint hwnd, int id, Chord chord) =>
        chord.Modifiers() != 0 && RegisterHotKey(hwnd, id, chord.Modifiers() | NoRepeat, chord.Key);

    public static void Unregister(nint hwnd)
    {
        for (var id = 1; id <= LastId; id++)
            UnregisterHotKey(hwnd, id);
    }

    static bool HasAnyModifier(Settings settings)
    {
        for (var id = 1; id <= LastId; id++)
        {
            if (settings.Bind(id).Modifiers() != 0)
                return true;
        }

        return false;
    }

    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(nint hwnd, int id, int modifiers, int key);

    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(nint hwnd, int id);
}
