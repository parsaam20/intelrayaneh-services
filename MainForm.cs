using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace IntelRayanehServices;

public class MainForm : Form
{
    private BannerPanel _banner = null!;
    private Panel _titleBar = null!;
    private Button _btnMax = null!;
    private Sidebar _sidebar = null!;
    private Label _pageTitle = null!;
    private Label _headerDate = null!;
    private Panel _viewHost = null!;
    private DashboardView _dashboard = null!;
    private RecordsView _records = null!;

    public MainForm()
    {
        Text = "intelrayaneh services";
        FormBorderStyle = FormBorderStyle.None;
        Size = new Size(1240, 800);
        MinimumSize = new Size(1060, 640);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => { MaximizedBounds = Screen.FromControl(this).WorkingArea; Navigate("dashboard"); };
        Resize += (_, _) => UpdateMaxGlyph();
    }

    // ================= نوار عنوان سفارشی =================
    private void BuildTitleBar()
    {
        _titleBar = new Panel { Dock = DockStyle.Fill, BackColor = Theme.PrimaryDark, Height = 40 };
        _titleBar.RightToLeft = RightToLeft.No;
        var lbl = new Label { Text = "intelrayaneh services", AutoSize = true, Font = Theme.Bold(11f), ForeColor = Color.White, Location = new Point(14, 10), BackColor = Color.Transparent };
        _titleBar.Controls.Add(lbl);

        var btnClose = CapBtn("\uE8BB", Color.FromArgb(220, 50, 50));
        _btnMax = CapBtn("\uE922", Color.FromArgb(255, 255, 255, 30));
        var btnMin = CapBtn("\uE921", Color.FromArgb(255, 255, 255, 30));
        btnClose.Click += (s, e) => Close();
        _btnMax.Click += (s, e) => ToggleMax();
        btnMin.Click += (s, e) => WindowState = FormWindowState.Minimized;
        _titleBar.Controls.AddRange(new Control[] { btnMin, _btnMax, btnClose });
        _titleBar.Resize += (s, e) =>
        {
            btnClose.Location = new Point(_titleBar.Width - 48, 4);
            _btnMax.Location = new Point(_titleBar.Width - 96, 4);
            btnMin.Location = new Point(_titleBar.Width - 144, 4);
        };
        _titleBar.MouseDown += TitleBar_MouseDown;
        _titleBar.MouseDoubleClick += (s, e) => { if (e.Button == MouseButtons.Left) ToggleMax(); };
    }

    private Button CapBtn(string glyph, Color hover)
    {
        var b = new Button
        {
            Text = glyph, Size = new Size(46, 32), FlatStyle = FlatStyle.Flat,
            BackColor = Color.Transparent, ForeColor = Color.White,
            Font = new Font("Segoe MDL2 Assets", 11f, FontStyle.Regular, GraphicsUnit.Pixel)
        };
        b.FlatAppearance.BorderSize = 0;
        b.FlatAppearance.MouseOverBackColor = hover;
        b.FlatAppearance.MouseDownBackColor = Color.FromArgb(255, 255, 255, 60);
        return b;
    }

    private void ToggleMax() => WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
    private void UpdateMaxGlyph() { if (_btnMax != null) _btnMax.Text = WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922"; }

    private void TitleBar_MouseDown(object? sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        ReleaseCapture();
        SendMessage(Handle, WM_NCLBUTTONDOWN, HTCAPTION, 0);
    }

    private const int WM_NCLBUTTONDOWN = 0xA1;
    private const int HTCAPTION = 2;
    [DllImport("user32.dll")] private static extern bool ReleaseCapture();
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

    protected override void WndProc(ref Message m)
    {
        const int WM_NCHITTEST = 0x84;
        if (m.Msg == WM_NCHITTEST && WindowState != FormWindowState.Maximized)
        {
            base.WndProc(ref m);
            int lp = m.LParam.ToInt32();
            var screen = new Point((short)(lp & 0xFFFF), (short)((lp >> 16) & 0xFFFF));
            var p = PointToClient(screen);
            int b = 7;
            bool l = p.X <= b, r = p.X >= Width - b, t = p.Y <= b, bo = p.Y >= Height - b;
            if (t && l) m.Result = (IntPtr)13;
            else if (t && r) m.Result = (IntPtr)14;
            else if (bo && l) m.Result = (IntPtr)16;
            else if (bo && r) m.Result = (IntPtr)17;
            else if (l) m.Result = (IntPtr)10;
            else if (r) m.Result = (IntPtr)11;
            else if (t) m.Result = (IntPtr)12;
            else if (bo) m.Result = (IntPtr)15;
            return;
        }
        base.WndProc(ref m);
    }

    // ================= چیدمان اصلی =================
    private void BuildUi()
    {
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));  // title bar
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // body

        BuildTitleBar();
        root.Controls.Add(_titleBar, 0, 0);

        // body: content + sidebar
        var body = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Theme.Background };
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // content (چپ)
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 232)); // sidebar (راست)

        // ستون محتوا: سربرگ + میزبان نما
        var contentCol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Theme.Background };
        contentCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        contentCol.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
        contentCol.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var header = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };
        header.Paint += (s, e) => { using var p = new Pen(Theme.Border, 1); e.Graphics.DrawLine(p, 0, header.Height - 1, header.Width, header.Height - 1); };
        _pageTitle = new Label { Text = "داشبورد", AutoSize = true, Font = Theme.Title(15f), ForeColor = Theme.Text };
        _headerDate = new Label { AutoSize = true, Font = Ui.Font(), ForeColor = Theme.TextMuted };
        header.Controls.Add(_pageTitle);
        header.Controls.Add(_headerDate);
        header.Resize += (s, e) =>
        {
            _pageTitle.Location = new Point(header.Width - _pageTitle.Width - 22, 16);
            _headerDate.Text = Jalali.LongDate(Jalali.Today());
            _headerDate.Location = new Point(22, 20);
        };

        _viewHost = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Background };

        contentCol.Controls.Add(header, 0, 0);
        contentCol.Controls.Add(_viewHost, 0, 1);

        // نوار کناری
        _sidebar = new Sidebar { Dock = DockStyle.Fill };
        _sidebar.AddHeader("intelrayaneh", Db.GetSettings().StoreName);
        _sidebar.AddItem("dashboard", "\uE80F", "داشبورد");
        _sidebar.AddItem("records", "\uE9D5", "سوابق تعمیر");
        _sidebar.AddItem("add", "\uE710", "ثبت دستگاه");
        _sidebar.AddItem("reports", "\uE9D2", "گزارش و خروجی");
        _sidebar.AddItem("settings", "\uE713", "تنظیمات");
        _sidebar.AddItem("backup", "\uE9F5", "پشتیبان‌گیری");
        _sidebar.AddItem("help", "\uE897", "راهنما");
        _sidebar.ItemClicked += OnNav;

        body.Controls.Add(contentCol, 0, 0);
        body.Controls.Add(_sidebar, 1, 0);

        root.Controls.Add(body, 0, 1);
        Controls.Add(root);

        // نماها
        _dashboard = new DashboardView { Dock = DockStyle.Fill };
        _records = new RecordsView { Dock = DockStyle.Fill };
        _viewHost.Controls.Add(_dashboard);
        _viewHost.Controls.Add(_records);
    }

    private void RefreshBranding()
    {
        var s = Db.GetSettings();
        _sidebar.AddHeader("intelrayaneh", s.StoreName);
        _sidebar.Invalidate(true);
        // نام فروشگاه در عنوان پنجره هم بازتاب یابد
        Text = string.IsNullOrWhiteSpace(s.StoreName) ? "intelrayaneh services" : s.StoreName;
    }

    private void OnNav(string key)
    {
        switch (key)
        {
            case "dashboard": Navigate("dashboard"); break;
            case "records": Navigate("records"); break;
            case "add":
                {
                    var f = new RecordForm(null) { Owner = this };
                    if (f.ShowDialog() == DialogResult.OK) RefreshCurrent();
                    break;
                }
            case "reports": using (var f = new ReportsForm { Owner = this }) f.ShowDialog(); break;
            case "settings":
                using (var f = new SettingsForm { Owner = this })
                {
                    if (f.ShowDialog() == DialogResult.OK) { RefreshBranding(); RefreshCurrent(); }
                }
                break;
            case "backup": using (var f = new BackupForm { Owner = this }) f.ShowDialog(); break;
            case "help": ShowHelp(); break;
        }
    }

    private void Navigate(string view)
    {
        if (view == "records")
        {
            _records.BringToFront(); _records.Visible = true; _dashboard.Visible = false;
            _pageTitle.Text = "سوابق تعمیر"; _sidebar.SetActive("records");
            _records.RefreshGrid();
        }
        else
        {
            _dashboard.BringToFront(); _dashboard.Visible = true; _records.Visible = false;
            _pageTitle.Text = "داشبورد"; _sidebar.SetActive("dashboard");
            _dashboard.RefreshData();
        }
        _pageTitle.Location = new Point(_pageTitle.Parent!.Width - _pageTitle.Width - 22, 16);
    }

    private void RefreshCurrent()
    {
        if (_dashboard.Visible) _dashboard.RefreshData();
        else _records.RefreshGrid();
    }

    private void ShowHelp()
    {
        Ui.Info(
            "راهنمای استفاده از intelrayaneh services\n\n" +
            "• داشبورد: نمای کلی آمار و نمودارها.\n" +
            "• سوابق تعمیر: جستجو، فیلتر و مشاهدهٔ همهٔ رسیدها (دوبار کلیک = پیش‌نمایش رسید).\n" +
            "• ثبت دستگاه: صدور رسید جدید با شمارهٔ خودکار.\n" +
            "• گزارش و خروجی: فیلتر پیشرفته و خروجی اکسل/PDF.\n" +
            "• تنظیمات: اطلاعات فروشگاه، مهندسین، برندها، انواع دستگاه، شرایط رسید و لوگو.\n" +
            "• پشتیبان‌گیری: گرفتن و بازیابی نسخهٔ امن.\n\n" +
            "ابتدا در «تنظیمات» اطلاعات فروشگاه را کامل کنید.",
            "راهنما");
    }
}
