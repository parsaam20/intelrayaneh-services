using System.Drawing;

namespace IntelRayanehServices;

/// <summary>پالت رنگ و فونت یکپارچهٔ برنامه.</summary>
public static class Theme
{
    // رنگ‌های برند (پالت تیل/مرجانی مطابق طرح جدید)
    public static readonly Color Primary      = Color.FromArgb(20, 160, 184);   // teal
    public static readonly Color PrimaryDark  = Color.FromArgb(13, 121, 140);
    public static readonly Color PrimaryLight = Color.FromArgb(223, 244, 247);
    public static readonly Color Accent       = Color.FromArgb(248, 113, 113);   // coral
    public static readonly Color Success      = Color.FromArgb(34, 197, 94);     // green
    public static readonly Color Warning      = Color.FromArgb(245, 158, 11);    // amber
    public static readonly Color Danger       = Color.FromArgb(239, 68, 68);     // red
    public static readonly Color Info         = Color.FromArgb(96, 165, 250);    // blue

    // سطح‌ها
    public static readonly Color Background   = Color.FromArgb(238, 242, 246);  // slate-100
    public static readonly Color Surface      = Color.White;
    public static readonly Color SurfaceAlt   = Color.FromArgb(248, 250, 252);
    public static readonly Color Border       = Color.FromArgb(226, 232, 240);
    public static readonly Color BorderStrong = Color.FromArgb(203, 213, 225);

    // متن
    public static readonly Color Text         = Color.FromArgb(30, 41, 59);
    public static readonly Color TextMuted    = Color.FromArgb(100, 116, 139);
    public static readonly Color TextOnDark   = Color.White;

    // گرادیان بنر / نوار کناری
    public static readonly Color BannerA = Color.FromArgb(20, 160, 184);
    public static readonly Color BannerB = Color.FromArgb(13, 121, 140);
    public static readonly Color SidebarBg = Color.FromArgb(18, 148, 170);

    public static Font Title(float size = 15f) => new(Ui.FontFamily, size, FontStyle.Bold);
    public static Font Subtitle(float size = 9.5f) => new(Ui.FontFamily, size, FontStyle.Regular);
    public static Font Body(float size = Ui.BaseSize) => new(Ui.FontFamily, size, FontStyle.Regular);
    public static Font Bold(float size = Ui.BaseSize) => new(Ui.FontFamily, size, FontStyle.Bold);

    public static Color Lighten(Color c, float amount)
    {
        return Color.FromArgb(c.A,
            (int)Math.Min(255, c.R + (255 - c.R) * amount),
            (int)Math.Min(255, c.G + (255 - c.G) * amount),
            (int)Math.Min(255, c.B + (255 - c.B) * amount));
    }

    public static Color Darken(Color c, float amount)
    {
        return Color.FromArgb(c.A,
            (int)(c.R * (1 - amount)),
            (int)(c.G * (1 - amount)),
            (int)(c.B * (1 - amount)));
    }
}
