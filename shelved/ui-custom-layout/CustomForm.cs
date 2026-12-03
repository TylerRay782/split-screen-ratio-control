using SnapProbe;

namespace SplitRatio;

sealed class CustomForm : Form
{
    readonly Panel _top = new() { Dock = DockStyle.Top, Height = 72 };
    readonly Panel _bottom = new() { Dock = DockStyle.Bottom, Height = 72 };
    readonly CheckBox _even = new()
    {
        Name = "even",
        Text = "始终为平均比例",
        Appearance = Appearance.Button,
        AutoSize = true,
        ForeColor = Color.White,
        BackColor = Color.FromArgb(48, 48, 48),
        FlatStyle = FlatStyle.Flat,
        Margin = new Padding(8, 16, 16, 8),
    };
    readonly Button _save = new()
    {
        Name = "save",
        Text = "保存",
        Size = new Size(96, 36),
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.WhiteSmoke,
        ForeColor = Color.Black,
    };
    readonly Button _done = new()
    {
        Name = "done",
        Text = "完成",
        Size = new Size(96, 36),
        FlatStyle = FlatStyle.Flat,
        BackColor = Color.FromArgb(48, 48, 48),
        ForeColor = Color.White,
    };
    readonly CheckBox[] _keys = new CheckBox[LineLayout.Count];
    LineLayout _board;
    LineLayout _saved;
    int? _drag;

    public CustomForm(Settings settings)
        : this(settings, Screen.FromPoint(Cursor.Position).Bounds)
    {
    }

    public CustomForm(Settings settings, Rectangle bounds)
    {
        _board = settings.ReadLayout();
        _saved = _board.Copy();
        Text = "自定义比例";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        BackColor = Color.FromArgb(24, 24, 24);
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 12F);
        DoubleBuffered = true;
        KeyPreview = true;
        TopMost = true;

        var keys = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.FromArgb(24, 24, 24),
            Padding = new Padding(12, 12, 12, 0),
        };
        for (var index = 0; index < LineLayout.Count; index++)
        {
            var key = new CheckBox
            {
                Name = "key-" + index,
                Text = NumberRow.Label(index),
                Appearance = Appearance.Button,
                AutoSize = true,
                Checked = _board.IsEnabled(index),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(48, 48, 48),
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(4, 8, 4, 8),
                Tag = index,
            };
            PaintToggle(key);
            key.CheckedChanged += KeyChanged;
            _keys[index] = key;
            keys.Controls.Add(key);
        }

        _even.Checked = _board.Even;
        PaintToggle(_even);
        _even.CheckedChanged += EvenChanged;
        keys.Controls.Add(_even);
        _top.Controls.Add(keys);
        _top.BackColor = Color.FromArgb(24, 24, 24);

        _save.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        _done.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        _bottom.Resize += (_, _) => PlaceActions();
        _bottom.BackColor = Color.FromArgb(24, 24, 24);
        _bottom.Controls.Add(_done);
        _bottom.Controls.Add(_save);
        _save.Click += (_, _) => SaveBoard();
        _done.Click += (_, _) => Finish();
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape)
                Finish();
        };

        Controls.Add(_top);
        Controls.Add(_bottom);
        Shown += (_, _) => PlaceActions();
    }

    public LineLayout Board => _board;

    public void PaintLines(Graphics graphics, int width, int height)
    {
        graphics.Clear(Color.FromArgb(24, 24, 24));
        var top = _top.Height;
        var bottom = height - _bottom.Height;
        for (var index = 0; index < LineLayout.Count; index++)
        {
            if (!_board.IsEnabled(index))
                continue;
            var x = X(index, width);
            var color = index == NumberRow.CenterIndex
                ? Color.FromArgb(90, 160, 255)
                : Color.FromArgb(235, 235, 235);
            using var pen = new Pen(color, index == NumberRow.CenterIndex ? 3 : 2);
            graphics.DrawLine(pen, x, top, x, bottom);
            using var brush = new SolidBrush(color);
            graphics.DrawString(NumberRow.Label(index), Font, brush, x + 6, top + 8);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        PaintLines(e.Graphics, ClientSize.Width, ClientSize.Height);
        base.OnPaint(e);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        _drag = Hit(e.X);
        if (_drag is int index)
            ApplyDrag(index, e.X);
        base.OnMouseDown(e);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (_drag is int index && e.Button == MouseButtons.Left)
            ApplyDrag(index, e.X);
        base.OnMouseMove(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        _drag = null;
        base.OnMouseUp(e);
    }

    void ApplyDrag(int index, int x)
    {
        if (ClientSize.Width <= 1)
            return;
        var ratio = Math.Clamp(x / (double)ClientSize.Width, 0, 1);
        _board = _board.Drag(index, ratio);
        Invalidate();
    }

    void KeyChanged(object? sender, EventArgs e)
    {
        if (sender is not CheckBox box || box.Tag is not int index)
            return;
        _board = _board.WithEnabled(index, box.Checked);
        SyncKeys();
        Invalidate();
    }

    void SyncKeys()
    {
        for (var index = 0; index < _keys.Length; index++)
        {
            _keys[index].CheckedChanged -= KeyChanged;
            _keys[index].Checked = _board.IsEnabled(index);
            PaintToggle(_keys[index]);
            _keys[index].CheckedChanged += KeyChanged;
        }

        _even.CheckedChanged -= EvenChanged;
        _even.Checked = _board.Even;
        PaintToggle(_even);
        _even.CheckedChanged += EvenChanged;
    }

    static void PaintToggle(CheckBox box)
    {
        var on = box.Checked;
        box.BackColor = on ? Color.WhiteSmoke : Color.FromArgb(48, 48, 48);
        box.ForeColor = on ? Color.Black : Color.White;
    }

    void EvenChanged(object? sender, EventArgs e)
    {
        _board = _board.WithEven(_even.Checked);
        SyncKeys();
        Invalidate();
    }

    void PlaceActions()
    {
        _save.Location = new Point(_bottom.Width - _save.Width - 24, 18);
        _done.Location = new Point(_save.Left - _done.Width - 12, 18);
    }

    void SaveBoard()
    {
        var settings = SettingsFile.Load();
        settings.Layout = LayoutDto.From(_board);
        SettingsFile.Save(settings);
        _saved = _board.Copy();
    }

    void Finish()
    {
        if (_board.Same(_saved))
        {
            DialogResult = DialogResult.OK;
            Close();
            return;
        }

        var answer = MessageBox.Show(
            this,
            "是否保存自定义？",
            "Split-screen ratio",
            MessageBoxButtons.YesNoCancel,
            MessageBoxIcon.Question);
        if (answer == DialogResult.Cancel)
            return;
        if (answer == DialogResult.Yes)
            SaveBoard();
        DialogResult = DialogResult.OK;
        Close();
    }

    int? Hit(int x)
    {
        var best = -1;
        var bestDist = 12;
        for (var index = 0; index < LineLayout.Count; index++)
        {
            if (!_board.IsEnabled(index))
                continue;
            var dist = Math.Abs(x - X(index, ClientSize.Width));
            if (dist > bestDist)
                continue;
            best = index;
            bestDist = dist;
        }

        return best >= 0 ? best : null;
    }

    int X(int index, int width) => _board.Part(index, Math.Max(2, width));
}
