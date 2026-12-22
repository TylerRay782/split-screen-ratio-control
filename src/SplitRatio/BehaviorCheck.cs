using System.Reflection;
using System.Runtime.InteropServices;
using SnapProbe;

namespace SplitRatio;

static class BehaviorCheck
{
    const uint WsPopup = 0x80000000;
    const uint WsVisible = 0x10000000;
    const uint WsOverlappedWindow = 0x00CF0000;
    const uint ExToolWindow = 0x00000080;
    const uint ExNoActivate = 0x08000000;
    const uint ExTopmost = 0x00000008;
    const uint SwpShowWindow = 0x0040;
    const uint SwpNoActivate = 0x0010;
    const int SwShowNa = 8;
    const int SwRestore = 9;

    public static int Run()
    {
        var failures = new List<string>();
        CheckVertical(failures);
        CheckHotkeys(failures);
        CheckBinds(failures);
        CheckRecord(failures);
        CheckCloseDuringRecord(failures);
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

        var paired = Pairing.TryPair("vertical", DateTimeOffset.UnixEpoch, top, bottom, work);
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
            Pairing.TryPair("vertical", DateTimeOffset.UnixEpoch, top, pinnedBottom, work) is null);

        CheckLiveVertical(failures);
    }

    static void CheckLiveVertical(List<string> failures)
    {
        nint top = 0;
        nint bottom = 0;
        nint pin = 0;
        try
        {
            top = CreatePopup("BehaviorTop");
            bottom = CreatePopup("BehaviorBottom");
            if (!Desktop.TryRead(top, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
            {
                Fail(failures, "live vertical pair has no work area");
                return;
            }

            PlaceVertical(top, bottom, work, 0.4);
            var pinBox = new WindowBox(work.Left + 80, work.Top + 80, work.Left + 280, work.Top + 200);
            pin = CreateTopmostPopup(pinBox);
            if (!Desktop.TryRead(top, out var topFacts)
                || !Desktop.TryRead(bottom, out var bottomFacts)
                || !Desktop.TryRead(pin, out var before)
                || !before.Topmost)
            {
                Fail(failures, "live vertical windows were not read");
                return;
            }

            var live = Pairing.TryPair("vertical-live", DateTimeOffset.Now, topFacts, bottomFacts, work);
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
            Destroy(pin);
            Destroy(top);
            Destroy(bottom);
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

        var current = new Settings();
        Expect(failures, "default modifiers are Ctrl+Alt", current.HotkeyModifiers() == 0x0003);
        Expect(failures, "no modifier selected is a zero mask", new Settings
        {
            Ctrl = false,
            Alt = false,
            Shift = false,
            Win = false,
        }.HotkeyModifiers() == 0);

        nint first = 0;
        nint second = 0;
        try
        {
            first = CreateMessageWindow();
            second = CreateMessageWindow();
            var none = new Settings { Ctrl = false, Alt = false, Shift = false, Win = false };
            var closed = Hotkeys.Register(first, none);
            Expect(failures, "registration fails closed when no modifier is selected", closed is null);

            var stolen = Hotkeys.Register(second, current);
            Expect(
                failures,
                "fail-closed registration leaves the 13 chords free",
                stolen is { Count: 0 });
            Hotkeys.Unregister(second);

            var registered = Hotkeys.Register(first, current);
            if (registered is null)
            {
                Fail(failures, "current modifiers did not register");
            }
            else if (registered.Count != 0)
            {
                Fail(failures, "these top-row chords did not register: " + string.Join(" ", registered));
            }
            else
            {
                Console.WriteLine("live hotkeys registered 13");
            }
        }
        catch (Exception ex)
        {
            Fail(failures, "live OS registration unverified: " + ex.Message);
        }
        finally
        {
            if (first != 0)
                Hotkeys.Unregister(first);
            if (second != 0)
                Hotkeys.Unregister(second);
            Destroy(first);
            Destroy(second);
        }
    }

    static void CheckBinds(List<string> failures)
    {
        var defaults = new Settings();
        defaults.EnsureBinds();
        Expect(failures, "default left chord is Ctrl+Alt+Left", defaults.Left is { Ctrl: true, Alt: true, Key: 0x25 });
        Expect(failures, "default right chord is Ctrl+Alt+Right", defaults.Right is { Ctrl: true, Alt: true, Key: 0x27 });
        Expect(failures, "default key 6 stays Ctrl+Alt+6", defaults.Ratio is { Length: 11 } && defaults.Ratio[5].Key == 0x36);
        Expect(failures, "default chords keep Ctrl+Alt", defaults.Ratio![0].Text() == "Ctrl+Alt+1" && defaults.Left!.Text() == "Ctrl+Alt+Left");

        var path = SettingsFile.Path;
        var backup = File.Exists(path) ? File.ReadAllText(path) : null;
        try
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
            File.WriteAllText(path, """
                {
                  "Ctrl": true,
                  "Alt": true,
                  "Shift": false,
                  "Win": false,
                  "Key1": 0,
                  "Key0": 0,
                  "DoublePressMs": 700,
                  "AnimationMs": 400
                }
                """);
            var loaded = SettingsFile.Load();
            Expect(
                failures,
                "old settings keep default Ctrl+Alt top-row chords",
                loaded.Ratio is { Length: 11 }
                    && loaded.Ratio[5].Text() == "Ctrl+Alt+6"
                    && loaded.Left!.Text() == "Ctrl+Alt+Left"
                    && loaded.Right!.Text() == "Ctrl+Alt+Right");

            loaded.Ratio![5] = new Chord { Ctrl = true, Alt = true, Shift = true, Key = 0x36 };
            loaded.Left = new Chord { Ctrl = true, Shift = true, Key = 0x25 };
            SettingsFile.Save(loaded);
            var again = SettingsFile.Load();
            Expect(
                failures,
                "rebound chords persist in settings.json",
                again.Ratio![5].Text() == "Ctrl+Alt+Shift+6" && again.Left!.Text() == "Ctrl+Shift+Left");
            Console.WriteLine("rebind persisted " + again.Ratio![5].Text() + " " + again.Left!.Text());
        }
        catch (Exception ex)
        {
            Fail(failures, "rebind persistence unverified: " + ex.Message);
        }
        finally
        {
            if (backup is null)
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            else
            {
                File.WriteAllText(path, backup);
            }
        }
    }

    static void CheckRecord(List<string> failures)
    {
        try
        {
            if (!ChordRecord.TryObserve(0x87, 2000, out var elapsedMs))
            {
                Fail(failures, "recording did not observe a real key");
                return;
            }

            Console.WriteLine($"record observed vk 135 in {elapsedMs} ms");
        }
        catch (Exception ex)
        {
            Fail(failures, "recording measurement unverified: " + ex.Message);
        }
    }

    static void CheckCloseDuringRecord(List<string> failures)
    {
        var path = SettingsFile.Path;
        var backup = File.Exists(path) ? File.ReadAllText(path) : null;
        MainForm? form = null;
        nint probe = 0;
        try
        {
            form = new MainForm();
            form.Show();
            Application.DoEvents();

            if (!StartRecord(form, failures))
                return;

            form.Close();
            Application.DoEvents();
            Expect(failures, "closing settings while recording hides the window", !form.Visible && !form.IsDisposed);
            ExpectRecordStopped(failures, form, "closing settings while recording");
            ExpectHotkeysRestored(failures, ref probe, "closing settings while recording restores hotkeys");

            form.Show();
            Application.DoEvents();
            if (!StartRecord(form, failures))
                return;

            form.Hide();
            Application.DoEvents();
            ExpectRecordStopped(failures, form, "hiding settings while recording");
            ExpectHotkeysRestored(failures, ref probe, "hiding settings while recording restores hotkeys");

            form.Show();
            form.WindowState = FormWindowState.Normal;
            Application.DoEvents();
            if (!StartRecord(form, failures))
                return;

            form.WindowState = FormWindowState.Minimized;
            Application.DoEvents();
            Expect(
                failures,
                "minimizing settings while recording keeps the window visible",
                form.Visible && form.WindowState == FormWindowState.Minimized);
            ExpectRecordStopped(failures, form, "minimizing settings while recording");
            ExpectHotkeysRestored(failures, ref probe, "minimizing settings while recording restores hotkeys");

            form.WindowState = FormWindowState.Normal;
            form.Show();
            Application.DoEvents();
            CheckDuplicateRestoresLabel(failures, form);
            CheckModifierCancelsRecord(failures, form);
            Console.WriteLine("close during record restored hotkeys");
        }
        catch (Exception ex)
        {
            Fail(failures, "close during record unverified: " + ex.Message);
        }
        finally
        {
            if (probe != 0)
            {
                Hotkeys.Unregister(probe);
                Destroy(probe);
            }

            form?.Dispose();
            if (backup is null)
            {
                if (File.Exists(path))
                    File.Delete(path);
            }
            else
            {
                File.WriteAllText(path, backup);
            }
        }
    }

    static bool StartRecord(MainForm form, List<string> failures)
    {
        var begin = typeof(MainForm).GetMethod("BeginRecord", BindingFlags.Instance | BindingFlags.NonPublic);
        var recording = typeof(MainForm).GetField("_recording", BindingFlags.Instance | BindingFlags.NonPublic);
        var record = RecordOf(form);
        if (begin is null || recording is null || record is null)
        {
            Fail(failures, "close during record could not reach recording state");
            return false;
        }

        begin.Invoke(form, [1]);
        Application.DoEvents();
        var active = (int)recording.GetValue(form)! != 0 && record.Running;
        Expect(failures, "clicking a chord starts recording", active);
        return active;
    }

    static void ExpectRecordStopped(List<string> failures, MainForm form, string scene)
    {
        var recording = typeof(MainForm).GetField("_recording", BindingFlags.Instance | BindingFlags.NonPublic);
        var record = RecordOf(form);
        Expect(
            failures,
            scene + " stops the hook",
            recording is not null && record is not null && (int)recording.GetValue(form)! == 0 && !record.Running);
    }

    static void ExpectHotkeysRestored(List<string> failures, ref nint probe, string name)
    {
        if (probe == 0)
            probe = CreateMessageWindow();
        else
            Hotkeys.Unregister(probe);

        var taken = Hotkeys.Register(probe, SettingsFile.Load());
        Expect(failures, name, taken is { Count: > 0 });
        Hotkeys.Unregister(probe);
    }

    static ChordRecord? RecordOf(MainForm form) =>
        typeof(MainForm).GetField("_record", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(form) as ChordRecord;

    static void CheckDuplicateRestoresLabel(List<string> failures, MainForm form)
    {
        if (!StartRecord(form, failures))
            return;

        var labels = typeof(MainForm).GetField("_chords", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(form) as Label[];
        var finish = typeof(MainForm).GetMethod("FinishRecord", BindingFlags.Instance | BindingFlags.NonPublic);
        var settings = SettingsFile.Load();
        settings.EnsureBinds();
        if (labels is null || finish is null || settings.Ratio is null)
        {
            Fail(failures, "duplicate conflict could not reach the chord label");
            return;
        }

        var previous = settings.Ratio[0].Text();
        labels[0].Text = "Ctrl+Alt+2";
        finish.Invoke(form, [settings.Ratio[1].Copy()]);
        Application.DoEvents();
        Expect(failures, "duplicate conflict restores the previous chord label", labels[0].Text == previous);
        ExpectRecordStopped(failures, form, "duplicate conflict");
    }

    static void CheckModifierCancelsRecord(List<string> failures, MainForm form)
    {
        if (!StartRecord(form, failures))
            return;

        var shift = typeof(MainForm).GetField("_shift", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(form) as CheckBox;
        if (shift is null)
        {
            Fail(failures, "modifier change during record could not reach the Shift box");
            return;
        }

        shift.Checked = !shift.Checked;
        Application.DoEvents();
        ExpectRecordStopped(failures, form, "changing modifiers while recording");
    }

    static void CheckLiveApply(List<string> failures)
    {
        nint left = 0;
        nint right = 0;
        nint pin = 0;
        try
        {
            left = CreatePopup("BehaviorLeft");
            right = CreatePopup("BehaviorRight");
            if (!Desktop.TryRead(left, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
            {
                Fail(failures, "live apply pair has no work area");
                return;
            }

            var pinBox = new WindowBox(work.Left + 80, work.Top + 80, work.Left + 280, work.Top + 200);
            pin = CreateTopmostPopup(pinBox);
            if (!Desktop.TryRead(pin, out var pinBefore) || !pinBefore.Topmost)
            {
                Fail(failures, "live apply topmost window was not read");
                return;
            }

            PlaceHorizontal(left, right, work, 0.3);
            ForegroundPair(left);
            Console.WriteLine("foregrounded the test pair");

            CheckDoublePress(failures, left, right, work);
            RestorePair(left, right);
            PlaceHorizontal(left, right, work, 0.3);
            ForegroundPair(left);
            CheckFillRight(failures, left, right, work);
            RestorePair(left, right);
            PlaceHorizontal(left, right, work, 0.3);
            ForegroundPair(left);
            CheckFillLeft(failures, left, right, work);
            RestorePair(left, right);
            PlaceHorizontal(left, right, work, 0.5);
            ForegroundPair(left);
            CheckNudge(failures, left, right, work);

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
            Destroy(pin);
            Destroy(left);
            Destroy(right);
        }
    }

    static void CheckDoublePress(List<string> failures, nint left, nint right, WindowBox work)
    {
        var settings = KeepSettings();
        var part = NumberRow.Part(2, work.Width);
        if (!EnsureChosen(failures, left, right, "double press pair is ambiguous before key 3"))
            return;

        Arrange.ApplyDigit(2, settings);
        if (!ReadPair(left, right, out var firstLeft, out var firstRight))
        {
            Fail(failures, "double press could not read the pair after the first key 3");
            return;
        }

        Expect(
            failures,
            "first key 3 places the original left window on the left",
            firstLeft.Outer.Left <= firstRight.Outer.Left);
        Expect(
            failures,
            "first key 3 keeps the divider",
            Near(firstLeft.Outer.Width, part) || Near(firstRight.Outer.Left, work.Left + part));

        ForegroundPair(left);
        Arrange.ApplyDigit(2, settings);
        if (!ReadPair(left, right, out var swappedLeft, out var swappedRight))
        {
            Fail(failures, "double press could not read the pair after the second key 3");
            return;
        }

        Expect(
            failures,
            "two presses of key 3 within 700 ms swap sides",
            swappedRight.Outer.Left < swappedLeft.Outer.Left);
        Expect(
            failures,
            "two presses of key 3 keep the divider",
            Near(swappedRight.Outer.Width, part) || Near(swappedLeft.Outer.Left, work.Left + part));

        Thread.Sleep(settings.DoublePressMs + 50);
        ForegroundPair(right);
        Arrange.ApplyDigit(2, settings);
        if (!ReadPair(left, right, out var lateLeft, out var lateRight))
        {
            Fail(failures, "double press could not read the pair after the late key 3");
            return;
        }

        Expect(
            failures,
            "a press after 700 ms does not swap sides",
            lateRight.Outer.Left < lateLeft.Outer.Left);
        Expect(
            failures,
            "a press after 700 ms keeps the divider",
            Near(lateRight.Outer.Width, part) || Near(lateLeft.Outer.Left, work.Left + part));
    }

    static void CheckFillRight(List<string> failures, nint left, nint right, WindowBox work)
    {
        var settings = KeepSettings();
        settings.Key1 = EdgeMode.Fill;
        var saved = 0;
        if (Desktop.TryRead(left, out var before))
            saved = before.Outer.Width;

        if (!EnsureChosen(failures, left, right, "fill key 1 pair is ambiguous"))
            return;

        Arrange.ApplyDigit(0, settings);
        if (!Desktop.TryRead(left, out var filledLeft) || !Desktop.TryRead(right, out var filledRight))
        {
            Fail(failures, "fill key 1 could not read the pair");
            return;
        }

        Expect(failures, "fill key 1 minimizes the left window", filledLeft.Minimized);
        Expect(
            failures,
            "fill key 1 fills the right window",
            NearBox(filledRight.Outer, work) || filledRight.Outer.Width >= work.Width - 16);

        ForegroundPair(right);
        Arrange.ApplyDigit(0, settings);
        if (!ReadPair(left, right, out var restoredLeft, out var restoredRight))
        {
            Fail(failures, "repeat fill key 1 could not read the restored pair");
            return;
        }

        Expect(failures, "repeat fill key 1 restores the left window", !restoredLeft.Minimized && restoredLeft.Visible);
        Expect(
            failures,
            "repeat fill key 1 restores the saved divider",
            Near(restoredLeft.Outer.Width, saved) && restoredLeft.Outer.Left <= restoredRight.Outer.Left);
    }

    static void CheckFillLeft(List<string> failures, nint left, nint right, WindowBox work)
    {
        var settings = KeepSettings();
        settings.KeyHyphen = EdgeMode.Fill;
        var saved = 0;
        if (Desktop.TryRead(left, out var before))
            saved = before.Outer.Width;

        if (!EnsureChosen(failures, left, right, "fill hyphen pair is ambiguous"))
            return;

        Arrange.ApplyDigit(NumberRow.LastIndex, settings);
        if (!Desktop.TryRead(left, out var filledLeft) || !Desktop.TryRead(right, out var filledRight))
        {
            Fail(failures, "fill hyphen could not read the pair");
            return;
        }

        Expect(failures, "fill hyphen minimizes the right window", filledRight.Minimized);
        Expect(
            failures,
            "fill hyphen fills the left window",
            NearBox(filledLeft.Outer, work) || filledLeft.Outer.Width >= work.Width - 16);

        ForegroundPair(left);
        Arrange.ApplyDigit(NumberRow.LastIndex, settings);
        if (!ReadPair(left, right, out var restoredLeft, out var restoredRight))
        {
            Fail(failures, "repeat fill hyphen could not read the restored pair");
            return;
        }

        Expect(failures, "repeat fill hyphen restores the right window", !restoredRight.Minimized && restoredRight.Visible);
        Expect(
            failures,
            "repeat fill hyphen restores the saved divider",
            Near(restoredLeft.Outer.Width, saved) && restoredLeft.Outer.Left <= restoredRight.Outer.Left);
    }

    static void CheckNudge(List<string> failures, nint left, nint right, WindowBox work)
    {
        var settings = KeepSettings();
        if (!EnsureChosen(failures, left, right, "nudge pair is ambiguous"))
            return;
        if (!Desktop.TryRead(left, out var before))
        {
            Fail(failures, "nudge could not read the left window");
            return;
        }

        var step = Math.Max(1, (int)Math.Round(work.Width / 10.0, MidpointRounding.AwayFromZero));
        Arrange.ApplyNudge(1, settings);
        if (!ReadPair(left, right, out var movedLeft, out var movedRight))
        {
            Fail(failures, "nudge right could not read the pair");
            return;
        }

        Expect(
            failures,
            "right moves the divider by one tenth",
            Near(movedLeft.Outer.Width, before.Outer.Width + step) || Near(movedRight.Outer.Left, before.Outer.Right + step));
        Expect(
            failures,
            "right keeps both sides visible",
            movedLeft.Outer.Width > 0 && movedRight.Outer.Width > 0 && !movedLeft.Minimized && !movedRight.Minimized);

        ForegroundPair(left);
        Arrange.ApplyNudge(-1, settings);
        if (!ReadPair(left, right, out var backLeft, out var backRight))
        {
            Fail(failures, "nudge left could not read the pair");
            return;
        }

        Expect(
            failures,
            "left moves the divider by one tenth",
            Near(backLeft.Outer.Width, before.Outer.Width) || Near(backRight.Outer.Left, before.Outer.Right));
        Expect(
            failures,
            "left keeps both sides visible",
            backLeft.Outer.Width > 0 && backRight.Outer.Width > 0);

        for (var i = 0; i < 12; i++)
        {
            ForegroundPair(left);
            Arrange.ApplyNudge(1, settings);
        }

        if (!ReadPair(left, right, out var edgeLeft, out var edgeRight))
        {
            Fail(failures, "nudge clamp could not read the pair");
            return;
        }

        Expect(
            failures,
            "repeated right clamps with both sides visible",
            edgeLeft.Outer.Width > 0 && edgeRight.Outer.Width > 0 && !edgeLeft.Minimized && !edgeRight.Minimized);
        Console.WriteLine($"nudge step {step} from {before.Outer.Width} to {movedLeft.Outer.Width}");
    }

    static Settings KeepSettings() => new()
    {
        Ctrl = true,
        Alt = true,
        Key1 = EdgeMode.Keep,
        KeyHyphen = EdgeMode.Keep,
        DoublePressMs = 700,
        AnimationMs = 400,
    };

    static void PlaceHorizontal(nint left, nint right, WindowBox work, double ratio)
    {
        var split = work.Left + (int)Math.Round(ratio * work.Width, MidpointRounding.AwayFromZero);
        Desktop.Fit(left, new WindowBox(work.Left, work.Top, split, work.Bottom));
        Desktop.Fit(right, new WindowBox(split, work.Top, work.Right, work.Bottom));
    }

    static void PlaceVertical(nint top, nint bottom, WindowBox work, double ratio)
    {
        var split = work.Top + (int)Math.Round(ratio * work.Height, MidpointRounding.AwayFromZero);
        Desktop.Fit(top, new WindowBox(work.Left, work.Top, work.Right, split));
        Desktop.Fit(bottom, new WindowBox(work.Left, split, work.Right, work.Bottom));
    }

    static void RestorePair(nint left, nint right)
    {
        Desktop.Restore(left);
        Desktop.Restore(right);
        ShowWindow(left, SwRestore);
        ShowWindow(right, SwRestore);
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

    static nint CreatePopup(string title)
    {
        var hwnd = CreateWindowExW(
            0,
            "Static",
            title,
            WsOverlappedWindow | WsVisible,
            0,
            0,
            100,
            100,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException("CreateWindowEx failed for " + title);
        ShowWindow(hwnd, SwShowNa);
        return hwnd;
    }

    static nint CreateTopmostPopup(WindowBox box)
    {
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate | ExTopmost,
            "Static",
            "BehaviorPin",
            WsPopup,
            box.Left,
            box.Top,
            box.Width,
            box.Height,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException("CreateWindowEx failed for the topmost popup");
        if (!SetWindowPos(hwnd, new nint(-1), box.Left, box.Top, box.Width, box.Height, SwpShowWindow | SwpNoActivate))
            throw new InvalidOperationException("SetWindowPos failed for the topmost popup");
        ShowWindow(hwnd, SwShowNa);
        return hwnd;
    }

    static nint CreateMessageWindow()
    {
        var hwnd = CreateWindowExW(
            ExToolWindow | ExNoActivate,
            "Static",
            "BehaviorHotkey",
            WsPopup,
            0,
            0,
            0,
            0,
            0,
            0,
            GetModuleHandleW(null),
            0);
        if (hwnd == 0)
            throw new InvalidOperationException("CreateWindowEx failed for hotkey registration");
        return hwnd;
    }

    static void Destroy(nint hwnd)
    {
        if (hwnd != 0)
            DestroyWindow(hwnd);
    }

    static WindowFacts Window(long hwnd, bool topmost, WindowBox box) =>
        new(hwnd, true, false, box, box, box, 1, topmost);

    static bool Near(int a, int b) => Math.Abs(a - b) <= 2;

    static bool NearBox(WindowBox a, WindowBox b) =>
        Near(a.Left, b.Left) && Near(a.Top, b.Top) && Near(a.Right, b.Right) && Near(a.Bottom, b.Bottom);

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

    [DllImport("user32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    static extern nint CreateWindowExW(
        uint exStyle,
        string className,
        string windowName,
        uint style,
        int x,
        int y,
        int width,
        int height,
        nint parent,
        nint menu,
        nint instance,
        nint param);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool DestroyWindow(nint hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(nint hwnd, nint insertAfter, int x, int y, int width, int height, uint flags);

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

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    static extern nint GetModuleHandleW(string? moduleName);
}
