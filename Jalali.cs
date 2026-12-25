using System.Globalization;

namespace IntelRayanehServices;

/// <summary>
/// تبدیل تاریخ شمسی (جلالی) <-> میلادی بر پایه PersianCalendar مایکروسافت (دقیق و تست‌شده).
/// تاریخ جلالی به شکل رشته yyyy/MM/dd ذخیره/نمایش می‌شود.
/// </summary>
public static class Jalali
{
    private const string PersianDigits = "۰۱۲۳۴۵۶۷۸۹";
    private static readonly PersianCalendar Pc = new();

    public static readonly string[] MonthNames =
        { "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند" };

    public static readonly string[] WeekDayNames =
        { "شنبه", "یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه" };

    public static bool IsJalaliLeap(int jy) => jy >= 1 && jy <= 9377 && Pc.IsLeapYear(jy);

    public static (int j, int m, int d) ToJalali(int gy, int gm, int gd)
    {
        var dt = new DateTime(gy, gm, gd);
        return (Pc.GetYear(dt), Pc.GetMonth(dt), Pc.GetDayOfMonth(dt));
    }

    public static (int g, int m, int d) ToGregorian(int jy, int jm, int jd)
    {
        var dt = Pc.ToDateTime(jy, jm, jd, 0, 0, 0, 0);
        return (dt.Year, dt.Month, dt.Day);
    }

    public static DateTime JalaliToDateTime(int jy, int jm, int jd)
        => Pc.ToDateTime(jy, jm, jd, 0, 0, 0, 0).Date;

    public static (int y, int m, int d) ToJalaliParts(DateTime dt) => ToJalali(dt.Year, dt.Month, dt.Day);

    public static string Format(DateTime dt)
    {
        var (j, m, d) = ToJalali(dt.Year, dt.Month, dt.Day);
        return $"{j:D4}/{m:D2}/{d:D2}";
    }

    public static string Today() => Format(DateTime.Today);

    public static DateTime FromJalali(string jalali)
    {
        if (!TryParse(jalali, out var jp)) return DateTime.Today;
        return JalaliToDateTime(jp.y, jp.m, jp.d);
    }

    public static string ToPersianDigits(string s)
    {
        var arr = s.ToCharArray();
        for (int i = 0; i < arr.Length; i++)
            if (arr[i] >= '0' && arr[i] <= '9')
                arr[i] = PersianDigits[arr[i] - '0'];
        return new string(arr);
    }

    public static string WeekDay(string jalali)
    {
        var dt = FromJalali(jalali);
        int idx = ((int)dt.DayOfWeek - 6 + 7) % 7; // شنبه -> 0
        return WeekDayNames[idx];
    }

    public static string LongDate(string jalali)
    {
        if (!TryParse(jalali, out var jp)) return jalali;
        return $"{WeekDay(jalali)} {jp.d} {MonthNames[jp.m - 1]} {jp.y}";
    }

    public static bool TryParse(string s, out (int y, int m, int d) result)
    {
        result = (0, 0, 0);
        if (string.IsNullOrWhiteSpace(s)) return false;
        s = s.Trim();
        foreach (var (from, to) in new[] { ('۰', '0'), ('۱', '1'), ('۲', '2'), ('۳', '3'), ('۴', '4'),
                                           ('۵', '5'), ('۶', '6'), ('۷', '7'), ('۸', '8'), ('۹', '9') })
            s = s.Replace(from, to);
        s = s.Replace('-', '/').Replace('.', '/');
        var parts = s.Split('/', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3) return false;
        if (!int.TryParse(parts[0], out int y) || !int.TryParse(parts[1], out int m) || !int.TryParse(parts[2], out int d))
            return false;
        if (y < 1000 || y > 3000 || m < 1 || m > 12 || d < 1) return false;
        int maxDay = m <= 6 ? 31 : (m <= 11 ? 30 : (IsJalaliLeap(y) ? 30 : 29));
        if (d > maxDay) return false;
        result = (y, m, d);
        return true;
    }

    public static bool IsValid(string s) => TryParse(s, out _);

    public static int DiffDays(string from, string to)
        => (int)(FromJalali(to) - FromJalali(from)).TotalDays;
}
