namespace SnapProbe;

enum Axis
{
    Horizontal,
    Vertical,
}

readonly record struct Ratio
{
    public double Value { get; }

    Ratio(double value) => Value = value;

    public static bool TryFromParts(int part, int whole, out Ratio ratio)
    {
        ratio = default;
        if (whole <= 0 || part < 0 || part > whole)
            return false;

        ratio = new Ratio((double)part / whole);
        return true;
    }

    public int Scale(int whole)
    {
        if (whole <= 0)
            throw new ArgumentOutOfRangeException(nameof(whole));

        return (int)Math.Round(Value * whole, MidpointRounding.AwayFromZero);
    }

    public bool GreaterThan(Ratio other) => Value > other.Value;

    public bool LessThan(Ratio other) => Value < other.Value;
}

readonly record struct WindowBox(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;

    public int Height => Bottom - Top;
}

readonly record struct WindowFacts(
    long Hwnd,
    bool Visible,
    bool Minimized,
    WindowBox GetWindowRect,
    WindowBox? DWMWA_EXTENDED_FRAME_BOUNDS,
    WindowBox RcNormalPosition,
    int ShowCmd,
    bool Topmost)
{
    public WindowBox Outer => DWMWA_EXTENDED_FRAME_BOUNDS ?? GetWindowRect;
}

readonly record struct ProbeSample(
    string Event,
    DateTimeOffset Time,
    Axis Axis,
    long StartHwnd,
    long EndHwnd,
    WindowBox StartGetWindowRect,
    WindowBox EndGetWindowRect,
    WindowBox? StartDWMWA_EXTENDED_FRAME_BOUNDS,
    WindowBox? EndDWMWA_EXTENDED_FRAME_BOUNDS,
    WindowBox StartRcNormalPosition,
    WindowBox EndRcNormalPosition,
    int StartShowCmd,
    int EndShowCmd,
    WindowBox WorkArea,
    Ratio Ratio);

static class Pairing
{
    const int SeamPx = 16;

    public static bool IsCandidate(WindowFacts window) =>
        window.Hwnd != 0 && window.Visible && !window.Minimized && !window.Topmost;

    public static ProbeSample? TryPair(
        string eventName,
        DateTimeOffset time,
        WindowFacts a,
        WindowFacts b,
        WindowBox workArea)
    {
        if (a.Hwnd == b.Hwnd || !IsCandidate(a) || !IsCandidate(b))
            return null;
        if (workArea.Width <= 0 || workArea.Height <= 0)
            return null;

        var boxA = a.Outer;
        var boxB = b.Outer;
        if (!CenterInside(workArea, boxA) || !CenterInside(workArea, boxB))
            return null;

        var horizontal = Match(Axis.Horizontal, a, b, boxA, boxB, workArea);
        var vertical = Match(Axis.Vertical, a, b, boxA, boxB, workArea);
        if (horizontal is not null && vertical is not null)
            return null;

        if ((horizontal ?? vertical) is not AxisHit hit)
            return null;

        var part = hit.Axis == Axis.Horizontal ? hit.StartBox.Width : hit.StartBox.Height;
        var whole = hit.Axis == Axis.Horizontal ? workArea.Width : workArea.Height;
        if (!Ratio.TryFromParts(part, whole, out var ratio))
            return null;

        var start = hit.Start;
        var end = hit.End;
        return new ProbeSample(
            eventName,
            time,
            hit.Axis,
            start.Hwnd,
            end.Hwnd,
            start.GetWindowRect,
            end.GetWindowRect,
            start.DWMWA_EXTENDED_FRAME_BOUNDS,
            end.DWMWA_EXTENDED_FRAME_BOUNDS,
            start.RcNormalPosition,
            end.RcNormalPosition,
            start.ShowCmd,
            end.ShowCmd,
            workArea,
            ratio);
    }

    readonly record struct AxisHit(Axis Axis, WindowFacts Start, WindowFacts End, WindowBox StartBox);

    static AxisHit? Match(
        Axis axis,
        WindowFacts a,
        WindowFacts b,
        WindowBox boxA,
        WindowBox boxB,
        WindowBox work)
    {
        var startIsA = axis == Axis.Horizontal ? boxA.Left < boxB.Left : boxA.Top < boxB.Top;
        var startIsB = axis == Axis.Horizontal ? boxB.Left < boxA.Left : boxB.Top < boxA.Top;
        if (!startIsA && !startIsB)
            return null;

        var start = startIsA ? a : b;
        var end = startIsA ? b : a;
        var startBox = startIsA ? boxA : boxB;
        var endBox = startIsA ? boxB : boxA;
        if (!EdgesMeet(axis, startBox, endBox, work))
            return null;

        return new AxisHit(axis, start, end, startBox);
    }

    static bool EdgesMeet(Axis axis, WindowBox start, WindowBox end, WindowBox work)
    {
        if (axis == Axis.Horizontal)
        {
            return Near(start.Right, end.Left)
                && Near(start.Left, work.Left)
                && Near(end.Right, work.Right)
                && Near(start.Top, work.Top)
                && Near(start.Bottom, work.Bottom)
                && Near(end.Top, work.Top)
                && Near(end.Bottom, work.Bottom);
        }

        return Near(start.Bottom, end.Top)
            && Near(start.Top, work.Top)
            && Near(end.Bottom, work.Bottom)
            && Near(start.Left, work.Left)
            && Near(start.Right, work.Right)
            && Near(end.Left, work.Left)
            && Near(end.Right, work.Right);
    }

    static bool CenterInside(WindowBox work, WindowBox box)
    {
        if (box.Width <= 0 || box.Height <= 0)
            return false;

        var x = box.Left + (box.Width / 2);
        var y = box.Top + (box.Height / 2);
        return x >= work.Left && x < work.Right && y >= work.Top && y < work.Bottom;
    }

    static bool Near(int a, int b) => Math.Abs(a - b) <= SeamPx;
}

readonly record struct DeskWindow(WindowFacts Facts, WindowBox Work);

static class NumberRow
{
    public const int LastIndex = 10;
    public const int CenterIndex = 5;
    public const int InsetPx = 48;

    public static int Part(int index, int whole)
    {
        if (index < 0 || index > LastIndex)
            throw new ArgumentOutOfRangeException(nameof(index));
        if (whole <= 1)
            throw new ArgumentOutOfRangeException(nameof(whole));

        var part = (int)Math.Round(index / (double)LastIndex * whole, MidpointRounding.AwayFromZero);
        if (index == 0)
            part = Math.Max(part, Math.Min(InsetPx, whole - 1));
        if (index == LastIndex)
            part = Math.Min(part, Math.Max(whole - InsetPx, 1));
        return Math.Clamp(part, 1, whole - 1);
    }

    public static string Label(int index) => index switch
    {
        9 => "0",
        LastIndex => "-",
        _ => (index + 1).ToString(),
    };
}


static class SnapChoice
{
    public readonly record struct Choice(Axis Axis, long Start, long End, WindowBox Work);

    public static Choice? Choose(IReadOnlyList<DeskWindow> windows, long foreground, WindowBox cursorWork)
    {
        Choice? onCursor = null;
        foreach (var a in windows)
        {
            if (!Pairing.IsCandidate(a.Facts))
                continue;
            foreach (var b in windows)
            {
                if (!Pairing.IsCandidate(b.Facts) || a.Facts.Hwnd >= b.Facts.Hwnd)
                    continue;
                if (Pairing.TryPair("find", DateTimeOffset.Now, a.Facts, b.Facts, a.Work) is not { } sample)
                    continue;

                var choice = new Choice(sample.Axis, sample.StartHwnd, sample.EndHwnd, a.Work);
                if (sample.StartHwnd == foreground || sample.EndHwnd == foreground)
                    return choice;
                if (onCursor is null && CentersOn(a.Facts.Outer, b.Facts.Outer, cursorWork))
                    onCursor = choice;
            }
        }

        if (onCursor is not null)
            return onCursor;

        foreach (var window in windows)
        {
            if (!Pairing.IsCandidate(window.Facts) || window.Facts.Hwnd != foreground)
                continue;
            return new Choice(Axis.Horizontal, foreground, 0, window.Work);
        }

        return null;
    }

    static bool CentersOn(WindowBox a, WindowBox b, WindowBox work) =>
        CenterInside(work, a) && CenterInside(work, b);

    static bool CenterInside(WindowBox work, WindowBox box)
    {
        if (work.Width <= 0 || box.Width <= 0)
            return false;
        var x = box.Left + (box.Width / 2);
        var y = box.Top + (box.Height / 2);
        return x >= work.Left && x < work.Right && y >= work.Top && y < work.Bottom;
    }
}
