using SnapProbe;

namespace SplitRatio;

static class SeamMotion
{
    public static double Smooth(double u)
    {
        u = Math.Clamp(u, 0, 1);
        return u * u * (3 - (2 * u));
    }

    public static double Progress(long now, long started, int durationMs)
    {
        if (durationMs < 1)
            durationMs = 1;
        return Math.Clamp((now - started) / (double)durationMs, 0, 1);
    }

    public static int Lerp(int from, int to, double eased) =>
        (int)Math.Round(from + ((to - from) * eased), MidpointRounding.AwayFromZero);

    public static WindowBox Lerp(WindowBox from, WindowBox to, double eased) => new(
        Lerp(from.Left, to.Left, eased),
        Lerp(from.Top, to.Top, eased),
        Lerp(from.Right, to.Right, eased),
        Lerp(from.Bottom, to.Bottom, eased));

    public static int Check()
    {
        if (Math.Abs(Smooth(0)) > 0.0001 || Math.Abs(Smooth(1) - 1) > 0.0001)
            return Fail("smooth ends");
        if (Lerp(0, 1440, Smooth(1)) != 1440)
            return Fail("arrival");

        var end = 0;
        var overshoot = 0;
        for (var t = 0; t <= 400; t += 16)
        {
            end = Lerp(0, 1440, Smooth(t / 400.0));
            if (end > 1440)
                overshoot = end - 1440;
        }

        if (end != 1440 || overshoot != 0)
            return Fail("duration");

        double x = 0;
        double from = 0;
        double to = 2000;
        var started = 0;
        double jump = -1;
        for (var t = 0; t <= 800; t += 16)
        {
            if (t == 208)
            {
                from = x;
                to = 500;
                started = t;
            }

            var next = from + ((to - from) * Smooth(Math.Clamp((t - started) / 400.0, 0, 1)));
            if (t == 208)
                jump = Math.Abs(next - x);
            x = next;
        }

        if (jump != 0 || (int)Math.Round(x) != 500)
            return Fail("retarget");
        if (Lerp(1000, 500, 0) != 1000)
            return Fail("hold");

        Console.WriteLine("motion-check pass");
        return 0;
    }

    static int Fail(string name)
    {
        Console.Error.WriteLine("motion-check fail " + name);
        return 1;
    }
}
