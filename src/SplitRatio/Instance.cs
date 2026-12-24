namespace SplitRatio;

static class Instance
{
    const string MutexName = @"Local\SplitRatio.Host";
    static Mutex? _mutex;

    public static bool TryOwn()
    {
        _mutex = new Mutex(true, MutexName, out var createdNew);
        if (createdNew)
            return true;

        _mutex.Dispose();
        _mutex = null;
        return false;
    }

    public static void NotifyAlreadyRunning()
    {
        using var tray = new NotifyIcon
        {
            Icon = (Icon)AppIcon.Get().Clone(),
            Text = Host.HoverText(),
            Visible = true,
        };
        tray.ShowBalloonTip(
            4000,
            "已经在运行",
            "看右下角托盘图标。按 Ctrl+Alt 加顶排键即可改比例。",
            ToolTipIcon.Info);

        var until = Environment.TickCount64 + 2500;
        while (Environment.TickCount64 < until)
        {
            Application.DoEvents();
            Thread.Sleep(40);
        }

        tray.Visible = false;
    }

    public static bool TakeFirstRun()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SplitRatio");
        var marker = Path.Combine(dir, "shown-usage");
        if (File.Exists(marker))
            return false;

        Directory.CreateDirectory(dir);
        File.WriteAllText(marker, "");
        return true;
    }
}
