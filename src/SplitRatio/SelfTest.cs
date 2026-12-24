using System.Globalization;

namespace SplitRatio;

static class SelfTest
{
    public static int Run()
    {
        nint left = 0;
        nint right = 0;
        try
        {
            (left, right) = CheckWindows.CreatePair();
            if (!Desktop.TryRead(left, out var seed) || !Desktop.TryWorkArea(seed.Outer, out var work))
                throw new InvalidOperationException("读不到工作区");

            CheckWindows.PlaceHorizontal(left, right, work, 0.5);
            var first = Measure(left, right, work);
            CheckWindows.PlaceHorizontal(left, right, work, 0.3);
            var second = Measure(left, right, work);

            if (first.Axis != Axis.Horizontal || second.Axis != Axis.Horizontal
                || first.Ratio.Value <= 0.4
                || second.Ratio.Value >= 0.4)
            {
                Console.Error.WriteLine(
                    $"比例不符合要求。第一次必须大于 0.4，第二次必须小于 0.4。实际 {FormatRatio(first.Ratio)} -> {FormatRatio(second.Ratio)}。");
                return 1;
            }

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
            CheckWindows.Destroy(left);
            CheckWindows.Destroy(right);
        }
    }

    static SnapPair Measure(nint left, nint right, WindowBox work)
    {
        if (!Desktop.TryRead(left, out var a) || !Desktop.TryRead(right, out var b))
            throw new InvalidOperationException("读不到窗口矩形");

        if (Pairing.TryPair(a, b, work) is not { } pair)
        {
            throw new InvalidOperationException(
                $"两个窗口没有配成一对。外框 {BoxText(a.Outer)} 和 {BoxText(b.Outer)}，工作区 {BoxText(work)}，可见 {a.Visible}/{b.Visible}，最小化 {a.Minimized}/{b.Minimized}");
        }

        return pair;
    }

    static string FormatRatio(Ratio ratio)
    {
        var text = ratio.Value.ToString("0.0#####", CultureInfo.InvariantCulture);
        return text.Contains('.') ? text : text + ".0";
    }

    static string BoxText(WindowBox box) => $"{box.Left},{box.Top},{box.Right},{box.Bottom}";
}
