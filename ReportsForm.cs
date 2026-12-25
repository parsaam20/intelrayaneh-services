using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>گزارش‌گیری و خروجی اکسل/PDF.</summary>
public class ReportsForm : Form
{
    private TextBox _search = null!;
    private ComboBox _status = null!, _engineer = null!, _devType = null!;
    private JalaliPicker _from = null!, _to = null!;
    private DataGridView _grid = null!;
    private Label _summary = null!;
    private List<RepairRecord> _data = new();

    public ReportsForm()
    {
        Text = "گزارش و خروجی";
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(1100, 680);
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => Run();
    }

    private void BuildUi()
    {
        var top = new CardPanel { Dock = DockStyle.Top, Height = 150, Margin = new Padding(16, 12, 16, 6), Padding = new Padding(14, 12, 14, 10) };

        _search = new TextBox { Width = 220, Font = Ui.Font(), PlaceholderText = "جستجو...", BorderStyle = BorderStyle.FixedSingle };
        _status = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, Font = Ui.Font(), BackColor = Theme.PrimaryLight, ForeColor = Theme.PrimaryDark, FlatStyle = FlatStyle.Flat };
        _status.Items.AddRange(new object[] { "همه وضعیت‌ها", "در حال تعمیر", "آماده تحویل", "تحویل شده" });
        _status.SelectedIndex = 0;
        _engineer = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDown, Font = Ui.Font(), BackColor = Theme.PrimaryLight, ForeColor = Theme.PrimaryDark, FlatStyle = FlatStyle.Flat };
        _devType = new ComboBox { Width = 150, DropDownStyle = ComboBoxStyle.DropDown, Font = Ui.Font(), BackColor = Theme.PrimaryLight, ForeColor = Theme.PrimaryDark, FlatStyle = FlatStyle.Flat };
        _from = new JalaliPicker { Width = 150 };
        _to = new JalaliPicker { Width = 150 };

        var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, RightToLeft = RightToLeft.No };
        flow.Controls.Add(_search);
        flow.Controls.Add(RCap("وضعیت:")); flow.Controls.Add(_status);
        flow.Controls.Add(RCap("مهندس:")); flow.Controls.Add(_engineer);
        flow.Controls.Add(RCap("نوع:")); flow.Controls.Add(_devType);
        flow.Controls.Add(Group("از تاریخ:", _from));
        flow.Controls.Add(Group("تا:", _to));

        var btnRun = new RoundedButton { Text = "اجرای گزارش", Size = new Size(120, 32), Radius = 9, Fill = Theme.Primary, Margin = new Padding(10, 6, 4, 0) };
        btnRun.Click += (s, e) => Run();
        var btnXlsx = new RoundedButton { Text = "خروجی اکسل", Size = new Size(120, 32), Radius = 9, Fill = Theme.Success, Margin = new Padding(6, 6, 4, 0) };
        btnXlsx.Click += (s, e) => ExportExcel();
        var btnPdf = new RoundedButton { Text = "خروجی PDF", Size = new Size(120, 32), Radius = 9, Fill = Theme.Danger, Margin = new Padding(6, 6, 4, 0) };
        btnPdf.Click += (s, e) => ExportPdf();
        var btnPrint = new RoundedButton { Text = "🖨 چاپ رسید", Size = new Size(120, 32), Radius = 9, Fill = Theme.Info, Margin = new Padding(6, 6, 4, 0) };
        btnPrint.Click += (s, e) => PrintSelected();
        _summary = new Label { AutoSize = true, Font = Theme.Bold(10f), ForeColor = Theme.Text, Margin = new Padding(14, 10, 0, 0) };
        flow.Controls.AddRange(new Control[] { btnRun, btnXlsx, btnPdf, btnPrint, _summary });
        top.Controls.Add(flow);

        _grid = Ui.MakeGrid();
        _grid.Columns.Add(Ui.Col("رسید", nameof(RepairRecord.ReceiptNo), 55));
        _grid.Columns.Add(Ui.Col("تاریخ", nameof(RepairRecord.RegDate), 92));
        _grid.Columns.Add(Ui.Col("مشتری", nameof(RepairRecord.CustomerName), 110));
        _grid.Columns.Add(Ui.Col("تماس", nameof(RepairRecord.CustomerPhone), 110));
        _grid.Columns.Add(Ui.Col("نوع", nameof(RepairRecord.DeviceType), 65));
        _grid.Columns.Add(Ui.Col("برند", nameof(RepairRecord.Brand), 70));
        _grid.Columns.Add(Ui.Col("مدل", nameof(RepairRecord.DeviceModel), 90));
        _grid.Columns.Add(Ui.Col("مهندس", nameof(RepairRecord.Engineer), 85));
        _grid.Columns.Add(Ui.Col("معایب", nameof(RepairRecord.Faults), 130));
        _grid.Columns.Add(Ui.Col("پیش‌بینی", nameof(RepairRecord.EstCost), 90, true));
        _grid.Columns.Add(Ui.Col("نهایی", nameof(RepairRecord.FinalCost), 90, true));
        _grid.Columns.Add(Ui.Col("خطا٪", nameof(RepairRecord.EstErrorPct), 60, true));
        _grid.Columns.Add(Ui.Col("وضعیت", nameof(RepairRecord.StatusText), 85));
        _grid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0) return;
            if (_grid.Rows[e.RowIndex].DataBoundItem is not RepairRecord r) return;
            var name = _grid.Columns[e.ColumnIndex].Name;
            switch (name)
            {
                case "پیش‌بینی":
                    e.Value = Ui.Money(r.EstCost); e.FormattingApplied = true; break;
                case "نهایی":
                    e.Value = r.HasFinalCost ? Ui.Money(r.FinalCost) : "—"; e.FormattingApplied = true; break;
                case "خطا٪":
                    e.Value = r.HasFinalCost ? $"{r.EstErrorPct:F1}%" : "—"; e.FormattingApplied = true; break;
            }
        };

        var gridCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(16, 4, 16, 12), Padding = new Padding(6) };
        gridCard.Controls.Add(_grid);
        Controls.Add(gridCard);
        Controls.Add(top);
        Ui.ApplyRtl(this);

        // پر کردن کمبوها
        foreach (var n in Db.GetActiveNames("engineer")) _engineer.Items.Add(n);
        foreach (var n in Db.GetActiveNames("devicetype")) _devType.Items.Add(n);
    }

    private static Label RCap(string t) => new()
    { Text = t, AutoSize = true, Font = Ui.Font(), ForeColor = Theme.TextMuted, Margin = new Padding(12, 10, 4, 0) };

    // برچسب + کنترل در یک واحد که هنگام wrap از هم جدا نشوند
    private static FlowLayoutPanel Group(string label, Control c)
    {
        var fl = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            BackColor = Color.Transparent,
            Margin = new Padding(8, 4, 4, 0)
        };
        fl.Controls.Add(new Label { Text = label, AutoSize = true, Font = Ui.Font(), ForeColor = Theme.TextMuted, Margin = new Padding(0, 8, 4, 0) });
        fl.Controls.Add(c);
        return fl;
    }

    private List<RepairRecord> Filtered()
    {
        int st = _status.SelectedIndex - 1;
        string from = Jalali.IsValid(_from.Value) ? _from.Value.Trim() : "";
        string to = Jalali.IsValid(_to.Value) ? _to.Value.Trim() : "";
        var list = Db.Query(_search.Text.Trim(), st, from, to);
        if (!string.IsNullOrWhiteSpace(_engineer.Text))
            list = list.Where(x => x.Engineer.Contains(_engineer.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        if (!string.IsNullOrWhiteSpace(_devType.Text))
            list = list.Where(x => x.DeviceType.Contains(_devType.Text.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();
        return list;
    }

    private void Run()
    {
        _data = Filtered();
        _grid.DataSource = null;
        _grid.DataSource = _data;
        long se = _data.Sum(x => x.EstCost), sf = _data.Sum(x => x.FinalCost);
        _summary.Text = $"{Jalali.ToPersianDigits(_data.Count.ToString())} رکورد | جمع پیش‌بینی {Ui.Money(se)} | جمع نهایی {Ui.Money(sf)}";
    }

    private void PrintSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RepairRecord r) { Ui.Info("لطفاً یک ردیف را انتخاب کنید."); return; }
        using var pv = new ReceiptPreviewForm(r.Id) { Owner = this };
        pv.ShowDialog();
    }

    private void ExportExcel()
    {
        if (_data.Count == 0) { Ui.Info("داده‌ای برای خروجی وجود ندارد."); return; }
        using var dlg = new SaveFileDialog { Filter = "فایل اکسل|*.xlsx", FileName = "tamir-report.xlsx", Title = "خروجی اکسل" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            Export.ToExcel(_data, Db.GetSettings(), dlg.FileName);
            if (Ui.Ask("فایل اکسل ساخته شد. باز شود؟", "خروجی اکسل") == DialogResult.Yes)
                Open(dlg.FileName);
        }
        catch (Exception ex) { Ui.Warn("خطا:\n" + ex.Message); }
    }

    private void ExportPdf()
    {
        if (_data.Count == 0) { Ui.Info("داده‌ای برای خروجی وجود ندارد."); return; }
        using var dlg = new SaveFileDialog { Filter = "فایل PDF|*.pdf", FileName = "tamir-report.pdf", Title = "خروجی PDF" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            Export.ReportToPdf(_data, Db.GetSettings(), dlg.FileName);
            if (Ui.Ask("فایل PDF ساخته شد. باز شود؟", "خروجی PDF") == DialogResult.Yes)
                Open(dlg.FileName);
        }
        catch (Exception ex) { Ui.Warn("خطا:\n" + ex.Message); }
    }

    private static void Open(string path)
    {
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(path) { UseShellExecute = true }); }
        catch { }
    }
}
