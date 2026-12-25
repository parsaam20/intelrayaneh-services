using System.Drawing;
using System.Drawing.Drawing2D;

namespace IntelRayanehServices;

/// <summary>رندر گزارش جدولی به تصاویر A4 افقی (برای PDF) با GDI+ تا فارسی درست نمایش داده شود.</summary>
public static class ReportImage
{
    private const int Dpi = 150;
    private static int Px(double mm) => (int)Math.Round(mm / 25.4 * Dpi);
    private static Font F(float px, FontStyle st = FontStyle.Regular) => new(Ui.FontFamily, px, st, GraphicsUnit.Pixel);

    // ستون‌ها: عنوان، کلید، عرض نسبی، راست‌چین عددی
    private static readonly (string title, Func<RepairRecord, string> get, float w, bool num)[] Cols =
    {
        ("رسید", r => r.ReceiptNo.ToString(), 45, true),
        ("تاریخ", r => r.RegDate, 78, false),
        ("نام مشتری", r => r.CustomerName, 120, false),
        ("تماس", r => r.CustomerPhone, 90, false),
        ("نوع", r => r.DeviceType, 60, false),
        ("برند", r => r.Brand, 60, false),
        ("مدل", r => r.DeviceModel, 80, false),
        ("مهندس", r => r.Engineer, 90, false),
        ("معایب", r => r.Faults, 150, false),
        ("پیش‌بینی", r => Ui.Money(r.EstCost), 85, true),
        ("نهایی", r => r.HasFinalCost ? Ui.Money(r.FinalCost) : "—", 85, true),
        ("وضعیت", r => r.StatusText, 75, false),
    };

    public static List<Bitmap> RenderPages(List<RepairRecord> records, AppSettings s)
    {
        int W = Px(297), H = Px(210);
        int margin = Px(8);
        int headerH = Px(22);
        int rowH = Px(7.5);
        int footerH = Px(12);
        int tableTop = headerH + margin + Px(6);
        int usableH = H - margin - tableTop - footerH;
        int rowsPerPage = Math.Max(1, usableH / rowH);

        var pages = new List<Bitmap>();
        var rtl = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.DirectionRightToLeft | StringFormatFlags.NoWrap };
        var rtlCenter = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft, Trimming = StringTrimming.EllipsisCharacter };

        float totalW = Cols.Sum(c => c.w);
        float innerW = W - 2 * margin;

        int start = 0;
        int pageNo = 1;
        int totalPages = Math.Max(1, (int)Math.Ceiling(records.Count / (double)rowsPerPage));

        do
        {
            var bmp = new Bitmap(W, H);
            bmp.SetResolution(Dpi, Dpi);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;

            // سربرگ
            using (var fh = F(Px(6), FontStyle.Bold))
                g.DrawString(s.StoreName, fh, Brushes.Black, margin, margin, rtl);
            using (var fs = F(Px(4)))
            {
                g.DrawString($"گزارش سوابق تعمیر — {Jalali.ToPersianDigits(records.Count.ToString())} رکورد", fs, Brushes.DimGray, margin, margin + Px(8), rtl);
                g.DrawString("تاریخ چاپ: " + Jalali.ToPersianDigits(Jalali.Today()), fs, Brushes.DimGray, new RectangleF(margin, margin + Px(8), innerW, Px(8)), rtlCenter);
            }
            using (var lp = new Pen(Color.FromArgb(120, 120, 120), 1))
                g.DrawLine(lp, margin, headerH + margin - Px(2), W - margin, headerH + margin - Px(2));

            // محاسبه موقعیت ستون‌ها (از راست به چپ)
            float[] xs = new float[Cols.Length + 1];
            float acc = W - margin;
            for (int i = 0; i < Cols.Length; i++)
            {
                float cw = Cols[i].w / totalW * innerW;
                xs[i] = acc - cw;
                acc = xs[i];
            }
            xs[Cols.Length] = margin;

            // ردیف سرستون
            int y = tableTop;
            using (var bg = new SolidBrush(Color.FromArgb(235, 238, 245)))
                g.FillRectangle(bg, margin, y, innerW, rowH);
            using (var fhd = F(Px(3.6f), FontStyle.Bold))
                for (int i = 0; i < Cols.Length; i++)
                {
                    var rect = new RectangleF(xs[i] + 2, y + 1, xs[i] - xs[i + 1] - 4, rowH - 2);
                    g.DrawString(Cols[i].title, fhd, Brushes.Black, rect, rtlCenter);
                }
            y += rowH;

            int end = Math.Min(records.Count, start + rowsPerPage);
            for (int r = start; r < end; r++)
            {
                var rec = records[r];
                if ((r - start) % 2 == 1)
                    using (var alt = new SolidBrush(Color.FromArgb(248, 249, 252)))
                        g.FillRectangle(alt, margin, y, innerW, rowH);

                using var fcell = F(Px(3.4f));
                for (int i = 0; i < Cols.Length; i++)
                {
                    var rect = new RectangleF(xs[i] + 2, y + 1, xs[i] - xs[i + 1] - 4, rowH - 2);
                    g.DrawString(Cols[i].get(rec), fcell, Brushes.Black, rect,
                        Cols[i].num ? rtlCenter : rtl);
                }
                y += rowH;
            }

            // خطوط عمودی
            using (var gp = new Pen(Color.FromArgb(210, 210, 210), 1))
            {
                for (int i = 0; i <= Cols.Length; i++)
                    g.DrawLine(gp, xs[i], tableTop, xs[i], y);
                g.DrawLine(gp, margin, tableTop, W - margin, y);
            }

            // پاورقی جمع‌ها
            long se = records.Sum(x => x.EstCost), sf = records.Sum(x => x.FinalCost);
            using (var ff = F(Px(4)))
            using (var fr = new SolidBrush(Color.FromArgb(45, 62, 92)))
            {
                string foot = $"جمع پیش‌بینی: {Ui.Money(se)}   |   جمع نهایی: {Ui.Money(sf)}   |   صفحه {Jalali.ToPersianDigits(pageNo.ToString())} از {Jalali.ToPersianDigits(totalPages.ToString())}";
                g.DrawString(foot, ff, fr, new RectangleF(margin, H - footerH, innerW, footerH), rtlCenter);
            }

            pages.Add(bmp);
            start = end;
            pageNo++;
        }
        while (start < records.Count);

        return pages;
    }
}
