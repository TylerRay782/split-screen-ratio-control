using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SplitRatio;

sealed class ChordRecord : IDisposable
{
    const int WhKeyboardLl = 13;
    const int WmKeyDown = 0x0100;
    const int WmKeyUp = 0x0101;
    const int WmSysKeyDown = 0x0104;
    const int WmSysKeyUp = 0x0105;
    const int VkEscape = 0x1B;
    const int VkShift = 0x10;
    const int VkControl = 0x11;
    const int VkMenu = 0x12;
    const int VkLWin = 0x5B;
    const int VkRWin = 0x5C;

    readonly HashSet<int> _down = [];
    readonly HookProc _proc;
    SynchronizationContext? _sync;
    nint _hook;
    Chord? _pending;
    bool _cancel;
    volatile int _seenVk;
    long _seenTick;
    bool _observing;

    public ChordRecord()
    {
        _proc = OnHook;
        _sync = SynchronizationContext.Current;
    }

    public event Action<string>? Preview;
    public event Action<Chord>? Completed;
    public event Action? Cancelled;

    public bool Running => _hook != 0;

    public void Start()
    {
        Stop();
        _down.Clear();
        _pending = null;
        _cancel = false;
        _sync = SynchronizationContext.Current;
        _hook = SetWindowsHookEx(WhKeyboardLl, _proc, GetModuleHandle(null), 0);
        if (_hook == 0)
            throw new InvalidOperationException("无法开始录制快捷键。");
    }

    public void Stop()
    {
        if (_hook == 0)
            return;
        UnhookWindowsHookEx(_hook);
        _hook = 0;
        _down.Clear();
        _pending = null;
        _cancel = false;
    }

    public void Dispose() => Stop();

    public static bool TryObserve(int vk, int timeoutMs, out int elapsedMs)
    {
        elapsedMs = -1;
        using var record = new ChordRecord();
        record._observing = true;
        record._seenVk = 0;
        var started = Environment.TickCount64;
        record._seenTick = started;
        record.Start();
        var clock = Stopwatch.StartNew();
        var worker = new Thread(() =>
        {
            Thread.Sleep(20);
            SendKey(vk, false);
            Thread.Sleep(20);
            SendKey(vk, true);
        });
        worker.Start();
        while (clock.ElapsedMilliseconds < timeoutMs && record._seenVk != vk)
            Pump();
        worker.Join();
        if (record._seenVk != vk)
            return false;
        elapsedMs = (int)Math.Max(0, record._seenTick - started);
        return true;
    }

    nint OnHook(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var info = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            var message = wParam.ToInt32();
            var down = message is WmKeyDown or WmSysKeyDown;
            var up = message is WmKeyUp or WmSysKeyUp;
            if (down || up)
            {
                if (_observing && down && _seenVk == 0)
                {
                    _seenVk = info.VkCode;
                    _seenTick = Environment.TickCount64;
                }

                if (_sync is null)
                    Handle(info.VkCode, down);
                else
                    _sync.Post(_ => Handle(info.VkCode, down), null);

                if (!_observing)
                    return 1;
            }
        }

        return CallNextHookEx(_hook, code, wParam, lParam);
    }

    void Handle(int vk, bool down)
    {
        if (_hook == 0 && !_observing)
            return;

        if (down)
        {
            if (!_down.Add(vk))
                return;
            if (vk == VkEscape)
            {
                _cancel = true;
                Preview?.Invoke("已取消");
                return;
            }

            if (!IsModifier(vk))
                _pending = Capture(vk);
            Preview?.Invoke(_pending?.Text() ?? LiveText());
            return;
        }

        _down.Remove(vk);
        if (_down.Count != 0)
            return;
        if (_cancel)
        {
            Cancelled?.Invoke();
            return;
        }

        if (_pending is { } chord)
            Completed?.Invoke(chord);
    }

    Chord Capture(int vk) => new()
    {
        Ctrl = HeldCtrl(),
        Alt = HeldAlt(),
        Shift = HeldShift(),
        Win = Held(VkLWin) || Held(VkRWin),
        Key = vk,
    };

    string LiveText()
    {
        var parts = new List<string>();
        if (HeldCtrl()) parts.Add("Ctrl");
        if (HeldAlt()) parts.Add("Alt");
        if (HeldShift()) parts.Add("Shift");
        if (Held(VkLWin) || Held(VkRWin)) parts.Add("Win");
        return parts.Count == 0 ? "按下新组合" : string.Join("+", parts);
    }

    bool HeldCtrl() => Held(VkControl) || Held(0xA2) || Held(0xA3);

    bool HeldAlt() => Held(VkMenu) || Held(0xA4) || Held(0xA5);

    bool HeldShift() => Held(VkShift) || Held(0xA0) || Held(0xA1);

    bool Held(int vk) => _down.Contains(vk) || (GetAsyncKeyState(vk) & 0x8000) != 0;

    static bool IsModifier(int vk) =>
        vk is VkShift or VkControl or VkMenu or VkLWin or VkRWin
            or 0xA0 or 0xA1 or 0xA2 or 0xA3 or 0xA4 or 0xA5;

    static void Pump()
    {
        while (PeekMessage(out var msg, 0, 0, 0, 1))
        {
            TranslateMessage(ref msg);
            DispatchMessage(ref msg);
        }

        Thread.Sleep(1);
    }

    static void SendKey(int vk, bool up)
    {
        var input = new INPUT
        {
            Type = 1,
            Data = new InputUnion
            {
                Keyboard = new KEYBDINPUT
                {
                    Vk = (ushort)vk,
                    Flags = up ? 0x0002u : 0,
                },
            },
        };
        if (SendInput(1, [input], Marshal.SizeOf<INPUT>()) != 1)
            throw new InvalidOperationException("SendInput failed");
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern nint SetWindowsHookEx(int idHook, HookProc lpfn, nint hMod, uint threadId);

    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(nint hhk);

    [DllImport("user32.dll")]
    static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern nint GetModuleHandle(string? name);

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    [DllImport("user32.dll")]
    static extern bool PeekMessage(out MSG lpMsg, nint hWnd, uint min, uint max, uint remove);

    [DllImport("user32.dll")]
    static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    static extern nint DispatchMessage(ref MSG lpMsg);

    delegate nint HookProc(int nCode, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct KbdLlHookStruct
    {
        public int VkCode;
        public int ScanCode;
        public int Flags;
        public int Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MSG
    {
        public nint Hwnd;
        public uint Message;
        public nint WParam;
        public nint LParam;
        public uint Time;
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct INPUT
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MOUSEINPUT Mouse;
        [FieldOffset(0)] public KEYBDINPUT Keyboard;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MOUSEINPUT
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KEYBDINPUT
    {
        public ushort Vk;
        public ushort Scan;
        public uint Flags;
        public uint Time;
        public nint ExtraInfo;
    }
}
