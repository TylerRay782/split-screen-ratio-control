using SnapProbe;

namespace SplitRatio;

sealed class MainForm : Form
{
    const int WmHotkey = 0x0312;
    const int ModNorepeat = 0x4000;

    readonly CheckBox _ctrl = new() { Text = "Ctrl", Checked = true, AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _alt = new() { Text = "Alt", Checked = true, AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _shift = new() { Text = "Shift", AutoSize = true, ForeColor = Color.White };
    readonly CheckBox _win = new() { Text = "Win", AutoSize = true, ForeColor = Color.White };
    readonly ComboBox _key1 = ModeBox();
    readonly ComboBox _key0 = ModeBox();
    readonly Label _status = new() { AutoSize = false, Height = 48, ForeColor = Color.White, Dock = DockStyle.Bottom };
    readonly NotifyIcon _tray;
    bool _ready;

    public MainForm()
    {
        Text = "Split-screen ratio";
        Icon = AppIcon.Get();
        ShowIcon = true;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        ClientSize = new Size(420, 300);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.Black;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 11F);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(24),
            ColumnCount = 2,
            RowCount = 4,
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.Controls.Add(new Label { Text = "修饰键", ForeColor = Color.White, AutoSize = true }, 0, 0);
        var mods = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
        mods.Controls.AddRange([_ctrl, _alt, _shift, _win]);
        layout.Controls.Add(mods, 1, 0);
        layout.Controls.Add(new Label { Text = "数字 1", ForeColor = Color.White, AutoSize = true }, 0, 1);
        layout.Controls.Add(_key1, 1, 1);
        layout.Controls.Add(new Label { Text = "横线", ForeColor = Color.White, AutoSize = true }, 0, 2);
        layout.Controls.Add(_key0, 1, 2);
        layout.Controls.Add(new Label
        {
            Text = "顶排 1 在最左，6 在正中，横线在最右。",
            ForeColor = Color.White,
            AutoSize = true,
        }, 0, 3);
        layout.SetColumnSpan(layout.GetControlFromPosition(0, 3)!, 2);
        Controls.Add(layout);
        Controls.Add(_status);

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

        LoadSettings(SettingsFile.Load());
        _ctrl.CheckedChanged += (_, _) => Save();
        _alt.CheckedChanged += (_, _) => Save();
        _shift.CheckedChanged += (_, _) => Save();
        _win.CheckedChanged += (_, _) => Save();
        _key1.SelectedIndexChanged += (_, _) => Save();
        _key0.SelectedIndexChanged += (_, _) => Save();
        _ready = true;
        Save();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Desktop.ApplyBackdrop(Handle);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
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
                var outcome = Arrange.ApplyDigit(index, ReadSettings());
                _status.Text = $"{ReadSettings().ChordText()}+{DigitText(index)}  {outcome.Detail}  {outcome.Ratio:0.00}";
            }
            catch (InvalidOperationException ex)
            {
                _status.Text = ex.Message;
            }
        }

        base.WndProc(ref m);
    }

    void ShowSettings()
    {
        Show();
        WindowState = FormWindowState.Normal;
        Activate();
    }

    void ExitApp()
    {
        Unregister();
        _tray.Visible = false;
        Application.Exit();
    }

    void Save()
    {
        if (!_ready)
            return;
        var settings = ReadSettings();
        SettingsFile.Save(settings);
        Register(settings);
    }

    void LoadSettings(Settings settings)
    {
        _ctrl.Checked = settings.Ctrl;
        _alt.Checked = settings.Alt;
        _shift.Checked = settings.Shift;
        _win.Checked = settings.Win;
        _key1.SelectedIndex = settings.Key1 == EdgeMode.Fill ? 1 : 0;
        _key0.SelectedIndex = settings.KeyHyphen == EdgeMode.Fill ? 1 : 0;
    }

    Settings ReadSettings() => new()
    {
        Ctrl = _ctrl.Checked,
        Alt = _alt.Checked,
        Shift = _shift.Checked,
        Win = _win.Checked,
        Key1 = _key1.SelectedIndex == 1 ? EdgeMode.Fill : EdgeMode.Keep,
        KeyHyphen = _key0.SelectedIndex == 1 ? EdgeMode.Fill : EdgeMode.Keep,
    };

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
