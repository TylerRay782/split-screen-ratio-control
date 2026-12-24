using System.Runtime.InteropServices;

namespace SplitRatio;

static class BehaviorCheck
{
    const int SwRestore = 9;

    public static int Run()
    {
        var failures = new List<string>();
        CheckVertical(failures);
        CheckHotkeys(failures);
        CheckLiveApply(failures);
        if (failures.Count == 0)
        {
            Console.WriteLine("check-behavior pass");
            return 0;
        }

        foreach (var failure in failures)
            Console.Error.WriteLine(failure);
        Console.Error.WriteLine($"check-behavior fail {failures.Count}");
        return 1;
    }

    static void CheckVertical(List<string> failures)
    {
        var work = new WindowBox(0, 0, 1000, 1000);
        var topmost = Window(1, topmost: true, new WindowBox(420, 40, 580, 180));
        var top = Window(2, topmost: false, new WindowBox(0, 0, 1000, 500));
        var bottom = Window(3, topmost: false, new WindowBox(0, 500, 1000, 1000));

        var paired = Pairing.TryPair(top, bottom, work);
        Expect(
            failures,
            "vertical pair keeps the top window as start",
            paired is { Axis: Axis.Vertical, StartHwnd: 2, EndHwnd: 3 });

        var stacked = new[]
        {
            new DeskWindow(topmost, work),
            new DeskWindow(top, work),
            new DeskWindow(bottom, work),
        };
        var chosen = SnapChoice.Choose(stacked, foreground: 2, work);
        Expect(
            failures,
            "vertical choice ignores the topmost window",
            chosen is { Axis: Axis.Vertical, Start: 2, End: 3 });

        var focused = SnapChoice.Choose(stacked, foreground: 1, work);
        Expect(
            failures,
            "topmost foreground does not replace the vertical pair",
            focused is { Axis: Axis.Vertical, Start: 2, End: 3 });

        var pinnedBottom = Window(3, topmost: true, new WindowBox(0, 500, 1000, 1000));
        var pinned = new[]
        {
            new DeskWindow(topmost, work),
            new DeskWindow(top, work),
            new DeskWindow(pinnedBottom, work),
        };
        var stayed = SnapChoice.Choose(pinned, foreground: 2, work);
        Expect(failures, "a topmost bottom window is not resized", stayed is { Start: 2, End: 0 });

        Expect(
            failures,
            "a topmost window is not paired on a vertical split",
            Pairing.TryPair(top, pinnedBottom, work) is null);

        CheckLiveVertical(failures);
    }

    static void CheckLiveVertical(List<string> failures)
    {
        nint top = 0;
        nint bottom = 0;
        nint pin = 0;
        try
        {
            top = CheckWindows.CreatePopup("BehaviorTop");
            bottom = CheckWindows.CreatePopup("BehaviorBottom");
            if (!Desktop.TryRead(top, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
            {
                Fail(failures, "live vertical pair has no work area");
                return;
            }

            CheckWindows.PlaceVertical(top, bottom, work, 0.4);
            var pinBox = new WindowBox(work.Left + 80, work.Top + 80, work.Left + 280, work.Top + 200);
            pin = CheckWindows.CreateTopmostPopup(pinBox);
            if (!Desktop.TryRead(top, out var topFacts)
                || !Desktop.TryRead(bottom, out var bottomFacts)
                || !Desktop.TryRead(pin, out var before)
                || !before.Topmost)
            {
                Fail(failures, "live vertical windows were not read");
                return;
            }

            var live = Pairing.TryPair(topFacts, bottomFacts, work);
            Expect(
                failures,
                "live vertical pair is vertical",
                live is { Axis: Axis.Vertical } && live.Value.StartHwnd == (long)top && live.Value.EndHwnd == (long)bottom);

            var desks = new List<DeskWindow>();
            foreach (var hwnd in new[] { pin, top, bottom })
            {
                if (!Desktop.TryRead(hwnd, out var facts) || !Desktop.TryWorkArea(facts.Outer, out var area))
                    continue;
                desks.Add(new DeskWindow(facts, area));
            }

            if (SnapChoice.Choose(desks, top, work) is { } choice && (choice.Start == pin || choice.End == pin))
            {
                Fail(failures, $"live vertical choice uses the topmost window. start {choice.Start} end {choice.End}");
                return;
            }

            Expect(
                failures,
                "live vertical choice keeps the stacked pair",
                SnapChoice.Choose(desks, top, work) is { Axis: Axis.Vertical, Start: var start, End: var end }
                    && start == (long)top
                    && end == (long)bottom);

            if (!Desktop.TryRead(pin, out var after) || after.Outer != before.Outer)
                Fail(failures, "live vertical topmost window moved");
        }
        catch (Exception ex)
        {
            Fail(failures, ex.Message);
        }
        finally
        {
            CheckWindows.Destroy(pin);
            CheckWindows.Destroy(top);
            CheckWindows.Destroy(bottom);
        }
    }

    static void CheckHotkeys(List<string> failures)
    {
        int[] expected =
        [
            0x31, 0x32, 0x33, 0x34, 0x35, 0x36, 0x37, 0x38, 0x39, 0x30, 0xBD,
        ];
        Expect(failures, "top row has 11 hotkey indexes", expected.Length == NumberRow.LastIndex + 1);
        for (var index = 0; index <= NumberRow.LastIndex; index++)
        {
            if (Hotkeys.VirtualKey(index) != expected[index])
                Fail(failures, $"top-row index {index} maps to 0x{Hotkeys.VirtualKey(index):X2}");
        }

        Expect(failures, "modifiers are Ctrl+Alt", Hotkeys.Modifiers == 0x0003);

        nint hwnd = 0;
        try
        {
            hwnd = CheckWindows.CreateMessageWindow();
            var registered = Hotkeys.Register(hwnd);
            if (registered.Count != 0)
                Fail(failures, "these top-row chords did not register: " + string.Join(" ", registered));
            else
                Console.WriteLine("live hotkeys registered 11");
        }
        catch (Exception ex)
        {
            Fail(failures, "live OS registration unverified: " + ex.Message);
        }
        finally
        {
            if (hwnd != 0)
                Hotkeys.Unregister(hwnd);
            CheckWindows.Destroy(hwnd);
        }
    }

    static void CheckLiveApply(List<string> failures)
    {
        nint left = 0;
        nint right = 0;
        nint pin = 0;
        try
        {
            left = CheckWindows.CreatePopup("BehaviorLeft");
            right = CheckWindows.CreatePopup("BehaviorRight");
            if (!Desktop.TryRead(left, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
            {
                Fail(failures, "live apply pair has no work area");
                return;
            }

            var pinBox = new WindowBox(work.Left + 80, work.Top + 80, work.Left + 280, work.Top + 200);
            pin = CheckWindows.CreateTopmostPopup(pinBox);
            if (!Desktop.TryRead(pin, out var pinBefore) || !pinBefore.Topmost)
            {
                Fail(failures, "live apply topmost window was not read");
                return;
            }

            CheckWindows.PlaceHorizontal(left, right, work, 0.3);
            ForegroundPair(left);
            Console.WriteLine("foregrounded the test pair");

            if (!EnsureChosen(failures, left, right, "live apply pair is ambiguous before key 6"))
                return;

            Arrange.ApplyDigit(NumberRow.CenterIndex);
            if (!ReadPair(left, right, out var halfLeft, out var halfRight))
            {
                Fail(failures, "live apply could not read the pair after key 6");
                return;
            }

            var half = NumberRow.Part(NumberRow.CenterIndex, work.Width);
            Expect(
                failures,
                "key 6 puts the divider at half",
                Near(halfLeft.Outer.Width, half) || Near(halfRight.Outer.Left, work.Left + half));

            ForegroundPair(left);
            Arrange.ApplyDigit(2);
            if (!ReadPair(left, right, out var movedLeft, out var movedRight))
            {
                Fail(failures, "live apply could not read the pair after key 3");
                return;
            }

            var third = NumberRow.Part(2, work.Width);
            Expect(
                failures,
                "another index moves the divider",
                (Near(movedLeft.Outer.Width, third) || Near(movedRight.Outer.Left, work.Left + third))
                    && !Near(movedLeft.Outer.Width, half));

            if (!Desktop.TryRead(pin, out var pinAfter) || pinAfter.Outer != pinBefore.Outer)
                Fail(failures, "live apply moved the topmost window");
            else
                Console.WriteLine($"live apply topmost stayed {Box(pinBefore.Outer)}");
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

    static bool EnsureChosen(List<string> failures, nint start, nint end, string scene)
    {
        ForegroundPair(start);
        if (ChosenPair() is { } choice && choice.Start == (long)start && choice.End == (long)end)
            return true;

        Fail(failures, scene);
        return false;
    }

    static SnapChoice.Choice? ChosenPair()
    {
        var windows = Desktop.TopLevel().Where(Pairing.IsCandidate).ToList();
        var desks = new List<DeskWindow>();
        foreach (var window in windows)
        {
            if (!Desktop.TryWorkArea(window.Outer, out var work))
                continue;
            desks.Add(new DeskWindow(window, work));
        }

        Desktop.TryWorkAreaAtCursor(out var cursorWork);
        return SnapChoice.Choose(desks, Desktop.Foreground(), cursorWork);
    }

    static void ForegroundPair(nint hwnd)
    {
        ShowWindow(hwnd, SwRestore);
        var foreground = GetForegroundWindow();
        var current = GetCurrentThreadId();
        var other = foreground == 0 ? 0 : GetWindowThreadProcessId(foreground, out _);
        if (other != 0 && other != current)
            AttachThreadInput(current, other, true);
        BringWindowToTop(hwnd);
        SetForegroundWindow(hwnd);
        if (other != 0 && other != current)
            AttachThreadInput(current, other, false);
    }

    static bool ReadPair(nint left, nint right, out WindowFacts leftFacts, out WindowFacts rightFacts)
    {
        leftFacts = default;
        rightFacts = default;
        return Desktop.TryRead(left, out leftFacts) && Desktop.TryRead(right, out rightFacts);
    }

    static WindowFacts Window(long hwnd, bool topmost, WindowBox box) =>
        new(hwnd, true, false, box, box, topmost);

    static bool Near(int a, int b) => Math.Abs(a - b) <= 2;

    static string Box(WindowBox box) => $"{box.Left},{box.Top},{box.Right},{box.Bottom}";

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

    [DllImport("user32.dll")]
    static extern bool ShowWindow(nint hwnd, int command);

    [DllImport("user32.dll")]
    static extern bool SetForegroundWindow(nint hwnd);

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern bool BringWindowToTop(nint hwnd);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint hwnd, out uint processId);

    [DllImport("user32.dll")]
    static extern bool AttachThreadInput(uint from, uint to, bool attach);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();
}
