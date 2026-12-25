using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Printing;
using System.Windows.Forms;

namespace IntelRayanehServices;

public enum ReceiptSize { A4, A5 }

/// <summary>گزینه‌های چاپ رسید.</summary>
public class PrintOptions
{
    public ReceiptSize Size = ReceiptSize.A4;
    public bool Landscape = true;
    public int Copies = 1;
    public int MarginHundredths = 8;   // حاشیه به صدم اینچ
    public string? PrinterName = null;
}

/// <summary>رندر، چاپ و خروجی PDF رسید تعمیر.</summary>
public static class ReceiptImage
{
    private const int Dpi = 200;
    // ابعاد میلی‌متری
    private static readonly (double w, double h) A4mm = (210, 297);
    private static readonly (double w, double h) A5mm = (148, 210);

    private static int Px(double mm) => (int)Math.Round(mm / 25.4 * Dpi);

    private static Font F(float px, FontStyle st = FontStyle.Regular)
        => new(Ui.FontFamily, px, st, GraphicsUnit.Pixel);

    /// <summary>یک نسخه رسید را داخل مستطیل (به پیکسل) رسم می‌کند.</summary>
    public static void DrawCopy(Graphics g, RectangleF r, RepairRecord rec, AppSettings s,
        IReadOnlyList<Term> terms, string copyLabel)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        float u = r.Width / 1000f; // واحد مقیاس
        float X(float v) => r.X + v * u;
        float Y(float v) => r.Y + v * (r.Height / 1414f);
        float W(float v) => v * u;
        float H(float v) => v * (r.Height / 1414f);

        // پس‌زمینه و حاشیه
        using (var border = new Pen(Color.FromArgb(60, 60, 60), Math.Max(1f, u * 1.5f)))
            g.DrawRectangle(border, r.X + u, r.Y + u, r.Width - 2 * u, r.Height - 2 * u);

        var rtl = new StringFormat { FormatFlags = StringFormatFlags.DirectionRightToLeft };
        var ltr = new StringFormat();
        var center = new StringFormat { Alignment = StringFormatAlignment(), FormatFlags = StringFormatFlags.DirectionRightToLeft };

        float margin = W(28);
        float cy = Y(20);

        // ---------- سربرگ ----------
        Image? logo = null;
        float logoBox = H(110);
        string logoPath = s.LogoPath;
        if (!string.IsNullOrEmpty(logoPath) && File.Exists(logoPath))
        {
            try { logo = Image.FromFile(logoPath); } catch { logo = null; }
        }
        if (logo != null)
        {
            var box = new RectangleF(r.Right - margin - logoBox, cy, logoBox, logoBox);
            using (var ip = new Pen(Color.FromArgb(180, 180, 180), 1))
                g.DrawRectangle(ip, box.X, box.Y, box.Width, box.Height);
            var fit = FitRect(logo.Size, box);
            g.DrawImage(logo, fit);
        }

        float fullW = r.Width - 2 * margin;
        var sfCenter = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.DirectionRightToLeft };
        var sfLeft = new StringFormat { Alignment = StringAlignment.Far, FormatFlags = StringFormatFlags.DirectionRightToLeft };
        var sfRight = new StringFormat { Alignment = StringAlignment.Near, FormatFlags = StringFormatFlags.DirectionRightToLeft };

        // نام فروشگاه (وسط) و تبلیغ (وسط)
        using (var f1 = F(H(30), FontStyle.Bold))
            g.DrawString(s.StoreName, f1, Brushes.Black, new RectangleF(X(28), cy + H(6), fullW, H(44)), sfCenter);
        using (var f2 = F(H(15)))
            g.DrawString(s.AdText, f2, Brushes.DimGray, new RectangleF(X(28), cy + H(48), fullW, H(40)), sfCenter);

        // شماره رسید و تاریخ ثبت (چپ)
        using (var f3 = F(H(19), FontStyle.Bold))
        {
            g.DrawString($"شماره رسید: {rec.ReceiptNo}", f3, Brushes.Black, new RectangleF(X(28), cy + H(96), fullW / 2f, H(28)), sfLeft);
            g.DrawString($"تاریخ ثبت: {Jalali.ToPersianDigits(rec.RegDate)}", f3, Brushes.Black,
                new RectangleF(X(28), cy + H(122), fullW / 2f, H(28)), sfLeft);
        }
        // نسخه و وضعیت (راست)
        using (var fTag = F(H(15), FontStyle.Bold))
        {
            var tagColor = rec.Status == RepairStatus.Delivered ? Color.FromArgb(20, 120, 40)
                : rec.Status == RepairStatus.Ready ? Color.FromArgb(180, 120, 0) : Color.FromArgb(160, 30, 30);
            g.DrawString($"نسخه {copyLabel}  •  {rec.StatusText}", fTag, new SolidBrush(tagColor),
                new RectangleF(X(28) + fullW / 2f, cy + H(104), fullW / 2f, H(24)), sfRight);
        }

        cy += H(178);
        using (var line = new Pen(Color.FromArgb(120, 120, 120), Math.Max(1f, u)))
            g.DrawLine(line, X(28), cy, r.Right - margin, cy);
        cy += H(14);

        // ---------- اطلاعات مشتری و دستگاه (دو ستون، راست‌چین) ----------
        void Field(string label, string value, ref float yy, float colX, float colW)
        {
            using var fl = F(H(16), FontStyle.Bold);
            using var fv = F(H(16));
            string v = string.IsNullOrWhiteSpace(value) ? "—" : value;
            // برچسب و مقدار به‌صورت یک خط راست‌چین (برچسب چسبیده به لبهٔ راست، مقدار سمت چپ آن)
            float labelW = g.MeasureString(label, fl, int.MaxValue, rtl).Width;
            float valW = g.MeasureString(v, fv, int.MaxValue, rtl).Width;
            float startX = colX + colW - labelW - W(8) - valW;
            if (startX < colX) startX = colX;
            g.DrawString(v, fv, Brushes.Black, new RectangleF(startX, yy, valW + 2, H(24)), rtl);
            g.DrawString(label, fl, Brushes.Black, new RectangleF(colX + colW - labelW, yy, labelW + 2, H(24)), rtl);
            yy += H(28);
        }

        float colW = (r.Width - 2 * margin - W(16)) / 2f;
        float colLeft = X(28);
        float colRight = colLeft + colW + W(16);
        // در RTL، ستون اصلی (مشتری) سمت راست و ستون دستگاه سمت چپ
        float yy = cy;
        Field("نام مشتری:", rec.CustomerName, ref yy, colRight, colW);
        Field("شماره تماس:", rec.CustomerPhone, ref yy, colRight, colW);
        Field("تحویل‌گیرنده:", rec.Recipient, ref yy, colRight, colW);
        Field("مهندس تعمیرکار:", rec.Engineer, ref yy, colRight, colW);

        float yy2 = cy;
        Field("نوع دستگاه:", rec.DeviceType, ref yy2, colLeft, colW);
        Field("برند:", rec.Brand, ref yy2, colLeft, colW);
        Field("مدل دستگاه:", rec.DeviceModel, ref yy2, colLeft, colW);
        Field("کد / رمز:", rec.DeviceCode, ref yy2, colLeft, colW);

        cy = Math.Max(yy, yy2) + H(6);

        // ---------- معایب و لوازم ----------
        void Block(string label, string value, ref float y)
        {
            using var fl = F(H(16), FontStyle.Bold);
            using var fv = F(H(16));
            g.DrawString(label, fl, Brushes.Black, new RectangleF(X(28), y, r.Width - 2 * margin, H(22)), rtl);
            y += H(24);
            var box = new RectangleF(X(28), y, r.Width - 2 * margin, H(46));
            using (var bp = new Pen(Color.FromArgb(150, 150, 150), 1))
                g.DrawRectangle(bp, box.X, box.Y, box.Width, box.Height);
            g.DrawString(string.IsNullOrEmpty(value) ? "—" : value, fv, Brushes.Black,
                new RectangleF(box.X + W(4), box.Y + H(4), box.Width - W(8), box.Height - H(8)), rtl);
            y += H(52);
        }
        Block("معایب / ایرادات اعلام‌شده:", rec.Faults, ref cy);
        Block("لوازم جانبی همراه:", rec.Accessories, ref cy);

        // ---------- هزینه ----------
        using (var costBrush = new SolidBrush(Color.FromArgb(245, 246, 250)))
            g.FillRectangle(costBrush, X(28), cy, r.Width - 2 * margin, H(46));
        using (var cp = new Pen(Color.FromArgb(60, 60, 60), Math.Max(1f, u)))
            g.DrawRectangle(cp, X(28), cy, r.Width - 2 * margin, H(46));
        using (var fcl = F(H(15)))
        using (var fcv = F(H(16), FontStyle.Bold))
        {
            g.DrawString("هزینه پیش‌بینی‌شده:", fcl, Brushes.Black, new RectangleF(X(40), cy + H(4), colW, H(22)), rtl);
            g.DrawString(Ui.MoneyRial(rec.EstCost), fcv, Brushes.Black, new RectangleF(X(40), cy + H(24), colW, H(22)), rtl);
            g.DrawString("هزینه نهایی:", fcl, Brushes.Black, new RectangleF(colRight, cy + H(4), colW, H(22)), rtl);
            g.DrawString(rec.HasFinalCost ? Ui.MoneyRial(rec.FinalCost) : "پس از اتمام تعمیر", fcv, Brushes.Black,
                new RectangleF(colRight, cy + H(24), colW, H(22)), rtl);
        }
        cy += H(56);

        // ---------- شرایط و تعهدات ----------
        using (var ft = F(H(16), FontStyle.Bold))
            g.DrawString("شرایط و تعهدات:", ft, Brushes.Black, new RectangleF(X(28), cy, W(400), H(22)), rtl);
        cy += H(24);
        using (var fb = F(H(13)))
        {
            int idx = 1;
            foreach (var t in terms)
            {
                var txt = $"{idx}. {t.Text}";
                float h = g.MeasureString(txt, fb, (int)(r.Width - 2 * margin - W(10))).Height;
                g.DrawString(txt, fb, Brushes.Black, new RectangleF(X(28), cy, r.Width - 2 * margin - W(10), h), rtl);
                cy += h + H(2);
                idx++;
                if (cy > r.Bottom - H(150)) break; // جلوگیری از سرریز
            }
        }

        // ---------- یادداشت و توضیحات (پر کردن فضای میانی) ----------
        if (cy < r.Bottom - H(210))
        {
            using (var fn = F(H(15), FontStyle.Bold))
                g.DrawString("توضیحات / یادداشت:", fn, Brushes.Black, new RectangleF(X(28), cy, W(400), H(22)), rtl);
            cy += H(24);
            var noteBox = new RectangleF(X(28), cy, r.Width - 2 * margin, H(60));
            using (var np = new Pen(Color.FromArgb(150, 150, 150), 1))
                g.DrawRectangle(np, noteBox.X, noteBox.Y, noteBox.Width, noteBox.Height);
            using (var nv = F(H(15)))
                g.DrawString(string.IsNullOrEmpty(rec.Notes) ? "" : rec.Notes, nv, Brushes.Black,
                    new RectangleF(noteBox.X + W(4), noteBox.Y + H(4), noteBox.Width - W(8), noteBox.Height - H(8)), rtl);
            cy += H(66);
            if (!string.IsNullOrEmpty(s.FollowUpNote))
            {
                using (var fu = F(H(14), FontStyle.Bold))
                using (var fub = new SolidBrush(Color.FromArgb(45, 62, 92)))
                    g.DrawString(s.FollowUpNote, fu, fub, new RectangleF(X(28), cy, r.Width - 2 * margin, H(22)), rtl);
                cy += H(26);
            }
            if (rec.Status == RepairStatus.Delivered && !string.IsNullOrEmpty(rec.DeliveryDate))
            {
                using (var dl = F(H(15)))
                    g.DrawString($"تاریخ تحویل به مشتری: {Jalali.ToPersianDigits(rec.DeliveryDate)}", dl, Brushes.Black,
                        new RectangleF(X(28), cy, r.Width - 2 * margin, H(22)), rtl);
            }
        }

        // ---------- امضا ----------
        float sigY = r.Bottom - H(120);
        using (var fs = F(H(15)))
        using (var sp = new Pen(Color.FromArgb(120, 120, 120), 1))
        {
            float halfW = (r.Width - 2 * margin) / 2f;
            g.DrawString("امضای تحویل‌گیرنده / مالک دستگاه", fs, Brushes.Black, new RectangleF(colLeft, sigY, halfW, H(22)), rtl);
            g.DrawLine(sp, colLeft + W(20), sigY + H(60), colLeft + halfW - W(20), sigY + H(60));
            g.DrawString("امضای تعمیرکار / مهر فروشگاه", fs, Brushes.Black, new RectangleF(colRight, sigY, halfW, H(22)), rtl);
            g.DrawLine(sp, colRight + W(20), sigY + H(60), colRight + halfW - W(20), sigY + H(60));
        }

        // ---------- پاورقی ----------
        using (var ff = F(H(12)))
        {
            string phones = string.Join("  |  ", new[] { s.Phone1, s.Phone2, s.Phone3 }.Where(p => !string.IsNullOrWhiteSpace(p)));
            string foot = $"اعتبار قبض {Jalali.ToPersianDigits(s.ValidityDays.ToString())} روز از تاریخ ثبت" +
                          (string.IsNullOrEmpty(phones) ? "" : $"   •   تلفن: {Jalali.ToPersianDigits(phones)}");
            g.DrawString(foot, ff, Brushes.DimGray, new RectangleF(X(28), r.Bottom - H(50), r.Width - 2 * margin, H(18)), rtl);
            if (!string.IsNullOrEmpty(s.Address))
                g.DrawString("نشانی: " + s.Address, ff, Brushes.DimGray, new RectangleF(X(28), r.Bottom - H(32), r.Width - 2 * margin, H(18)), rtl);
        }

        logo?.Dispose();
    }

    private static StringAlignment StringFormatAlignment() => StringAlignment.Far;

    private static RectangleF FitRect(Size img, RectangleF box)
    {
        float ratio = Math.Min(box.Width / img.Width, box.Height / img.Height);
        float w = img.Width * ratio, h = img.Height * ratio;
        return new RectangleF(box.X + (box.Width - w) / 2, box.Y + (box.Height - h) / 2, w, h);
    }

    /// <summary>
    /// رندر یک برگه کامل به Bitmap.
    /// A5: یک نسخه. A4: دو نسخه (مشتری و فروشگاه) — در حالت عمودی روی هم، در حالت افقی کنار هم؛ همیشه صاف.
    /// </summary>
    public static Bitmap RenderSheet(RepairRecord rec, AppSettings s, IReadOnlyList<Term> terms, ReceiptSize size, bool landscape = false)
    {
        if (size == ReceiptSize.A5)
        {
            double w = landscape ? A5mm.h : A5mm.w;
            double h = landscape ? A5mm.w : A5mm.h;
            var bmp = new Bitmap(Px(w), Px(h));
            bmp.SetResolution(Dpi, Dpi);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            // در A5 افقی، یک نسخه به‌صورت چرخیدهٔ کامل
            DrawCopy(g, new RectangleF(0, 0, bmp.Width, bmp.Height), rec, s, terms, "مشتری");
            return bmp;
        }
        else if (!landscape)
        {
            // A4 عمودی: دو نسخه روی هم
            var bmp = new Bitmap(Px(A4mm.w), Px(A4mm.h));
            bmp.SetResolution(Dpi, Dpi);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            float W = bmp.Width, slotH = bmp.Height / 2f;
            float gap = Px(8f);                    // فاصلهٔ دو نسخه دور خط برش
            float areaH = slotH - gap / 2f;
            float copyH = W * (float)(A5mm.h / A5mm.w);
            float scale = Math.Min(1f, areaH / copyH);
            float cw = W * scale, ch = copyH * scale;
            float x = (W - cw) / 2f;
            DrawCopy(g, new RectangleF(x, (areaH - ch) / 2f, cw, ch), rec, s, terms, "مشتری");
            DrawCopy(g, new RectangleF(x, slotH + gap / 2f + (areaH - ch) / 2f, cw, ch), rec, s, terms, "فروشگاه");
            using var cut = new Pen(Color.Gray, 2) { DashStyle = DashStyle.Dash };
            g.DrawLine(cut, 0, slotH, bmp.Width, slotH);
            using var fc = F(13, FontStyle.Bold);
            g.DrawString("محل برش", fc, Brushes.Gray, new PointF(bmp.Width - 120, slotH - 22));
            return bmp;
        }
        else
        {
            // A4 افقی: دو نسخه کنار هم، هر دو صاف (عمودی)
            var bmp = new Bitmap(Px(A4mm.h), Px(A4mm.w)); // 297 x 210
            bmp.SetResolution(Dpi, Dpi);
            using var g = Graphics.FromImage(bmp);
            g.Clear(Color.White);
            float slotW = bmp.Width / 2f, H = bmp.Height;
            float gap = Px(8f);                    // فاصلهٔ دو نسخه دور خط برش
            float areaW = slotW - gap / 2f;
            float copyH = areaW * (float)(A5mm.h / A5mm.w);
            float scale = Math.Min(1f, H / copyH);
            float cw = areaW * scale, ch = copyH * scale;
            float y = (H - ch) / 2f;
            float xLeft = (areaW - cw) / 2f;
            float xRight = slotW + gap / 2f + (areaW - cw) / 2f;
            // در RTL، نسخهٔ مشتری راست و فروشگاه چپ
            DrawCopy(g, new RectangleF(xRight, y, cw, ch), rec, s, terms, "مشتری");
            DrawCopy(g, new RectangleF(xLeft, y, cw, ch), rec, s, terms, "فروشگاه");
            using var cut = new Pen(Color.Gray, 2) { DashStyle = DashStyle.Dash };
            g.DrawLine(cut, slotW, 0, slotW, bmp.Height);
            using var fc = F(13, FontStyle.Bold);
            g.DrawString("محل برش", fc, Brushes.Gray, new PointF(slotW - 42, bmp.Height / 2f - 10));
            return bmp;
        }
    }

    /// <summary>چاپ مستقیم با گزینه‌ها (بدون دیالوگ). برای دکمهٔ چاپ در پنجرهٔ پیش‌نمایش.</summary>
    public static void PrintWithOptions(RepairRecord rec, AppSettings s, IReadOnlyList<Term> terms, PrintOptions o)
    {
        using var doc = new ReceiptPrintDoc(rec, s, terms, o);
        doc.Print();
    }

    /// <summary>باز کردن دیالوگ چاپ ویندوز برای «تنظیمات پیشرفتهٔ چاپگر» (خصوصیات درایور).</summary>
    public static void ShowPrinterAdvanced(IWin32Window owner, string? printerName)
    {
        using var doc = new ReceiptPrintDoc(null!, null!, Array.Empty<Term>(), new PrintOptions { PrinterName = printerName });
        using var pd = new PrintDialog { Document = doc, AllowSomePages = false, ShowHelp = false, UseEXDialog = false };
        pd.ShowDialog(owner); // کاربر از اینجا Printer Properties را می‌زند
    }

    /// <summary>تصویر پیش‌نمایش برگه با حاشیهٔ قابل‌تنظیم و جهت (برای نمایش در پنجرهٔ پیش‌نمایش).</summary>
    public static Bitmap PreviewBitmap(RepairRecord rec, AppSettings s, IReadOnlyList<Term> terms, PrintOptions o)
    {
        const int dpi = 150;
        double mmW = o.Size == ReceiptSize.A5 ? 148 : 210;
        double mmH = o.Size == ReceiptSize.A5 ? 210 : 297;
        if (o.Landscape) { (mmW, mmH) = (mmH, mmW); }
        int pw = (int)Math.Round(mmW / 25.4 * dpi);
        int ph = (int)Math.Round(mmH / 25.4 * dpi);

        var sheet = RenderSheet(rec, s, terms, o.Size, o.Landscape);
        var page = new Bitmap(pw, ph);
        page.SetResolution(dpi, dpi);
        using (var g = Graphics.FromImage(page))
        {
            g.Clear(Color.White);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            int inset = Math.Max(0, (int)Math.Round(o.MarginHundredths / 100.0 * dpi));
            float aw = pw - 2f * inset, ah = ph - 2f * inset;
            if (aw <= 1 || ah <= 1) { inset = 0; aw = pw; ah = ph; }
            float scale = Math.Min(aw / sheet.Width, ah / sheet.Height);
            float w = sheet.Width * scale, h = sheet.Height * scale;
            g.DrawImage(sheet, inset + (aw - w) / 2, inset + (ah - h) / 2, w, h);
        }
        sheet.Dispose();
        return page;
    }

    private class ReceiptPrintDoc : PrintDocument
    {
        private readonly RepairRecord _rec;
        private readonly AppSettings _s;
        private readonly IReadOnlyList<Term> _terms;
        private readonly PrintOptions _o;
        private Bitmap[] _pages = Array.Empty<Bitmap>();
        private int _page;

        public ReceiptPrintDoc(RepairRecord rec, AppSettings s, IReadOnlyList<Term> terms, PrintOptions o)
        {
            _rec = rec; _s = s; _terms = terms; _o = o;
            // برای چاپ افقی، پرچم Landscape را استفاده نمی‌کنیم (روی برخی درایورها مثل Canon باعث
            // افتادن محتوا در پایین کاغذ می‌شود). به‌جایش خودِ تصویر را در OnPrintPage می‌چرخانیم.
            DefaultPageSettings.Landscape = false;
            // ابعاد به «صدم اینچ»: A5 = 148x210mm = 583x827 ; A4 = 210x297mm = 827x1169
            if (o.Size == ReceiptSize.A5)
                DefaultPageSettings.PaperSize = FindPaper("A5", 583, 827);
            else
                DefaultPageSettings.PaperSize = FindPaper("A4", 827, 1169);
            // حاشیه در خودِ OnPrintPage به‌صورت inset اعمال می‌شود تا قابل‌تنظیم و مطمئن باشد
            DefaultPageSettings.Margins = new System.Drawing.Printing.Margins(0, 0, 0, 0);
            OriginAtMargins = false;
            if (!string.IsNullOrEmpty(o.PrinterName))
            {
                try { PrinterSettings.PrinterName = o.PrinterName!; } catch { }
            }
            try
            {
                int max = PrinterSettings.IsValid ? PrinterSettings.MaximumCopies : (short)1;
                if (max >= 1) PrinterSettings.Copies = (short)Math.Clamp(o.Copies, 1, Math.Max(1, max));
            }
            catch { }
        }

        private PaperSize FindPaper(string name, int wHundredths, int hHundredths)
        {
            PaperSize? best = null;
            int bestDiff = int.MaxValue;
            foreach (PaperSize p in PrinterSettings.PaperSizes)
            {
                int diff = Math.Abs(p.Width - wHundredths) + Math.Abs(p.Height - hHundredths);
                bool near = diff <= 90;
                bool named = p.PaperName.Contains(name, StringComparison.OrdinalIgnoreCase);
                if ((near || named) && diff < bestDiff) { best = p; bestDiff = diff; }
            }
            if (best != null) return best;
            return new PaperSize(name, wHundredths, hHundredths);
        }

        protected override void OnBeginPrint(PrintEventArgs e)
        {
            _page = 0;
            _pages = new[] { ReceiptImage.RenderSheet(_rec, _s, _terms, _o.Size, _o.Landscape) };
            base.OnBeginPrint(e);
        }

        protected override void OnPrintPage(PrintPageEventArgs e)
        {
            var img = _pages[_page];
            // در حالت افقی، تصویرِ عریض را ۹۰ درجه می‌چرخانیم تا روی کاغذِ عمودی (A4/A5) کل صفحه را پر کند؛
            // با چرخاندن کاغذ توسط کاربر، دو نسخه صاف و تمام‌صفحه دیده می‌شوند.
            Bitmap toDraw = img;
            bool dispose = false;
            if (_o.Landscape && img.Width > img.Height)
            {
                toDraw = (Bitmap)img.Clone();
                toDraw.RotateFlip(RotateFlipType.Rotate90FlipNone);
                dispose = true;
            }
            var area = e.PageSettings.PrintableArea;
            // حاشیهٔ قابل‌تنظیم: ناحیهٔ چاپ را از هر طرف به اندازهٔ margin کم کن
            float inset = Math.Max(0, _o.MarginHundredths);
            float left = area.Left + inset;
            float top = area.Top + inset;
            float aw = area.Width - 2 * inset;
            float ah = area.Height - 2 * inset;
            if (aw <= 1 || ah <= 1) { left = area.Left; top = area.Top; aw = area.Width; ah = area.Height; }
            float scale = Math.Min(aw / toDraw.Width, ah / toDraw.Height);
            float w = toDraw.Width * scale, h = toDraw.Height * scale;
            e.Graphics.DrawImage(toDraw, left + (aw - w) / 2, top + (ah - h) / 2, w, h);
            if (dispose) toDraw.Dispose();
            _page++;
            e.HasMorePages = _page < _pages.Length;
            base.OnPrintPage(e);
        }

        protected override void OnEndPrint(PrintEventArgs e)
        {
            foreach (var b in _pages) b.Dispose();
            _pages = Array.Empty<Bitmap>();
            base.OnEndPrint(e);
        }
    }
}

