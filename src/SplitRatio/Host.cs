namespace SplitRatio;

sealed class Host : Form
{
    const int WmHotkey = 0x0312;
    const int MissQuietMs = 4000;
    readonly NotifyIcon _tray;
    long _missAt;

    public Host()
    {
        ShowInTaskbar = false;
        _tray = new NotifyIcon
        {
            Icon = (Icon)AppIcon.Get().Clone(),
            Text = HoverText(),
            Visible = true,
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("用法", null, (_, _) => ShowUsage());
        menu.Items.Add("退出", null, (_, _) => Quit());
        _tray.ContextMenuStrip = menu;
    }

    internal static string HoverText()
    {
        const string text = "Split-screen ratio · Ctrl+Alt+顶排键";
        return text.Length <= 63 ? text : text[..63];
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var failed = Hotkeys.Register(Handle);
        if (Instance.TakeFirstRun())
        {
            _tray.ShowBalloonTip(
                5000,
                "可以改分割线了",
                "先用 Win+Left 和 Win+Right 贴靠。再按住 Ctrl+Alt，按顶排键。6 在正中。",
                ToolTipIcon.Info);
        }

        if (failed.Count == 0)
            return;

        if (failed.Count == Hotkeys.LastId)
        {
            _tray.ShowBalloonTip(
                5000,
                "快捷键都没能启用",
                "Ctrl+Alt 加顶排键被其他程序占用。关掉那个程序后，退出并重新打开 Split-screen ratio。",
                ToolTipIcon.Warning);
            return;
        }

        var keys = string.Join(" ", failed.Select(KeyName));
        _tray.ShowBalloonTip(
            5000,
            "有的快捷键没能启用",
            "这些键被其他程序占用：" + keys + "。关掉那个程序后，退出并重新打开 Split-screen ratio。",
            ToolTipIcon.Warning);
    }

    static string KeyName(int id) => id switch
    {
        10 => "0",
        11 => "-",
        _ => id.ToString(),
    };

    protected override void SetVisibleCore(bool value)
    {
        if (!IsHandleCreated)
            CreateHandle();
        base.SetVisibleCore(false);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey)
        {
            try
            {
                Arrange.ApplyDigit(m.WParam.ToInt32() - 1);
            }
            catch (InvalidOperationException)
            {
                TellMiss();
            }
        }

        base.WndProc(ref m);
    }

    void ShowUsage()
    {
        _tray.ShowBalloonTip(
            5000,
            "怎么改分割线",
            "先用 Win+Left 和 Win+Right 贴靠。再按住 Ctrl+Alt，按顶排键。6 在正中。",
            ToolTipIcon.Info);
    }

    void TellMiss()
    {
        var now = Environment.TickCount64;
        if (now - _missAt < MissQuietMs)
            return;

        _missAt = now;
        _tray.ShowBalloonTip(
            4000,
            "现在改不了比例",
            "先把要调整的窗口放到前面，或用 Win+Left / Win+Right 贴靠。置顶窗口不会被移动。",
            ToolTipIcon.Info);
    }

    void Quit()
    {
        Hotkeys.Unregister(Handle);
        _tray.Visible = false;
        var icon = _tray.Icon;
        var menu = _tray.ContextMenuStrip;
        _tray.Dispose();
        icon?.Dispose();
        menu?.Dispose();
        Application.Exit();
    }
}
