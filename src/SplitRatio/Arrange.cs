using SnapProbe;

namespace SplitRatio;

static class Arrange
{
    const int InsetPx = 48;

    static int _lastDigit = -1;
    static long _lastTick;
    static bool _filled;
    static int _savedPart = -1;

    public readonly record struct Outcome(double Ratio, string Detail);

    public static Outcome ApplyDigit(int digit, Settings settings)
    {
        if (digit is < 0 or > 9)
            throw new InvalidOperationException("数字键必须是 0 到 9。1 在最左，0 在最右。");

        var now = Environment.TickCount64;
        var repeat = digit == _lastDigit && now - _lastTick <= settings.DoublePressMs;
        _lastTick = now;
        _lastDigit = digit;

        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var foreground = Desktop.Foreground();
        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        var target = Find(windows, foreground, cursorWork)
            ?? throw new InvalidOperationException("没有找到可以分屏的窗口。");

        var edge = digit == 0 ? settings.Key1 : digit == 9 ? settings.Key0 : EdgeMode.Keep;
        if (edge == EdgeMode.Fill && (digit == 0 || digit == 9))
        {
            if (repeat && _filled && _savedPart >= 0)
            {
                _filled = false;
                return Place(target, _savedPart, swap: false);
            }

            _savedPart = CurrentPart(target);
            _filled = true;
            var full = digit == 0 ? 0 : Length(target);
            return Place(target, full, swap: false);
        }

        var part = RawPart(digit, Length(target));
        if (repeat)
        {
            _filled = false;
            return Place(new Target(target.Axis, target.End, target.Start, target.Work), part, swap: false);
        }

        _filled = false;
        return Place(target, part, swap: false);
    }

    static int RawPart(int digit, int whole)
    {
        var part = (int)Math.Round(digit / 9.0 * whole, MidpointRounding.AwayFromZero);
        if (digit == 0)
            part = Math.Max(part, Math.Min(InsetPx, whole - 1));
        if (digit == 9)
            part = Math.Min(part, Math.Max(whole - InsetPx, 1));
        return Math.Clamp(part, 1, whole - 1);
    }

    static Outcome Place(Target target, int part, bool swap)
    {
        var whole = Length(target);
        part = Math.Clamp(part, 0, whole);
        var start = swap ? target.End : target.Start;
        var end = swap ? target.Start : target.End;
        var work = target.Work;

        if (part == 0)
        {
            if (end != 0)
                Desktop.Fit(end, work);
            if (start != 0)
                Desktop.Minimize(start);
            return new Outcome(0, "铺满终点一侧");
        }

        if (part == whole)
        {
            if (start != 0)
                Desktop.Fit(start, work);
            if (end != 0)
                Desktop.Minimize(end);
            return new Outcome(1, "铺满起点一侧");
        }

        if (start != 0)
            Desktop.Restore(start);
        if (end != 0)
            Desktop.Restore(end);

        if (!Ratio.TryFromParts(part, whole, out var ratio))
            throw new InvalidOperationException("无法表示这个比例。");

        if (target.Axis == Axis.Horizontal)
        {
            if (start != 0)
                Desktop.Fit(start, new WindowBox(work.Left, work.Top, work.Left + part, work.Bottom));
            if (end != 0)
                Desktop.Fit(end, new WindowBox(work.Left + part, work.Top, work.Right, work.Bottom));
        }
        else
        {
            if (start != 0)
                Desktop.Fit(start, new WindowBox(work.Left, work.Top, work.Right, work.Top + part));
            if (end != 0)
                Desktop.Fit(end, new WindowBox(work.Left, work.Top + part, work.Right, work.Bottom));
        }

        var measured = Measure(start, end, work) ?? ratio.Value;
        return new Outcome(measured, swap ? "交换两侧" : "移动分割线");
    }

    static double? Measure(nint start, nint end, WindowBox work)
    {
        if (start == 0 || end == 0)
            return null;
        if (!Desktop.TryRead(start, out var a) || !Desktop.TryRead(end, out var b))
            return null;
        if (Pairing.TryPair("apply", DateTimeOffset.Now, a, b, work) is not { } sample)
            return null;
        return sample.Ratio.Value;
    }

    static int CurrentPart(Target target)
    {
        if (target.Start == 0 || !Desktop.TryRead(target.Start, out var facts))
            return Length(target) / 2;
        return target.Axis == Axis.Horizontal ? facts.Outer.Width : facts.Outer.Height;
    }

    static int Length(Target target) =>
        target.Axis == Axis.Horizontal ? target.Work.Width : target.Work.Height;

    readonly record struct Target(Axis Axis, nint Start, nint End, WindowBox Work);

    static Target? Find(List<WindowFacts> windows, nint foreground, WindowBox cursorWork)
    {
        Target? onCursor = null;
        foreach (var a in windows)
        {
            foreach (var b in windows)
            {
                if (a.Hwnd >= b.Hwnd)
                    continue;
                if (!Desktop.TryWorkArea(a.Outer, out var work))
                    continue;
                if (Pairing.TryPair("find", DateTimeOffset.Now, a, b, work) is not { } sample)
                    continue;

                var target = new Target(sample.Axis, (nint)sample.StartHwnd, (nint)sample.EndHwnd, work);
                if (sample.StartHwnd == foreground || sample.EndHwnd == foreground)
                    return target;
                if (onCursor is null && CentersOn(a.Outer, b.Outer, cursorWork))
                    onCursor = target;
            }
        }

        if (onCursor is not null)
            return onCursor;

        WindowFacts? front = null;
        foreach (var window in windows)
        {
            if (window.Hwnd == foreground)
                front = window;
        }

        if (front is null)
            return null;
        if (!Desktop.TryWorkArea(front.Value.Outer, out var frontWork))
            return null;

        foreach (var other in windows)
        {
            if (other.Hwnd == foreground)
                continue;
            if (!CenterInside(frontWork, other.Outer))
                continue;
            return new Target(Axis.Horizontal, foreground, (nint)other.Hwnd, frontWork);
        }

        return new Target(Axis.Horizontal, foreground, 0, frontWork);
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
