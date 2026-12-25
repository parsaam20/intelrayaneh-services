using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>کمک‌های مشترک رابط کاربری: فونت فارسی، RTL، فرمت‌دهی.</summary>
public static class Ui
{
    // فونت پیش‌فرض: بی‌تیتر (B Titr) در صورت نصب، وگرنه Tahoma
    public static readonly string FontFamily = ResolveFontFamily();

    private static string ResolveFontFamily()
    {
        try
        {
            var names = System.Drawing.FontFamily.Families.Select(f => f.Name).ToList();
            foreach (var cand in new[] { "B Titr", "BTitr", "B_Titr", "B Mitra", "Tahoma" })
                if (names.Any(n => n.Equals(cand, StringComparison.OrdinalIgnoreCase)))
                    return cand;
        }
        catch { }
        return "Tahoma";
    }

    public const float BaseSize = 9.5f;

    public static Font Font(float size = BaseSize, FontStyle style = FontStyle.Regular)
        => new(FontFamily, size, style);

    private static Icon? _appIcon;
    /// <summary>آیکن برنامه (از منبع تعبیه‌شدهٔ app.ico).</summary>
    public static Icon? AppIcon()
    {
        if (_appIcon == null)
        {
            try
            {
                var asm = System.Reflection.Assembly.GetExecutingAssembly();
                using var st = asm.GetManifestResourceStream("IntelRayanehServices.app.ico");
                if (st != null) _appIcon = new Icon(st);
            }
            catch { }
        }
        return _appIcon;
    }

    /// <summary>اعمال آیکن برنامه روی یک فرم.</summary>
    public static void ApplyIcon(Form f) { var ic = AppIcon(); if (ic != null) f.Icon = ic; }

    public static void ApplyRtl(Control root)
    {
        root.RightToLeft = root is FlowLayoutPanel ? RightToLeft.No : RightToLeft.Yes;
        ApplyFont(root);
        foreach (Control c in root.Controls)
        {
            c.RightToLeft = c is FlowLayoutPanel ? RightToLeft.No : RightToLeft.Yes;
            ApplyFont(c);
            if (c.HasChildren) ApplyRtl(c);
        }
    }

    // فونت فارسی را اعمال می‌کند، اما فونت‌های نماد (آیکن) را دست نمی‌زند
    private static void ApplyFont(Control c)
    {
        if (c.Font == null) { c.Font = Font(); return; }
        string n = c.Font.Name ?? "";
        if (n.Contains("Segoe MDL2", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Segoe Fluent", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Symbol", StringComparison.OrdinalIgnoreCase) ||
            n.Contains("Wingding", StringComparison.OrdinalIgnoreCase))
            return; // آیکن‌ها
        if (n != FontFamily)
            c.Font = Font(c.Font.Size, c.Font.Style);
    }

    /// <summary>فرمت مبلغ با جداکننده هزارگان.</summary>
    public static string Money(long v) => v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>فرمت مبلغ به‌همراه واحد «ریال».</summary>
    public static string MoneyRial(long v) => Money(v) + " ریال";

    /// <summary>تبدیل رشته با جداکننده به عدد؛ در صورت خطا ۰.</summary>
    public static long ParseMoney(string s)
    {
        if (string.IsNullOrWhiteSpace(s)) return 0;
        s = s.Replace(",", "").Replace("٬", "").Replace(" ", "");
        foreach (var (from, to) in new[] { ('۰', '0'), ('۱', '1'), ('۲', '2'), ('۳', '3'), ('۴', '4'),
                                           ('۵', '5'), ('۶', '6'), ('۷', '7'), ('۸', '8'), ('۹', '9') })
            s = s.Replace(from, to);
        return long.TryParse(s, out var v) ? v : 0;
    }

    /// <summary>یک برچسب متنی.</summary>
    public static Label Lbl(string text, int x, int y, int w = 120, int h = 22, float size = BaseSize,
        FontStyle style = FontStyle.Regular, ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        return new Label
        {
            Text = text,
            Location = new Point(x, y),
            Size = new Size(w, h),
            Font = Font(size, style),
            ForeColor = Theme.Text,
            TextAlign = align,
            AutoSize = false
        };
    }

    /// <summary>برچسب عنوان بخش.</summary>
    public static Label Section(string text, int x, int y, int w = 300)
        => Lbl(text, x, y, w, 26, 12f, FontStyle.Bold);

    /// <summary>ورودی متنی یکدست با پس‌زمینهٔ ملایم.</summary>
    public static TextBox Input(int w, int h = 28)
    {
        var t = new TextBox
        {
            Width = w,
            Height = h,
            Font = Font(),
            ForeColor = Theme.Text,
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.FromArgb(246, 250, 251)
        };
        return t;
    }

    /// <summary>کمبو باکس یکدست و رنگی.</summary>
    public static ComboBox Combo(int w, bool dropDown = false)
    {
        return new ComboBox
        {
            Width = w,
            Font = Font(),
            ForeColor = Theme.PrimaryDark,
            BackColor = Theme.PrimaryLight,
            FlatStyle = FlatStyle.Flat,
            DropDownStyle = dropDown ? ComboBoxStyle.DropDown : ComboBoxStyle.DropDownList
        };
    }

    /// <summary>ساخت یک گرید با ظاهر یکسان.</summary>
    public static DataGridView MakeGrid()
    {
        var g = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            ColumnHeadersHeight = 40,
            ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
            EnableHeadersVisualStyles = false,
            AutoGenerateColumns = false,
            AllowUserToResizeRows = false,
            GridColor = Theme.BorderStrong,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single,
            CellBorderStyle = DataGridViewCellBorderStyle.Single,
            Cursor = Cursors.Hand
        };
        g.RowTemplate.Height = 30;
        g.DefaultCellStyle.Padding = new Padding(6, 3, 6, 3);
        g.ColumnHeadersDefaultCellStyle.BackColor = Theme.Primary;
        g.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        g.ColumnHeadersDefaultCellStyle.Font = Font(BaseSize, FontStyle.Bold);
        g.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        g.ColumnHeadersDefaultCellStyle.SelectionBackColor = Theme.Primary;
        g.DefaultCellStyle.Font = Font(BaseSize);
        g.DefaultCellStyle.ForeColor = Theme.Text;
        g.DefaultCellStyle.SelectionBackColor = Theme.PrimaryLight;
        g.DefaultCellStyle.SelectionForeColor = Theme.PrimaryDark;
        g.AlternatingRowsDefaultCellStyle.BackColor = Theme.SurfaceAlt;
        g.DataError += (s, e) => { e.ThrowException = false; };
        g.RightToLeft = RightToLeft.Yes;
        return g;
    }

    public static DataGridViewTextBoxColumn Col(string header, string prop, int fill = 100, bool right = false)
    {
        return new DataGridViewTextBoxColumn
        {
            Name = header,
            HeaderText = header,
            DataPropertyName = prop,
            FillWeight = fill,
            SortMode = DataGridViewColumnSortMode.NotSortable,
            DefaultCellStyle = { Alignment = right ? DataGridViewContentAlignment.MiddleRight : DataGridViewContentAlignment.MiddleLeft }
        };
    }

    /// <summary>پیام‌های استاندارد راست‌به‌چپ.</summary>
    public static DialogResult Info(string msg, string title = "intelrayaneh services")
        => MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Information,
            MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign);

    public static DialogResult Warn(string msg, string title = "توجه")
        => MessageBox.Show(msg, title, MessageBoxButtons.OK, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);

    public static DialogResult Ask(string msg, string title = "تأیید")
        => MessageBox.Show(msg, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question,
            MessageBoxDefaultButton.Button1, MessageBoxOptions.RtlReading);

    /// <summary>دیالوگ ورودی ساده (برای تعریف سریع آیتم). در صورت لغو null برمی‌گرداند.</summary>
    public static string? Prompt(IWin32Window owner, string title, string label, string initial = "")
    {
        using var f = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MaximizeBox = false, MinimizeBox = false,
            ClientSize = new Size(360, 150),
            BackColor = Theme.Surface,
            ShowInTaskbar = false
        };
        var lbl = new Label { Text = label, Location = new Point(20, 20), AutoSize = true, Font = Ui.Font() };
        var txt = new TextBox { Location = new Point(20, 50), Width = 320, Font = Ui.Font(), Text = initial };
        var ok = new RoundedButton { Text = "افزودن", Location = new Point(180, 92), Size = new Size(160, 36), Radius = 9, Fill = Theme.Success };
        ok.Click += (s, e) => { if (string.IsNullOrWhiteSpace(txt.Text)) return; f.DialogResult = DialogResult.OK; };
        var cancel = new RoundedButton { Text = "انصراف", Location = new Point(20, 92), Size = new Size(140, 36), Radius = 9, Ghost = true, Fill = Theme.Danger };
        cancel.Click += (s, e) => { f.DialogResult = DialogResult.Cancel; };
        f.Controls.AddRange(new Control[] { lbl, txt, ok, cancel });
        f.AcceptButton = ok; f.CancelButton = cancel;
        Ui.ApplyRtl(f);
        txt.SelectAll(); txt.Focus();
        return f.ShowDialog(owner) == DialogResult.OK ? txt.Text.Trim() : null;
    }
}
