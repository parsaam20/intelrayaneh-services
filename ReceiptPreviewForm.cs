using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>پیش‌نمایش چاپ به سبک Word: کاغذ روی بوم + پنل تنظیمات + چاپ مستقیم.</summary>
public class ReceiptPreviewForm : Form
{
    private readonly long _id;
    private readonly ComboBox _printer = new(), _paper = new(), _orient = new();
    private readonly NumericUpDown _marginMm = new();
    private readonly NumericUpDown _copies = new();
    private readonly TrackBar _zoom = new();
    private readonly Panel _canvas = new();
    private readonly Panel _paperBox = new();
    private readonly PictureBox _page = new();
    private readonly Label _zoomLbl = new();
    private Bitmap? _bmp;

    public ReceiptPreviewForm(long id)
    {
        _id = id;
        Text = "پیش‌نمایش چاپ";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1120, 820);
        MinimumSize = new Size(900, 640);
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => { LoadPrinters(); Rerender(); };
    }

    private void BuildUi()
    {
        // ---------- نوار ابزار بالا ----------
        var top = new Panel { Dock = DockStyle.Top, Height = 58, BackColor = Theme.Primary };
        var title = new Label { Text = "🖨  پیش‌نمایش چاپ", Location = new Point(18, 16), AutoSize = true, Font = Theme.Title(13f), ForeColor = Color.White };
        var btnPrint = Btn("چاپ", 470, Theme.Success, (s, e) => DoPrint());
        var btnAdv = Btn("تنظیمات پیشرفتهٔ چاپگر", 600, Color.FromArgb(100, 116, 139), (s, e) => DoAdvanced());
        var btnPdf = Btn("خروجی PDF", 830, Theme.Accent, (s, e) => DoPdf());
        var btnEdit = Btn("ویرایش", 940, Color.FromArgb(120, 120, 120), (s, e) => DoEdit());
        var btnClose = Btn("بستن", 1030, Theme.Danger, (s, e) => Close());
        top.Controls.AddRange(new Control[] { title, btnPrint, btnAdv, btnPdf, btnEdit, btnClose });

        // ---------- پنل تنظیمات (چپ) ----------
        var side = new CardPanel { Dock = DockStyle.Right, Width = 290, Margin = new Padding(0), Padding = new Padding(18, 16, 18, 16), Title = "تنظیمات چاپ" };
        int sy = 54;
        void AddRow(string label, Control c)
        {
            side.Controls.Add(new Label { Text = label, Location = new Point(18, sy), AutoSize = true, Font = Ui.Font(9f), ForeColor = Theme.TextMuted });
            c.Location = new Point(18, sy + 22);
            c.Width = side.Width - 36;
            side.Controls.Add(c);
            sy += 62;
        }
        _printer.FlatStyle = FlatStyle.Flat; _printer.Font = Ui.Font(); _printer.DropDownStyle = ComboBoxStyle.DropDownList;
        _printer.BackColor = Theme.PrimaryLight; _printer.ForeColor = Theme.PrimaryDark;
        _paper.BackColor = Theme.PrimaryLight; _paper.ForeColor = Theme.PrimaryDark;
        _orient.BackColor = Theme.PrimaryLight; _orient.ForeColor = Theme.PrimaryDark;
        _paper.FlatStyle = FlatStyle.Flat; _paper.Font = Ui.Font(); _paper.DropDownStyle = ComboBoxStyle.DropDownList;
        _paper.Items.AddRange(new object[] { "A5 (۱۴۸×۲۱۰)", "A4 (۲۱۰×۲۹۷) — دو نسخه" }); _paper.SelectedIndex = 1;
        _orient.FlatStyle = FlatStyle.Flat; _orient.Font = Ui.Font(); _orient.DropDownStyle = ComboBoxStyle.DropDownList;
        _orient.Items.AddRange(new object[] { "عمودی", "افقی" }); _orient.SelectedIndex = 1;
        _marginMm.Font = Ui.Font(); _marginMm.Minimum = 0; _marginMm.Maximum = 30; _marginMm.Value = 6; _marginMm.DecimalPlaces = 0; _marginMm.Increment = 1;
        _marginMm.BackColor = Theme.PrimaryLight; _marginMm.ForeColor = Theme.PrimaryDark;
        _copies.Font = Ui.Font(); _copies.Minimum = 1; _copies.Maximum = 20; _copies.Value = 1;

        AddRow("چاپگر:", _printer);
        AddRow("اندازهٔ کاغذ:", _paper);
        AddRow("جهت:", _orient);
        AddRow("حاشیه (میلی‌متر):", _marginMm);
        AddRow("تعداد کپی:", _copies);

        side.Controls.Add(new Label { Text = "بزرگ‌نمایی:", Location = new Point(18, sy), AutoSize = true, Font = Ui.Font(9f), ForeColor = Theme.TextMuted });
        _zoom.Location = new Point(18, sy + 24); _zoom.Width = side.Width - 36;
        _zoom.Minimum = 40; _zoom.Maximum = 200; _zoom.Value = 100; _zoom.TickFrequency = 20;
        _zoomLbl.Location = new Point(18, sy + 58); _zoomLbl.AutoSize = true; _zoomLbl.Font = Ui.Font(); _zoomLbl.ForeColor = Theme.Text; _zoomLbl.Text = "۱۰۰٪";
        side.Controls.Add(_zoom); side.Controls.Add(_zoomLbl);

        _paper.SelectedIndexChanged += (s, e) => Rerender();
        _orient.SelectedIndexChanged += (s, e) => Rerender();
        _marginMm.ValueChanged += (s, e) => Rerender();
        _zoom.Scroll += (s, e) => { _zoomLbl.Text = Jalali.ToPersianDigits(_zoom.Value + "٪"); LayoutPaper(); };

        // ---------- بوم پیش‌نمایش ----------
        _canvas.Dock = DockStyle.Fill;
        _canvas.BackColor = Color.FromArgb(217, 221, 228);
        _canvas.AutoScroll = true;
        _canvas.Paint += Canvas_Paint;

        _paperBox.BackColor = Color.White;
        _paperBox.BorderStyle = BorderStyle.None;
        _page.Dock = DockStyle.Fill;
        _page.SizeMode = PictureBoxSizeMode.Zoom;
        _page.BackColor = Color.White;
        _paperBox.Controls.Add(_page);
        _canvas.Controls.Add(_paperBox);
        _canvas.Resize += (s, e) => LayoutPaper();

        Controls.Add(_canvas);
        Controls.Add(side);
        Controls.Add(top);
        Ui.ApplyRtl(this);
        foreach (Control c in top.Controls) c.RightToLeft = RightToLeft.Yes;
    }

    private Button Btn(string text, int x, Color back, EventHandler onClick)
    {
        var b = new RoundedButton { Text = text, Location = new Point(x, 13), Size = new Size(120, 32), Radius = 9, Fill = back };
        if (text == "بستن") { b.Width = 90; }
        if (text == "ویرایش") { b.Width = 90; }
        if (text == "خروجی PDF") { b.Width = 110; }
        if (text == "تنظیمات پیشرفتهٔ چاپگر") { b.Width = 210; }
        b.Click += onClick;
        return b;
    }

    private void LoadPrinters()
    {
        try
        {
            foreach (string name in System.Drawing.Printing.PrinterSettings.InstalledPrinters)
                _printer.Items.Add(name);
            string def = new System.Drawing.Printing.PrinterSettings().PrinterName;
            if (_printer.Items.Contains(def)) _printer.SelectedItem = def;
            else if (_printer.Items.Count > 0) _printer.SelectedIndex = 0;
        }
        catch { }
    }

    private PrintOptions Current()
    {
        int marginHundredths = (int)Math.Round((double)_marginMm.Value * 100.0 / 25.4);
        return new PrintOptions
        {
            Size = _paper.SelectedIndex == 0 ? ReceiptSize.A5 : ReceiptSize.A4,
            Landscape = _orient.SelectedIndex == 1,
            Copies = (int)_copies.Value,
            MarginHundredths = marginHundredths,
            PrinterName = _printer.SelectedItem?.ToString()
        };
    }

    private void Rerender()
    {
        var rec = Db.GetById(_id);
        if (rec == null) { Close(); return; }
        var o = Current();
        _bmp?.Dispose();
        _bmp = ReceiptImage.PreviewBitmap(rec, Db.GetSettings(), Db.GetTerms(), o);
        _page.Image = _bmp;
        LayoutPaper();
    }

    private void LayoutPaper()
    {
        if (_bmp == null) return;
        float baseH = 620f * (_zoom.Value / 100f);
        float ratio = (float)_bmp.Height / _bmp.Width;
        int pw = (int)baseH, ph = (int)(baseH * ratio);
        // نسبت واقعی کاغذ
        pw = (int)(ph / ratio);
        _paperBox.Size = new Size(pw, ph);
        int x = Math.Max(20, (_canvas.ClientSize.Width - pw) / 2);
        _paperBox.Location = new Point(x, 20);
        _canvas.Invalidate();
    }

    private void Canvas_Paint(object? sender, PaintEventArgs e)
    {
        if (_paperBox == null || _bmp == null) return;
        var g = e.Graphics;
        var r = _paperBox.Bounds;
        using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
        {
            g.FillRectangle(sh, r.Right + 2, r.Top + 4, 6, r.Height);
            g.FillRectangle(sh, r.Left + 4, r.Bottom + 2, r.Width, 6);
        }
        using (var bd = new Pen(Theme.BorderStrong, 1))
            g.DrawRectangle(bd, r.X - 1, r.Y - 1, r.Width + 1, r.Height + 1);
    }

    private void DoPrint()
    {
        var rec = Db.GetById(_id);
        if (rec == null) return;
        try
        {
            ReceiptImage.PrintWithOptions(rec, Db.GetSettings(), Db.GetTerms(), Current());
            Ui.Info("رسید به چاپگر فرستاده شد.");
        }
        catch (Exception ex) { Ui.Warn("خطا در چاپ:\n" + ex.Message); }
    }

    private void DoAdvanced()
    {
        try { ReceiptImage.ShowPrinterAdvanced(this, _printer.SelectedItem?.ToString()); }
        catch (Exception ex) { Ui.Warn("خطا:\n" + ex.Message); }
    }

    private void DoPdf()
    {
        var rec = Db.GetById(_id);
        if (rec == null) return;
        using var dlg = new SaveFileDialog { Filter = "فایل PDF|*.pdf", FileName = $"receipt-{rec.ReceiptNo}.pdf", Title = "ذخیرهٔ رسید به‌صورت PDF" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            var o = Current();
            ReceiptPdf.Export(rec, Db.GetSettings(), Db.GetTerms(), o.Size, dlg.FileName);
            if (Ui.Ask("فایل PDF ساخته شد. باز شود؟", "خروجی PDF") == DialogResult.Yes)
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(dlg.FileName) { UseShellExecute = true });
        }
        catch (Exception ex) { Ui.Warn("خطا در ساخت PDF:\n" + ex.Message); }
    }

    private void DoEdit()
    {
        var f = new RecordForm(_id) { Owner = this };
        if (f.ShowDialog() == DialogResult.OK) Rerender();
    }
}
