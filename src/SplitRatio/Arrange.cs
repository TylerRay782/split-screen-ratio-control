using SnapProbe;

namespace SplitRatio;

static class Arrange
{
    static int _lastDigit = -1;
    static long _lastTick;
    static bool _filled;
    static int _savedPart = -1;
    static Target? _filledPair;
    static bool _running;
    static long _started;
    static int _duration = 400;
    static Side[] _sides = [];
    static Target _pendingTarget;
    static int _pendingPart;
    static bool _pendingSwap;

    public readonly record struct Outcome(double Ratio, string Detail);

    public static bool Running => _running;

    public static Outcome ApplyDigit(int index, Settings settings, bool animate = false)
    {
        if (index is < 0 or > NumberRow.LastIndex)
            throw new InvalidOperationException("按键必须是顶排 1 到 0，或 0 右边的横线。1 在最左，6 在正中，横线在最右。");

        var now = Environment.TickCount64;
        var repeat = index == _lastDigit && now - _lastTick <= settings.DoublePressMs;
        _lastTick = now;
        _lastDigit = index;

        var edge = index == 0 ? settings.Key1 : index == NumberRow.LastIndex ? settings.KeyHyphen : EdgeMode.Keep;
        if (edge == EdgeMode.Fill && (index == 0 || index == NumberRow.LastIndex)
            && repeat && _filled && _savedPart >= 0)
        {
            var saved = _filledPair;
            _filled = false;
            _filledPair = null;
            if (saved is not { } filled || !PairPresent(filled))
                throw new InvalidOperationException("没有找到可以分屏的窗口。");
            return Finish(filled, _savedPart, swap: false, animate, settings);
        }

        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var foreground = Desktop.Foreground();
        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        var target = Find(windows, foreground, cursorWork)
            ?? throw new InvalidOperationException("没有找到可以分屏的窗口。");

        if (edge == EdgeMode.Fill && (index == 0 || index == NumberRow.LastIndex))
        {
            _savedPart = CurrentPart(target);
            _filled = true;
            _filledPair = target;
            var full = index == 0 ? 0 : Length(target);
            return Finish(target, full, swap: false, animate, settings);
        }

        var part = NumberRow.Part(index, Length(target));
        if (repeat)
        {
            _filled = false;
            _filledPair = null;
            return Finish(new Target(target.Axis, target.End, target.Start, target.Work), part, swap: false, animate, settings);
        }

        _filled = false;
        _filledPair = null;
        return Finish(target, part, swap: false, animate, settings);
    }

    public static Outcome ApplyNudge(int direction, Settings settings, bool animate = false)
    {
        if (direction is not (-1 or 1))
            throw new InvalidOperationException("左右移动只能把分割线移近或移远十分之一。");

        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var foreground = Desktop.Foreground();
        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        var target = Find(windows, foreground, cursorWork)
            ?? throw new InvalidOperationException("没有找到可以分屏的窗口。");

        var whole = Length(target);
        var step = Math.Max(1, (int)Math.Round(whole / 10.0, MidpointRounding.AwayFromZero));
        var min = NumberRow.Part(0, whole);
        var max = NumberRow.Part(NumberRow.LastIndex, whole);
        var part = Math.Clamp(CurrentPart(target) + (direction * step), min, max);
        _filled = false;
        _filledPair = null;
        _lastDigit = -1;
        return Finish(target, part, swap: false, animate, settings);
    }

    public static bool Step()
    {
        if (!_running)
            return false;

        var progress = SeamMotion.Progress(Environment.TickCount64, _started, _duration);
        if (progress >= 1)
        {
            _running = false;
            Place(_pendingTarget, _pendingPart, _pendingSwap);
            return false;
        }

        var eased = SeamMotion.Smooth(progress);
        foreach (var side in _sides)
            MoveSide(side, eased);
        return true;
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
            FitAllowed(end, work);
            MinimizeAllowed(start);
            return new Outcome(0, "铺满终点一侧");
        }

        if (part == whole)
        {
            FitAllowed(start, work);
            MinimizeAllowed(end);
            return new Outcome(1, "铺满起点一侧");
        }

        RestoreAllowed(start);
        RestoreAllowed(end);

        if (!Ratio.TryFromParts(part, whole, out var ratio))
            throw new InvalidOperationException("无法表示这个比例。");

        if (target.Axis == Axis.Horizontal)
        {
            FitAllowed(start, new WindowBox(work.Left, work.Top, work.Left + part, work.Bottom));
            FitAllowed(end, new WindowBox(work.Left + part, work.Top, work.Right, work.Bottom));
        }
        else
        {
            FitAllowed(start, new WindowBox(work.Left, work.Top, work.Right, work.Top + part));
            FitAllowed(end, new WindowBox(work.Left, work.Top + part, work.Right, work.Bottom));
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

    static bool PairPresent(Target target)
    {
        if (target.Start == 0 && target.End == 0)
            return false;
        if (target.Start != 0 && !Desktop.TryRead(target.Start, out _))
            return false;
        if (target.End != 0 && !Desktop.TryRead(target.End, out _))
            return false;
        return true;
    }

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

    readonly record struct Side(nint Hwnd, WindowBox From, WindowBox To, bool Hide);

    static Outcome Finish(Target target, int part, bool swap, bool animate, Settings settings)
    {
        if (animate)
        {
            Arm(target, part, swap, settings.AnimationMs);
            if (_running)
                return Predict(target, part, swap);
        }

        return Place(target, part, swap);
    }

    static Outcome Predict(Target target, int part, bool swap)
    {
        var whole = Length(target);
        part = Math.Clamp(part, 0, whole);
        if (part == 0)
            return new Outcome(0, "铺满终点一侧");
        if (part == whole)
            return new Outcome(1, "铺满起点一侧");
        if (!Ratio.TryFromParts(part, whole, out var ratio))
            throw new InvalidOperationException("无法表示这个比例。");
        return new Outcome(ratio.Value, swap ? "交换两侧" : "移动分割线");
    }

    static void Arm(Target target, int part, bool swap, int durationMs)
    {
        var now = Environment.TickCount64;
        var ease = _running ? SeamMotion.Smooth(SeamMotion.Progress(now, _started, _duration)) : 0;
        var sides = Build(target, part, swap, ease);
        var settled = true;
        foreach (var side in sides)
        {
            if (side.Hide || !NearBox(side.From, side.To))
                settled = false;
        }

        _pendingTarget = target;
        _pendingPart = part;
        _pendingSwap = swap;
        if (settled)
        {
            _running = false;
            _sides = [];
            return;
        }

        _sides = sides;
        _duration = Math.Clamp(durationMs, 50, 2000);
        _started = now;
        _running = true;
    }

    static Side[] Build(Target target, int part, bool swap, double ease)
    {
        var whole = Length(target);
        part = Math.Clamp(part, 0, whole);
        var start = swap ? target.End : target.Start;
        var end = swap ? target.Start : target.End;
        var work = target.Work;
        var sides = new List<Side>();

        if (part == 0)
        {
            Add(end, work, false);
            Add(start, Sliver(work, target.Axis, false), true);
        }
        else if (part == whole)
        {
            Add(start, work, false);
            Add(end, Sliver(work, target.Axis, true), true);
        }
        else if (target.Axis == Axis.Horizontal)
        {
            Add(start, new WindowBox(work.Left, work.Top, work.Left + part, work.Bottom), false);
            Add(end, new WindowBox(work.Left + part, work.Top, work.Right, work.Bottom), false);
        }
        else
        {
            Add(start, new WindowBox(work.Left, work.Top, work.Right, work.Top + part), false);
            Add(end, new WindowBox(work.Left, work.Top + part, work.Right, work.Bottom), false);
        }

        return sides.ToArray();

        void Add(nint hwnd, WindowBox to, bool hide)
        {
            if (hwnd == 0)
                return;
            sides.Add(new Side(hwnd, FromOf(hwnd, to, ease), to, hide));
        }
    }

    static WindowBox FromOf(nint hwnd, WindowBox destination, double ease)
    {
        if (_running)
        {
            foreach (var side in _sides)
            {
                if (side.Hwnd == hwnd)
                    return SeamMotion.Lerp(side.From, side.To, ease);
            }
        }

        if (hwnd != 0 && Desktop.TryRead(hwnd, out var facts) && !facts.Topmost)
        {
            var box = facts.Minimized ? facts.RcNormalPosition : facts.Outer;
            if (box.Width > 0 && box.Height > 0)
                return box;
        }

        return destination;
    }

    static WindowBox Sliver(WindowBox work, Axis axis, bool atEnd)
    {
        if (axis == Axis.Horizontal)
        {
            return atEnd
                ? new WindowBox(work.Right - 1, work.Top, work.Right, work.Bottom)
                : new WindowBox(work.Left, work.Top, work.Left + 1, work.Bottom);
        }

        return atEnd
            ? new WindowBox(work.Left, work.Bottom - 1, work.Right, work.Bottom)
            : new WindowBox(work.Left, work.Top, work.Right, work.Top + 1);
    }

    static void MoveSide(Side side, double eased)
    {
        if (!Desktop.TryRead(side.Hwnd, out var facts) || facts.Topmost)
            return;
        if (side.Hide && facts.Minimized)
            return;
        if (!side.Hide && facts.Minimized)
            Desktop.Restore(side.Hwnd);

        var box = SeamMotion.Lerp(side.From, side.To, eased);
        if (box.Width <= 0 || box.Height <= 0)
            return;
        Desktop.Fit(side.Hwnd, box);
    }

    static bool Blocked(nint hwnd) =>
        hwnd != 0 && Desktop.TryRead(hwnd, out var facts) && facts.Topmost;

    static void FitAllowed(nint hwnd, WindowBox box)
    {
        if (hwnd == 0 || Blocked(hwnd))
            return;
        Desktop.Fit(hwnd, box);
    }

    static void MinimizeAllowed(nint hwnd)
    {
        if (hwnd == 0 || Blocked(hwnd))
            return;
        Desktop.Minimize(hwnd);
    }

    static void RestoreAllowed(nint hwnd)
    {
        if (hwnd == 0 || Blocked(hwnd))
            return;
        Desktop.Restore(hwnd);
    }

    static bool NearBox(WindowBox a, WindowBox b) =>
        Math.Abs(a.Left - b.Left) <= 1
        && Math.Abs(a.Top - b.Top) <= 1
        && Math.Abs(a.Right - b.Right) <= 1
        && Math.Abs(a.Bottom - b.Bottom) <= 1;
}
