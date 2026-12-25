using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>دکمهٔ گرد مدرن با افکت hover/press و آیکن متنی اختیاری.</summary>
public class RoundedButton : Button
{
    public int Radius { get; set; } = 12;
    public Color Fill { get; set; } = Theme.Primary;
    public Color Fore { get; set; } = Color.White;
    public bool Ghost { get; set; } = false;   // سبک خطی (برای عملیات ثانویه)
    public string Glyph { get; set; } = "";

    private bool _hover, _down;

    public RoundedButton()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.SupportsTransparentBackColor, true);
        BackColor = Color.Transparent;
        Font = Theme.Bold();
        Cursor = Cursors.Hand;
        Height = 38;
    }

    protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
    protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
    protected override void OnMouseDown(MouseEventArgs e) { _down = true; Invalidate(); base.OnMouseDown(e); }
    protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        using var path = RoundedRect(new Rectangle(0, 0, Width, Height), Radius);
        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedRect(rect, Radius);

        Color fill;
        if (Ghost)
        {
            fill = _down ? Theme.PrimaryLight : _hover ? Theme.Lighten(Theme.PrimaryLight, 0.4f) : Theme.Surface;
            using var bp = new Pen(_hover || _down ? Fill : Theme.BorderStrong, 1.4f);
            g.FillPath(new SolidBrush(fill), path);
            g.DrawPath(bp, path);
        }
        else
        {
            fill = _down ? Theme.Darken(Fill, 0.18f) : _hover ? Theme.Lighten(Fill, 0.12f) : Fill;
            // سایهٔ نرم
            using var shadow = new SolidBrush(Color.FromArgb(_hover ? 60 : 35, 15, 23, 42));
            using var sp = RoundedRect(new Rectangle(1, 2, rect.Width, rect.Height), Radius);
            g.FillPath(shadow, sp);
            using var fp = new SolidBrush(fill);
            g.FillPath(fp, path);
        }

        var textColor = Ghost ? Fill : Fore;
        var text = string.IsNullOrEmpty(Glyph) ? Text : $"{Glyph}  {Text}";
        TextRenderer.DrawText(g, text, Font, ClientRectangle, textColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
    }

    internal static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        var path = new GraphicsPath();
        int w = Math.Max(1, r.Width), h = Math.Max(1, r.Height);
        if (radius <= 0 || w < 2 || h < 2) { path.AddRectangle(new Rectangle(r.X, r.Y, w, h)); path.CloseFigure(); return path; }
        int d = Math.Min(radius * 2, Math.Min(w, h));
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }
}

/// <summary>پنل کارت‌مانند با گوشهٔ گرد، حاشیه و عنوان اختیاری.</summary>
public class CardPanel : Panel
{
    public int Radius { get; set; } = 14;
    public string Title { get; set; } = "";
    public Color CardFill { get; set; } = Theme.Surface;

    public CardPanel()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Background;
        Padding = new Padding(16, Title.Length > 0 ? 40 : 16, 16, 16);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        using var path = RoundedButton.RoundedRect(new Rectangle(0, 0, Width, Height), Radius);
        Region?.Dispose();
        Region = new Region(path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var rect = new Rectangle(0, 0, Width - 1, Height - 1);
        using var path = RoundedButton.RoundedRect(rect, Radius);
        using (var b = new SolidBrush(CardFill)) g.FillPath(b, path);
        using (var p = new Pen(Theme.Border, 1)) g.DrawPath(p, path);

        if (!string.IsNullOrEmpty(Title))
        {
            using var f = Theme.Bold(11f);
            var flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
            flags |= (RightToLeft == RightToLeft.Yes) ? TextFormatFlags.RightToLeft | TextFormatFlags.Right
                                                      : TextFormatFlags.Left;
            TextRenderer.DrawText(g, Title, f, new Rectangle(Padding.Left, 12, Width - Padding.Left - Padding.Right, 22),
                Theme.Text, flags);
            using var ln = new Pen(Theme.Border, 1);
            g.DrawLine(ln, Padding.Left, 38, Width - Padding.Right, 38);
        }
    }
}

/// <summary>بنر بالای برنامه با گرادیان، عنوان، زیرعنوان، تاریخ و لوگو.</summary>
public class BannerPanel : Panel
{
    public string AppTitle { get; set; } = "intelrayaneh services";
    public string Subtitle { get; set; } = "";
    public string RightText { get; set; } = "";
    public string LogoPath { get; set; } = "";

    public BannerPanel()
    {
        Height = 78;
        Dock = DockStyle.Top;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var br = new LinearGradientBrush(new Rectangle(0, 0, Width, Height), Theme.BannerA, Theme.BannerB, LinearGradientMode.Horizontal);
        g.FillRectangle(br, 0, 0, Width, Height);

        // لوگو
        int textLeft = 24;
        if (!string.IsNullOrEmpty(LogoPath) && File.Exists(LogoPath))
        {
            try
            {
                using var logo = Image.FromFile(LogoPath);
                int box = 50;
                var r = new Rectangle(Width - 24 - box, (Height - box) / 2, box, box);
                using var br2 = new SolidBrush(Color.White);
                g.FillEllipse(br2, r);
                var fit = Fit(logo.Size, Rectangle.Inflate(r, -6, -6));
                g.DrawImage(logo, fit);
            }
            catch { }
        }

        // عنوان (لاتین؛ وسط‌چین)
        var sfTitle = new StringFormat { Alignment = StringAlignment.Center };
        using (var ft = Theme.Title(16f))
            g.DrawString(AppTitle, ft, Brushes.White, new RectangleF(24, 16, Width - 48, 30), sfTitle);
        if (!string.IsNullOrEmpty(Subtitle))
        {
            var sfSub = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft };
            using var fs = Theme.Subtitle(10.5f);
            using var sm = new SolidBrush(Color.FromArgb(225, 255, 255, 255));
            g.DrawString(Subtitle, fs, sm, new RectangleF(24, 46, Width - 48, 24), sfSub);
        }
        if (!string.IsNullOrEmpty(RightText))
        {
            using var fd = Theme.Bold(10.5f);
            using var dm = new SolidBrush(Color.FromArgb(235, 255, 255, 255));
            g.DrawString(RightText, fd, dm, new RectangleF(24, Height - 26, Width - 48, 20),
                new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.DirectionRightToLeft });
        }
    }

    private static Rectangle Fit(Size img, Rectangle box)
    {
        float ratio = Math.Min((float)box.Width / img.Width, (float)box.Height / img.Height);
        int w = (int)(img.Width * ratio), h = (int)(img.Height * ratio);
        return new Rectangle(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }
}
