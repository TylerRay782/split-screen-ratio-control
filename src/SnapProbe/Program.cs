using System.Globalization;
using System.Threading;

namespace SnapProbe;

static class Program
{
    static int _stop;

    [STAThread]
    static int Main(string[] args)
    {
        Win32.EnableDpiAwareness();
        if (args.Length == 0)
            return Watch();
        if (args.Length == 1 && args[0] == "--self-test")
            return SelfTest();
        if (args.Length == 1 && args[0] == "--check-choice")
            return ChoiceCheck.Run();

        Console.Error.WriteLine("用法：SnapProbe [--self-test|--check-choice]");
        return 1;
    }

    static int Watch()
    {
        nint[] hooks;
        try
        {
            hooks = Win32.InstallHooks(Record);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }

        var threadId = Win32.CurrentThreadId;
        Win32.EnsureMessageQueue();
        Console.CancelKeyPress += (_, e) =>
        {
            if (Interlocked.Exchange(ref _stop, 1) == 0)
            {
                e.Cancel = true;
                Win32.RequestQuit(threadId);
            }
        };

        try
        {
            return Win32.PumpUntilQuit();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        finally
        {
            Win32.Unhook(hooks);
        }
    }

    static void Record(string eventName, nint hwnd)
    {
        if (!Win32.TryRead(hwnd, out var self) || !Pairing.IsCandidate(self))
            return;
        if (!Win32.TryWorkArea(self.Outer, out var work))
            return;

        foreach (var other in Win32.TopLevelHandles())
        {
            if (other == hwnd || !Win32.TryRead(other, out var facts))
                continue;

            if (Pairing.TryPair(eventName, DateTimeOffset.Now, self, facts, work) is not { } sample)
                continue;

            ProbeLog.Append(InWorkingDirectory("probe-log.jsonl"), sample);
        }
    }

    static int SelfTest()
    {
        nint left = 0;
        nint right = 0;
        try
        {
            if (!Ratio.TryFromParts(1, 2, out var half) || !Ratio.TryFromParts(3, 10, out var thirty))
                throw new InvalidOperationException("无法表示自测比例");
            if (!Ratio.TryFromParts(2, 5, out var limit))
                throw new InvalidOperationException("无法表示 0.4");

            var work = Win32.PrimaryWorkArea();
            (left, right) = Win32.CreatePair();
            Win32.PlaceHorizontal(left, right, work, half);
            var first = Measure(left, right, work);
            Win32.PlaceHorizontal(left, right, work, thirty);
            var second = Measure(left, right, work);

            if (first.Axis != Axis.Horizontal || second.Axis != Axis.Horizontal
                || !first.Ratio.GreaterThan(limit)
                || !second.Ratio.LessThan(limit))
            {
                Console.Error.WriteLine(
                    $"比例不符合要求。第一次必须大于 0.4，第二次必须小于 0.4。实际 {FormatRatio(first.Ratio)} -> {FormatRatio(second.Ratio)}。{Describe(first)}。{Describe(second)}");
                return 1;
            }

            ProbeLog.Overwrite(InWorkingDirectory("self-test-log.jsonl"), [first, second]);
            Console.WriteLine($"{FormatRatio(first.Ratio)} -> {FormatRatio(second.Ratio)}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
        finally
        {
            Win32.Destroy(left);
            Win32.Destroy(right);
        }
    }

    static ProbeSample Measure(nint left, nint right, WindowBox work)
    {
        if (!Win32.TryRead(left, out var a) || !Win32.TryRead(right, out var b))
            throw new InvalidOperationException("读不到窗口矩形");

        if (Pairing.TryPair("SELF_TEST", DateTimeOffset.Now, a, b, work) is not { } sample)
        {
            throw new InvalidOperationException(
                $"两个窗口没有配成一对。外框 {BoxText(a.Outer)} 和 {BoxText(b.Outer)}，GetWindowRect {BoxText(a.GetWindowRect)} 和 {BoxText(b.GetWindowRect)}，工作区 {BoxText(work)}，可见 {a.Visible}/{b.Visible}，最小化 {a.Minimized}/{b.Minimized}");
        }

        return sample;
    }

    static string Describe(ProbeSample sample)
    {
        var start = sample.StartDWMWA_EXTENDED_FRAME_BOUNDS ?? sample.StartGetWindowRect;
        return $"轴 {sample.Axis}，比例 {FormatRatio(sample.Ratio)}，起点宽 {start.Width}，工作区宽 {sample.WorkArea.Width}";
    }

    static string FormatRatio(Ratio ratio)
    {
        var text = ratio.Value.ToString("0.0#####", CultureInfo.InvariantCulture);
        return text.Contains('.') ? text : text + ".0";
    }

    static string BoxText(WindowBox box) => $"{box.Left},{box.Top},{box.Right},{box.Bottom}";

    static string InWorkingDirectory(string fileName) =>
        Path.Combine(Environment.CurrentDirectory, fileName);
}
