namespace SplitRatio;

static class ChoiceCheck
{
    public static int Run()
    {
        var failures = new List<string>();
        CheckRow(failures);
        CheckScenes(failures);
        CheckGenerated(failures);
        CheckLive(failures);
        if (failures.Count == 0)
        {
            var center = NumberRow.Part(NumberRow.CenterIndex, 2880);
            Console.WriteLine($"center {center}/2880");
            Console.WriteLine("check-choice pass");
            return 0;
        }

        foreach (var failure in failures)
            Console.Error.WriteLine(failure);
        Console.Error.WriteLine($"check-choice fail {failures.Count}");
        return 1;
    }

    static void CheckRow(List<string> failures)
    {
        for (var whole = 64; whole <= 4000; whole++)
        {
            var center = NumberRow.Part(NumberRow.CenterIndex, whole);
            if (whole % 2 == 0 && center != whole / 2)
                Fail(failures, $"6 is not half of {whole}. part {center}");
            if (Math.Abs((center * 2) - whole) > 1)
                Fail(failures, $"6 is off center for {whole}. part {center}");

            if (whole >= 480)
            {
                var previous = 0;
                for (var index = 0; index <= NumberRow.LastIndex; index++)
                {
                    var part = NumberRow.Part(index, whole);
                    if (part < previous)
                        Fail(failures, $"index {index} moves left on width {whole}");
                    previous = part;
                }
            }

            if (whole >= 96)
            {
                var edges = NumberRow.Part(0, whole) + NumberRow.Part(NumberRow.LastIndex, whole);
                if (edges != whole)
                    Fail(failures, $"edges of {whole} sum to {edges}");
            }
        }
    }

    static void CheckScenes(List<string> failures)
    {
        var work = new WindowBox(0, 0, 1000, 1000);
        var topmost = Window(1, topmost: true, new WindowBox(420, 40, 580, 180));
        var left = Window(2, topmost: false, new WindowBox(0, 0, 500, 1000));
        var right = Window(3, topmost: false, new WindowBox(500, 0, 1000, 1000));
        var snapped = new[]
        {
            new DeskWindow(topmost, work),
            new DeskWindow(left, work),
            new DeskWindow(right, work),
        };

        var paired = SnapChoice.Choose(snapped, foreground: 2, work);
        Expect(failures, "snapped pair ignores the topmost window", paired is { Start: 2, End: 3 });

        var focused = SnapChoice.Choose(snapped, foreground: 1, work);
        Expect(failures, "topmost foreground does not replace the snapped pair", focused is { Start: 2, End: 3 });

        var gappedRight = Window(3, topmost: false, new WindowBox(530, 0, 1000, 1000));
        var gapped = new[]
        {
            new DeskWindow(topmost, work),
            new DeskWindow(left, work),
            new DeskWindow(gappedRight, work),
        };
        var gap = SnapChoice.Choose(gapped, foreground: 2, work);
        Expect(
            failures,
            "a gap does not hand the right side to the topmost window",
            gap is { Start: 2, End: var gapEnd } && gapEnd != 1);

        var pinnedRight = Window(3, topmost: true, new WindowBox(500, 0, 1000, 1000));
        var pinned = new[]
        {
            new DeskWindow(topmost, work),
            new DeskWindow(left, work),
            new DeskWindow(pinnedRight, work),
        };
        var stayed = SnapChoice.Choose(pinned, foreground: 2, work);
        Expect(failures, "a topmost right window is not resized", stayed is { Start: 2, End: 0 });
    }

    static void CheckGenerated(List<string> failures)
    {
        var random = new Random(20261203);
        var work = new WindowBox(0, 0, 2000, 1000);
        for (var sample = 0; sample < 300; sample++)
        {
            var desks = new List<DeskWindow>();
            for (var hwnd = 1; hwnd <= 6; hwnd++)
            {
                var left = random.Next(0, 1600);
                var top = random.Next(0, 700);
                var box = new WindowBox(left, top, left + random.Next(80, 500), top + random.Next(80, 400));
                desks.Add(new DeskWindow(Window(hwnd, topmost: hwnd % 2 == 1, box), work));
            }

            if (SnapChoice.Choose(desks, random.Next(1, 7), work) is not { } choice)
                continue;
            if (MarkedTopmost(desks, choice.Start) || MarkedTopmost(desks, choice.End))
                Fail(failures, $"sample {sample} moves a topmost window. start {choice.Start} end {choice.End}");
        }
    }

    static void CheckLive(List<string> failures)
    {
        nint left = 0;
        nint right = 0;
        nint pin = 0;
        try
        {
            (left, right) = CheckWindows.CreatePair();
            if (!Desktop.TryRead(left, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
            {
                Fail(failures, "live pair has no work area");
                return;
            }

            CheckWindows.PlaceHorizontal(left, right, work, 0.5);
            var pinBox = new WindowBox(work.Left + 80, work.Top + 80, work.Left + 280, work.Top + 200);
            pin = CheckWindows.CreateTopmostPopup(pinBox);
            if (!Desktop.TryRead(pin, out var before) || !before.Topmost)
            {
                Fail(failures, "live window was not read as topmost");
                return;
            }

            var desks = new List<DeskWindow>();
            foreach (var hwnd in new[] { pin, left, right })
            {
                if (!Desktop.TryRead(hwnd, out var facts) || !Desktop.TryWorkArea(facts.Outer, out var area))
                    continue;
                desks.Add(new DeskWindow(facts, area));
            }

            if (SnapChoice.Choose(desks, left, work) is { } choice && (choice.Start == pin || choice.End == pin))
            {
                Fail(failures, $"live choice uses the topmost window. start {choice.Start} end {choice.End}");
                return;
            }

            if (!Desktop.TryRead(pin, out var after) || after.Outer != before.Outer)
                Fail(failures, $"live topmost window moved from {Box(before.Outer)} to {Box(after.Outer)}");
            else
                Console.WriteLine($"live topmost stayed {Box(before.Outer)}");
        }
        catch (Exception ex)
        {
            Fail(failures, ex.Message);
        }
        finally
        {
            CheckWindows.Destroy(pin);
            CheckWindows.Destroy(left);
            CheckWindows.Destroy(right);
        }
    }

    static string Box(WindowBox box) => $"{box.Left},{box.Top},{box.Right},{box.Bottom}";

    static WindowFacts Window(long hwnd, bool topmost, WindowBox box) =>
        new(hwnd, true, false, box, box, topmost);

    static bool MarkedTopmost(List<DeskWindow> desks, long hwnd)
    {
        if (hwnd == 0)
            return false;
        foreach (var desk in desks)
        {
            if (desk.Facts.Hwnd == hwnd)
                return desk.Facts.Topmost;
        }

        return true;
    }

    static void Expect(List<string> failures, string name, bool passed)
    {
        if (!passed)
            Fail(failures, name);
    }

    static void Fail(List<string> failures, string message)
    {
        if (failures.Count < 12)
            failures.Add(message);
    }
}
