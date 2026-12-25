using QuestPDF.Infrastructure;

namespace IntelRayanehServices;

/// <summary>آماده‌سازی اولیه QuestPDF. رسید و گزارش به‌صورت تصویر رندر می‌شوند،
/// بنابراین به فونت خارجی نیاز نیست و فارسی همیشه درست نمایش داده می‌شود.</summary>
public static class Fonts
{
    private static bool _ready;

    public static void Init()
    {
        if (_ready) return;
        _ready = true;
        try { QuestPDF.Settings.License = LicenseType.Community; } catch { }
    }
}
