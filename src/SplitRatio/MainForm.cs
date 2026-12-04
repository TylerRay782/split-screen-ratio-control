using System.Diagnostics;
using SnapProbe;

namespace SplitRatio;

sealed class MainForm : Form
{
    const int WmHotkey = 0x0312;
    const int ModNorepeat = 0x4000;
    static readonly Color Ink = Color.FromArgb(32, 32, 36);

    readonly CheckBox _ctrl = new() { Text = "Ctrl", Checked = true, AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _alt = new() { Text = "Alt", Checked = true, AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _shift = new() { Text = "Shift", AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _win = new() { Text = "Win", AutoSize = true, ForeColor = Color.White };
    readonly ComboBox _key1 = ModeBox();
    readonly ComboBox _key0 = ModeBox();
    readonly NumericUpDown _speed = new() { Minimum = 50, Maximum = 2000, Increment = 50, Value = 400, Width = 120 };
    readonly Label[] _chords = new Label[NumberRow.LastIndex + 1];
    readonly TableLayoutPanel _layout;
    readonly Panel _host = new() { Dock = DockStyle.Fill, AutoScroll = false };
    readonly Label _release = new() { AutoSize = false, Height = 0, ForeColor = Color.White, Dock = DockStyle.Bottom };
    readonly Label _status = new() { AutoSize = false, Height = 48, ForeColor = Color.White, Dock = DockStyle.Bottom };
    readonly System.Windows.Forms.Timer _timer = new() { Interval = 16 };
    readonly NotifyIcon _tray;
    int _doublePress = 700;
    string? _releaseUrl;
    bool _ready;

    public MainForm()
    {
        Text = "Split-screen ratio";
        Icon = AppIcon.Get();
        ShowIcon = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(420, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Ink;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 11F);

        var listHeader = new Label { Text = "快捷键列表", AutoSize = true, ForeColor = Color.White };
        _layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Padding = new Padding(24),
            ColumnCount = 2,
            RowCount = 5 + NumberRow.LastIndex + 1,
            AutoSize = false,
        };
        _layout.ColumnStyles.Clear();
        _layout.RowStyles.Clear();
        _layout.AutoSize = true;
        _layout.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Math.Max(140, listHeader.PreferredWidth + 12)));
        _layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        for (var row = 0; row < _layout.RowCount; row++)
            _layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _layout.Controls.Add(new Label { Text = "修饰键", ForeColor = Color.White, AutoSize = true }, 0, 0);
        var mods = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        mods.Controls.AddRange([_ctrl, _alt, _shift, _win]);
        _layout.Controls.Add(mods, 1, 0);
        _layout.Controls.Add(new Label { Text = "数字 1", ForeColor = Color.White, AutoSize = true }, 0, 1);
        _layout.Controls.Add(_key1, 1, 1);
        _layout.Controls.Add(new Label { Text = "横线", ForeColor = Color.White, AutoSize = true }, 0, 2);
        _layout.Controls.Add(_key0, 1, 2);
        _layout.Controls.Add(new Label { Text = "动画毫秒", ForeColor = Color.White, AutoSize = true }, 0, 3);
        _layout.Controls.Add(_speed, 1, 3);
        _layout.Controls.Add(listHeader, 0, 4);
        _layout.Controls.Add(new Label { Text = "按键组合", ForeColor = Color.White, AutoSize = true }, 1, 4);
        for (var index = 0; index <= NumberRow.LastIndex; index++)
        {
            _layout.Controls.Add(new Label
            {
                Text = NumberRow.Label(index),
                ForeColor = Color.White,
                AutoSize = true,
            }, 0, 5 + index);
            var chord = new Label { ForeColor = Color.White, AutoSize = true };
            _chords[index] = chord;
            _layout.Controls.Add(chord, 1, 5 + index);
        }

        _host.Controls.Add(_layout);
        Controls.Add(_host);
        Controls.Add(_release);
        Controls.Add(_status);
        PaintInk(this);
        _release.Click += (_, _) => OpenRelease();

        _tray = new NotifyIcon
        {
            Icon = (Icon)AppIcon.Get().Clone(),
            Text = "Split-screen ratio",
            Visible = true,
        };
        var menu = new ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, _) => ShowSettings());
        menu.Items.Add("退出", null, (_, _) => ExitApp());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => ShowSettings();
        _timer.Tick += (_, _) =>
        {
            if (!Arrange.Step())
                _timer.Stop();
        };

        LoadSettings(SettingsFile.Load());
        _ctrl.CheckedChanged += (_, _) => Save();
        _alt.CheckedChanged += (_, _) => Save();
        _shift.CheckedChanged += (_, _) => Save();
        _win.CheckedChanged += (_, _) => Save();
        _key1.SelectedIndexChanged += (_, _) => Save();
        _key0.SelectedIndexChanged += (_, _) => Save();
        _speed.ValueChanged += (_, _) => Save();
        _ready = true;
        Save();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Desktop.ApplyBackdrop(Handle);
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        FitToContent();
        var local = typeof(Program).Assembly.GetName().Version ?? new Version(0, 1, 2);
        var result = await ReleaseCheck.Check(local, CancellationToken.None);
        if (IsDisposed)
            return;

        _release.Text = result.Text;
        _release.Height = Font.Height + 16;
        _releaseUrl = result.Kind == "newer" ? result.Url : null;
        _release.Cursor = _releaseUrl is null ? Cursors.Default : Cursors.Hand;
        FitToContent();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
        }

        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmHotkey)
        {
            var index = m.WParam.ToInt32() - 1;
            try
            {
                var outcome = Arrange.ApplyDigit(index, ReadSettings(), animate: true);
                if (Arrange.Running)
                    _timer.Start();
                _status.Text = $"{ReadSettings().ChordText()}+{DigitText(index)}  {outcome.Detail}  {outcome.Ratio:0.00}";
            }
            catch (InvalidOperationException ex)
            {
                _status.Text = ex.Message;
            }
        }

        base.WndProc(ref m);
    }

    static void PaintInk(Control root)
    {
        if (root is ComboBox or NumericUpDown)
            return;

        root.BackColor = Ink;
        root.ForeColor = Color.White;
        if (root is CheckBox box)
            box.UseVisualStyleBackColor = false;
        foreach (Control child in root.Controls)
            PaintInk(child);
    }

    void ShowSettings()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void ExitApp()
    {
        _timer.Stop();
        Unregister();
        _tray.Visible = false;
        Application.Exit();
    }

    void OpenRelease()
    {
        if (_releaseUrl is null)
            return;
        Process.Start(new ProcessStartInfo(_releaseUrl) { UseShellExecute = true });
    }

    void Save()
    {
        if (!_ready)
            return;
        var settings = ReadSettings();
        SettingsFile.Save(settings);
        RefreshChords(settings);
        Register(settings);
    }

    void LoadSettings(Settings settings)
    {
        _doublePress = settings.DoublePressMs <= 0 ? 700 : settings.DoublePressMs;
        _ctrl.Checked = settings.Ctrl;
        _alt.Checked = settings.Alt;
        _shift.Checked = settings.Shift;
        _win.Checked = settings.Win;
        _key1.SelectedIndex = settings.Key1 == EdgeMode.Fill ? 1 : 0;
        _key0.SelectedIndex = settings.KeyHyphen == EdgeMode.Fill ? 1 : 0;
        _speed.Value = Math.Clamp(settings.AnimationMs <= 0 ? 400 : settings.AnimationMs, 50, 2000);
        RefreshChords(settings);
    }

    void RefreshChords(Settings settings)
    {
        var chord = settings.ChordText();
        for (var index = 0; index <= NumberRow.LastIndex; index++)
            _chords[index].Text = chord + "+" + NumberRow.Label(index);
    }

    Settings ReadSettings() => new()
    {
        Ctrl = _ctrl.Checked,
        Alt = _alt.Checked,
        Shift = _shift.Checked,
        Win = _win.Checked,
        Key1 = _key1.SelectedIndex == 1 ? EdgeMode.Fill : EdgeMode.Keep,
        KeyHyphen = _key0.SelectedIndex == 1 ? EdgeMode.Fill : EdgeMode.Keep,
        DoublePressMs = _doublePress,
        AnimationMs = (int)_speed.Value,
    };

    void FitToContent()
    {
        var work = Screen.FromControl(this).WorkingArea;
        ClientSize = new Size(Math.Min(1100, work.Width - 80), Math.Min(1400, work.Height - 80));
        _layout.Width = _host.ClientSize.Width;
        PerformLayout();

        var right = 0;
        var bottom = 0;
        MeasureEdges(_layout, ref right, ref bottom);
        var width = right + 24;
        var height = bottom + _status.Height + _release.Height + 12;
        var scroll = height > work.Height - 48;
        if (scroll)
            height = work.Height - 48;
        if (width > work.Width - 48)
            width = work.Width - 48;
        ClientSize = new Size(width, height);
        _host.AutoScroll = scroll;
    }

    void MeasureEdges(Control parent, ref int right, ref int bottom)
    {
        foreach (Control child in parent.Controls)
        {
            var point = PointToClient(child.Parent!.PointToScreen(new Point(child.Right, child.Bottom)));
            right = Math.Max(right, point.X);
            bottom = Math.Max(bottom, point.Y);
            MeasureEdges(child, ref right, ref bottom);
        }
    }

    void Register(Settings settings)
    {
        Unregister();
        var mask = settings.HotkeyModifiers();
        if (mask == 0)
        {
            _status.Text = "至少选择一个修饰键。";
            return;
        }

        var failed = new List<string>();
        for (var index = 0; index <= NumberRow.LastIndex; index++)
        {
            if (!RegisterHotKey(Handle, index + 1, mask | ModNorepeat, Vk(index)))
                failed.Add(DigitText(index));
        }

        _status.Text = failed.Count == 0
            ? $"当前热键 {settings.ChordText()}+顶排"
            : "这些键没有注册成功：" + string.Join(" ", failed);
    }

    void Unregister()
    {
        for (var id = 1; id <= NumberRow.LastIndex + 1; id++)
            UnregisterHotKey(Handle, id);
    }

    static ComboBox ModeBox()
    {
        var box = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
        box.Items.AddRange(["留分割线", "铺满"]);
        box.SelectedIndex = 0;
        return box;
    }

    static int Vk(int index) => index switch
    {
        9 => 0x30,
        NumberRow.LastIndex => 0xBD,
        _ => 0x31 + index,
    };

    static string DigitText(int index) => NumberRow.Label(index);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool RegisterHotKey(nint hwnd, int id, int modifiers, int key);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool UnregisterHotKey(nint hwnd, int id);
}
