namespace SplitRatio;

static class Arrange
{
    public static void ApplyDigit(int index)
    {
        if (index is < 0 or > NumberRow.LastIndex)
            throw new InvalidOperationException("按键必须是顶排 1 到 0，或 0 右边的横线。1 在最左，6 在正中，横线在最右。");

        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var foreground = Desktop.Foreground();
        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        var target = Find(windows, foreground, cursorWork)
            ?? throw new InvalidOperationException("没有找到可以分屏的窗口。");

        Place(target, NumberRow.Part(index, Length(target)));
    }

    static void Place(Target target, int part)
    {
        var whole = Length(target);
        part = Math.Clamp(part, 1, whole - 1);
        var work = target.Work;

        if (target.Axis == Axis.Horizontal)
        {
            FitAllowed(target.Start, new WindowBox(work.Left, work.Top, work.Left + part, work.Bottom));
            FitAllowed(target.End, new WindowBox(work.Left + part, work.Top, work.Right, work.Bottom));
        }
        else
        {
            FitAllowed(target.Start, new WindowBox(work.Left, work.Top, work.Right, work.Top + part));
            FitAllowed(target.End, new WindowBox(work.Left, work.Top + part, work.Right, work.Bottom));
        }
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

    static bool Blocked(nint hwnd) =>
        hwnd != 0 && Desktop.TryRead(hwnd, out var facts) && facts.Topmost;

    static void FitAllowed(nint hwnd, WindowBox box)
    {
        if (hwnd == 0 || Blocked(hwnd))
            return;
        Desktop.Fit(hwnd, box);
    }
}
