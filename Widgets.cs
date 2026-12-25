using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>دکمهٔ آیتم منو در نوار کناری (رندر بومی Button: متن راست‌چین + آیکن).</summary>
public class NavButton : Button
{
    public string Key { get; set; } = "";
    private string _glyph = "";
    private bool _active;

    public NavButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        FlatAppearance.MouseOverBackColor = Color.FromArgb(45, 255, 255, 255);
        FlatAppearance.MouseDownBackColor = Color.FromArgb(70, 255, 255, 255);
        Height = 44;
        Cursor = Cursors.Hand;
        Font = Theme.Bold(10.5f);
        RightToLeft = RightToLeft.No;
        TextAlign = ContentAlignment.MiddleRight;
        ImageAlign = ContentAlignment.MiddleRight;
        TextImageRelation = TextImageRelation.TextBeforeImage;
        Padding = new Padding(14, 0, 14, 0);
        AutoSize = false;
        UseVisualStyleBackColor = false;
        Apply();
    }

    public bool Active { get => _active; set { if (_active != value) { _active = value; Apply(); } } }

    public string Glyph { get => _glyph; set { _glyph = value; UpdateImage(); } }

    private void Apply()
    {
        BackColor = _active ? Color.White : Theme.SidebarBg;
        ForeColor = _active ? Theme.PrimaryDark : Color.White;
        FlatAppearance.MouseOverBackColor = _active ? Color.White : Color.FromArgb(45, 255, 255, 255);
        UpdateImage();
        Invalidate();
    }

    private void UpdateImage()
    {
        var old = Image;
        Image = string.IsNullOrEmpty(_glyph) ? null : MakeIcon(_glyph, _active ? Theme.PrimaryDark : Color.White);
        if (old != null) old.Dispose();
    }

    private static Bitmap MakeIcon(string glyph, Color color)
    {
        var bmp = new Bitmap(24, 24);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
            using var f = new Font("Segoe MDL2 Assets", 15f, FontStyle.Regular, GraphicsUnit.Pixel);
            using var br = new SolidBrush(color);
            var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.DrawString(glyph, f, br, new RectangleF(0, 0, 24, 24), sf);
        }
        return bmp;
    }
}

/// <summary>نوار کناری ناوبری (راست‌چین) با هدر نقاشی‌شده و لیست آیتم‌ها.</summary>
public class Sidebar : Panel
{
    public event Action<string>? ItemClicked;
    private readonly List<NavButton> _items = new();
    private readonly FlowLayoutPanel _flow = new();
    private readonly Panel _header = new();
    private string _title = "", _subtitle = "";

    public Sidebar()
    {
        BackColor = Theme.SidebarBg;
        Width = 232;

        _header.Dock = DockStyle.Top;
        _header.Height = 88;
        _header.BackColor = Theme.SidebarBg;
        _header.Paint += Header_Paint;

        _flow.Dock = DockStyle.Fill;
        _flow.FlowDirection = FlowDirection.TopDown;
        _flow.WrapContents = false;
        _flow.AutoScroll = true;
        _flow.BackColor = Theme.SidebarBg;
        _flow.Padding = new Padding(10, 4, 10, 8);

        Controls.Add(_flow);
        Controls.Add(_header);
    }

    private void Header_Paint(object? sender, PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var sf = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.DirectionRightToLeft };
        using (var ft = Theme.Title(15f))
        using (var wb = new SolidBrush(Color.White))
            g.DrawString(_title, ft, wb, new RectangleF(14, 20, _header.Width - 28, 30), sf);
        using (var fs = Theme.Bold(10.5f))
        using (var sm = new SolidBrush(Color.FromArgb(225, 255, 255, 255)))
            g.DrawString(_subtitle, fs, sm, new RectangleF(14, 52, _header.Width - 28, 24), sf);
        using var ln = new Pen(Color.FromArgb(40, 255, 255, 255), 1);
        g.DrawLine(ln, 14, _header.Height - 6, _header.Width - 14, _header.Height - 6);
    }

    public void AddHeader(string title, string subtitle)
    {
        _title = title; _subtitle = subtitle; _header.Invalidate();
    }

    public void AddItem(string key, string glyph, string label)
    {
        int w = _flow.ClientSize.Width - 20;
        if (w < 60) w = 200;
        var b = new NavButton { Key = key, Glyph = glyph, Text = label, Width = w, Margin = new Padding(0, 0, 0, 4) };
        b.Click += (s, e) => { SetActive(key); ItemClicked?.Invoke(key); };
        _items.Add(b);
        _flow.Controls.Add(b);
    }

    public void SetActive(string key)
    {
        foreach (var it in _items) { it.Active = it.Key == key; it.Invalidate(); }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        int w = _flow.ClientSize.Width - 20;
        if (w < 40) w = 40;
        foreach (var b in _items) b.Width = w;
    }
}

/// <summary>کارت آماری (KPI) با آیکن رنگی.</summary>
public class KpiCard : Panel
{
    public string Title { get; set; } = "";
    public string Value { get; set; } = "";
    public string Glyph { get; set; } = "";
    public Color IconColor { get; set; } = Theme.Primary;

    public KpiCard()
    {
        BackColor = Color.White;
        Height = 104;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = RoundedButton.RoundedRect(rect, 14);
        using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
        using (var p = new Pen(Theme.Border, 1)) g.DrawPath(p, path);

        // دایرهٔ آیکن (لبهٔ چپ)
        int d = 46;
        var circle = new Rectangle(Width - d - 16, (Height - d) / 2, d, d);
        using (var cb = new SolidBrush(Color.FromArgb(30, IconColor)))
            g.FillEllipse(cb, circle);
        using (var fi = new Font("Segoe MDL2 Assets", 20f, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var fbr = new SolidBrush(IconColor))
            g.DrawString(Glyph, fi, fbr, circle,
                new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center });

        // متن‌ها (راست‌چین)
        var sf = new StringFormat { FormatFlags = StringFormatFlags.DirectionRightToLeft };
        using (var ft = Theme.Bold(11.5f))
        using (var tb = new SolidBrush(Theme.TextMuted))
            g.DrawString(Title, ft, tb, new RectangleF(16, 22, Width - d - 44, 26), sf);
        using (var fv = Theme.Title(19f))
        using (var vb = new SolidBrush(Theme.Text))
            g.DrawString(Value, fv, vb, new RectangleF(16, 48, Width - d - 44, 42), sf);
    }
}

/// <summary>نمودار میله‌ای ساده با GDI.</summary>
public class BarChart : Panel
{
    public List<(string label, int value, Color color)> Data = new();
    public BarChart() { BackColor = Color.White; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = RoundedButton.RoundedRect(rect, 14);
        using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
        using (var p = new Pen(Theme.Border, 1)) g.DrawPath(p, path);
        if (Data.Count == 0) { TextRenderer.DrawText(g, "داده‌ای برای نمایش نیست", Ui.Font(), ClientRectangle, Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }

        int pad = 40, bottom = 34, top = 26;
        int maxV = Math.Max(1, Data.Max(d => d.value));
        float plotW = Width - pad * 2, plotH = Height - top - bottom;
        float bw = plotW / Data.Count;
        float barW = Math.Min(38, bw * 0.55f);

        using (var ax = new Pen(Theme.Border, 1)) g.DrawLine(ax, pad, top + plotH, Width - pad, top + plotH);
        using var ft = Ui.Font(9.5f);
        using var fv = Ui.Font(10f, FontStyle.Bold);
        for (int i = 0; i < Data.Count; i++)
        {
            var (label, value, color) = Data[i];
            float h = plotH * value / maxV;
            float x = pad + i * bw + (bw - barW) / 2;
            float y = top + plotH - h;
            using var bp = RoundedButton.RoundedRect(new Rectangle((int)x, (int)y, (int)barW, (int)h), 5);
            using var bb = new SolidBrush(color);
            g.FillPath(bb, bp);
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            g.DrawString(label, ft, Brushes.Gray, new RectangleF(pad + i * bw, top + plotH + 6, bw, 20), sf);
            g.DrawString(value.ToString(), fv, new SolidBrush(Theme.Text), new RectangleF(pad + i * bw, y - 18, bw, 16), sf);
        }
    }
}

/// <summary>لیست افقی میله‌ای (مثل Top Expenses).</summary>
public class HBarList : Panel
{
    public List<(string label, double value, double max, Color color)> Data = new();
    public HBarList() { BackColor = Color.White; SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        var rect = new Rectangle(0, 0, Math.Max(1, Width - 1), Math.Max(1, Height - 1));
        using var path = RoundedButton.RoundedRect(rect, 14);
        using (var b = new SolidBrush(Color.White)) g.FillPath(b, path);
        using (var p = new Pen(Theme.Border, 1)) g.DrawPath(p, path);
        if (Data.Count == 0) { TextRenderer.DrawText(g, "داده‌ای برای نمایش نیست", Ui.Font(), ClientRectangle, Theme.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter); return; }

        int rowH = Math.Max(30, (Height - 24) / Math.Max(1, Data.Count));
        int right = Width - 16, left = 16;
        float barArea = (right - left) * 0.62f;
        var sfR = new StringFormat { FormatFlags = StringFormatFlags.DirectionRightToLeft };
        using var fl = Ui.Font(10.5f);
        using var fv = Ui.Font(10.5f, FontStyle.Bold);
        for (int i = 0; i < Data.Count; i++)
        {
            var (label, value, max, color) = Data[i];
            int y = 12 + i * rowH;
            // برچسب راست
            g.DrawString(label, fl, Brushes.Black, new RectangleF(right - 150, y, 150, rowH - 6), sfR);
            // میله از راست به چپ
            float ratio = max <= 0 ? 0 : (float)(value / max);
            float bw = barArea * ratio;
            var brect = new RectangleF(right - 160 - bw, y + 4, bw, rowH - 12);
            if (brect.Width < 2) brect.Width = 2;
            using var bp = RoundedButton.RoundedRect(Rectangle.Round(brect), 5);
            using var bb = new SolidBrush(color);
            g.FillPath(bb, bp);
            g.DrawString(value.ToString("0"), fv, new SolidBrush(Theme.TextMuted), new RectangleF(left, y, 60, rowH - 6), sfR);
        }
    }
}
