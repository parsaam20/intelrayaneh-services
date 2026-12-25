using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>انتخابگر تاریخ هجری شمسی: فیلد متنی + دکمهٔ تقویم (پاپ‌آپ شبکهٔ روزها).</summary>
public class JalaliPicker : UserControl
{
    private readonly TextBox _txt = new();
    private readonly Button _btn = new();
    public event EventHandler? ValueChanged;

    public JalaliPicker()
    {
        Height = 30;
        Width = 130;
        BackColor = Color.White;

        _txt.Dock = DockStyle.Fill;
        _txt.BorderStyle = BorderStyle.FixedSingle;
        _txt.Font = Ui.Font();
        _txt.ForeColor = Theme.Text;
        _txt.PlaceholderText = "yyyy/MM/dd";
        _txt.TextAlign = HorizontalAlignment.Center;
        _txt.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) Raise(); };
        _txt.Leave += (s, e) => Raise();

        _btn.Dock = DockStyle.Right;
        _btn.Width = 30;
        _btn.FlatStyle = FlatStyle.Flat;
        _btn.FlatAppearance.BorderSize = 0;
        _btn.BackColor = Theme.Primary;
        _btn.ForeColor = Color.White;
        _btn.Font = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular, GraphicsUnit.Pixel);
        _btn.Text = "\uE787"; // calendar
        _btn.TabStop = false;
        _btn.Click += (s, e) => OpenPopup();

        var host = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0, 0, 30, 0) };
        host.Controls.Add(_txt);
        Controls.Add(host);
        Controls.Add(_btn);
        RightToLeft = RightToLeft.Yes;
    }

    public string Value
    {
        get => _txt.Text.Trim();
        set { _txt.Text = value ?? ""; }
    }

    private void Raise() => ValueChanged?.Invoke(this, EventArgs.Empty);

    private void OpenPopup()
    {
        using var pop = new JalaliCalendarPopup(Value);
        pop.StartPosition = FormStartPosition.Manual;
        var wa = Screen.FromControl(this).WorkingArea;
        Point below = this.PointToScreen(new Point(0, this.Height + 2));
        int x = below.X, y = below.Y;
        if (x + pop.Width > wa.Right) x = wa.Right - pop.Width;
        if (x < wa.Left) x = wa.Left;
        if (y + pop.Height > wa.Bottom)
            y = this.PointToScreen(Point.Empty).Y - pop.Height - 2; // اگر پایین جا نبود، بالا باز شود
        pop.Location = new Point(x, y);
        pop.ShowDialog(this);
        if (pop.Result != null)
        {
            _txt.Text = pop.Result;
            Raise();
        }
    }
}

/// <summary>پاپ‌آپ تقویم شمسی.</summary>
public class JalaliCalendarPopup : Form
{
    public string? Result;
    private int _y, _m;
    private readonly FlowLayoutPanel _grid = new();
    private readonly Label _caption = new();

    public JalaliCalendarPopup(string current)
    {
        FormBorderStyle = FormBorderStyle.FixedDialog;
        ControlBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.White;
        ClientSize = new Size(300, 320);
        Font = Ui.Font();

        var (cy, cm, cd) = Jalali.TryParse(current, out var p) ? (p.y, p.m, p.d)
            : Jalali.ToJalaliParts(DateTime.Today);
        _y = cy; _m = cm;

        // هدر
        var top = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Theme.Primary };
        _caption.Dock = DockStyle.Fill; _caption.TextAlign = ContentAlignment.MiddleCenter;
        _caption.ForeColor = Color.White; _caption.Font = Theme.Bold(11f);
        var prevM = MiniBtn("\uE76B"); prevM.Click += (s, e) => { _m--; if (_m < 1) { _m = 12; _y--; } Build(); };
        var nextM = MiniBtn("\uE76C"); nextM.Click += (s, e) => { _m++; if (_m > 12) { _m = 1; _y++; } Build(); };
        var prevY = MiniBtn("\uE892"); prevY.Click += (s, e) => { _y--; Build(); };
        var nextY = MiniBtn("\uE893"); nextY.Click += (s, e) => { _y++; Build(); };
        prevY.Location = new Point(6, 10); prevM.Location = new Point(40, 10);
        nextM.Location = new Point(top.Width - 44, 10); nextY.Location = new Point(top.Width - 8, 10);
        nextM.Anchor = nextY.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        top.Controls.AddRange(new Control[] { _caption, prevY, prevM, nextM, nextY });

        // سرستون روزها
        var wd = new TableLayoutPanel { Dock = DockStyle.Top, Height = 24, ColumnCount = 7, RowCount = 1 };
        string[] names = { "ش", "ی", "د", "س", "چ", "پ", "ج" };
        for (int i = 0; i < 7; i++)
        {
            wd.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 7));
            wd.Controls.Add(new Label { Text = names[i], Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = Theme.Bold(9.5f), ForeColor = Theme.TextMuted }, i, 0);
        }

        _grid.Dock = DockStyle.Top; _grid.WrapContents = true; _grid.Height = 210;
        _grid.Padding = new Padding(4);

        var foot = new Panel { Dock = DockStyle.Bottom, Height = 44, BackColor = Theme.SurfaceAlt };
        var btnToday = new RoundedButton { Text = "امروز", Width = 90, Height = 30, Radius = 8, Fill = Theme.Primary, Location = new Point(10, 7) };
        btnToday.Click += (s, e) => { var t = Jalali.ToJalaliParts(DateTime.Today); Result = $"{t.y:D4}/{t.m:D2}/{t.d:D2}"; Close(); };
        var btnClear = new RoundedButton { Text = "پاک کردن", Width = 90, Height = 30, Radius = 8, Ghost = true, Fill = Theme.Danger, Location = new Point(108, 7) };
        btnClear.Click += (s, e) => { Result = ""; Close(); };
        var btnClose = new RoundedButton { Text = "بستن", Width = 80, Height = 30, Radius = 8, Ghost = true, Fill = Theme.TextMuted, Location = new Point(206, 7) };
        btnClose.Click += (s, e) => Close();
        foot.Controls.AddRange(new Control[] { btnToday, btnClear, btnClose });

        Controls.Add(_grid);
        Controls.Add(wd);
        Controls.Add(top);
        Controls.Add(foot);
        RightToLeft = RightToLeft.Yes;
        Build();
    }

    private Button MiniBtn(string glyph)
    {
        var b = new Button { Size = new Size(28, 24), FlatStyle = FlatStyle.Flat, BackColor = Color.Transparent, ForeColor = Color.White, Font = new Font("Segoe MDL2 Assets", 10f, FontStyle.Regular, GraphicsUnit.Pixel), Top = 10 };
        b.FlatAppearance.BorderSize = 0; b.FlatAppearance.MouseOverBackColor = Color.FromArgb(40, 255, 255, 255);
        b.Text = glyph; b.TabStop = false;
        return b;
    }

    private void Build()
    {
        _caption.Text = $"{Jalali.MonthNames[_m - 1]} {_y}";
        _grid.Controls.Clear();
        int daysIn = _m <= 6 ? 31 : (_m <= 11 ? 30 : (Jalali.IsJalaliLeap(_y) ? 30 : 29));
        string firstStr = $"{_y:D4}/{_m:D2}/01";
        int lead = ((int)Jalali.FromJalali(firstStr).DayOfWeek - 6 + 7) % 7; // شنبه=0

        for (int i = 0; i < lead; i++)
            _grid.Controls.Add(Cell("", false, null));
        for (int d = 1; d <= daysIn; d++)
        {
            int day = d;
            _grid.Controls.Add(Cell(d.ToString(), false, (s, e) => { Result = $"{_y:D4}/{_m:D2}/{day:D2}"; Close(); }));
        }
    }

    private Button Cell(string text, bool header, EventHandler? onClick)
    {
        var b = new Button
        {
            Text = text,
            Size = new Size(38, 30),
            Margin = new Padding(1),
            FlatStyle = FlatStyle.Flat,
            BackColor = string.IsNullOrEmpty(text) ? Color.White : Theme.SurfaceAlt,
            ForeColor = Theme.Text,
            Font = Ui.Font(9.5f),
            TabStop = false
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = Theme.PrimaryLight;
        if (onClick != null) b.Click += onClick;
        else b.Enabled = false;
        return b;
    }
}
