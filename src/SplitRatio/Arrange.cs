using SnapProbe;

namespace SplitRatio;

static class Arrange
{
    static int _lastDigit = -1;
    static long _lastTick;
    static bool _filled;
    static int _savedPart = -1;

    public readonly record struct Outcome(double Ratio, string Detail);

    public static Outcome ApplyDigit(int index, Settings settings)
    {
        if (index is < 0 or > NumberRow.LastIndex)
            throw new InvalidOperationException("按键必须是顶排 1 到 0，或 0 右边的横线。1 在最左，6 在正中，横线在最右。");

        var now = Environment.TickCount64;
        var repeat = index == _lastDigit && now - _lastTick <= settings.DoublePressMs;
        _lastTick = now;
        _lastDigit = index;

        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var foreground = Desktop.Foreground();
        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        var target = Find(windows, foreground, cursorWork)
            ?? throw new InvalidOperationException("没有找到可以分屏的窗口。");

        var edge = index == 0 ? settings.Key1 : index == NumberRow.LastIndex ? settings.KeyHyphen : EdgeMode.Keep;
        if (edge == EdgeMode.Fill && (index == 0 || index == NumberRow.LastIndex))
        {
            if (repeat && _filled && _savedPart >= 0)
            {
                _filled = false;
                return Place(target, _savedPart, swap: false);
            }

            _savedPart = CurrentPart(target);
            _filled = true;
            var full = index == 0 ? 0 : Length(target);
            return Place(target, full, swap: false);
        }

        var part = NumberRow.Part(index, Length(target));
        if (repeat)
        {
            _filled = false;
            return Place(new Target(target.Axis, target.End, target.Start, target.Work), part, swap: false);
        }

        _filled = false;
        return Place(target, part, swap: false);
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
        var desks = new List<DeskWindow>();
        foreach (var window in windows)
        {
            if (!Desktop.TryWorkArea(window.Outer, out var work))
                continue;
            desks.Add(new DeskWindow(window, work));
        }

        if (SnapChoice.Choose(desks, foreground, cursorWork) is not { } choice)
            return null;
        return new Target(choice.Axis, (nint)choice.Start, (nint)choice.End, choice.Work);
    }
}
