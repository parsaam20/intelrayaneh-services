using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>نمای سوابق: فیلتر + جدول رکوردها.</summary>
public class RecordsView : UserControl
{
    private DataGridView _grid = null!;
    private TextBox _search = null!;
    private ComboBox _statusFilter = null!;
    private JalaliPicker _from = null!, _to = null!;
    private Label _summary = null!;
    private List<RepairRecord> _current = new();

    public RecordsView()
    {
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => RefreshGrid();
    }

    private void BuildUi()
    {
        var filterCard = new CardPanel { Dock = DockStyle.Top, Height = 96, Margin = new Padding(0), Padding = new Padding(14, 12, 14, 10) };
        _search = Ui.Input(240, 30);
        _search.PlaceholderText = "جستجو: نام، شماره، مدل، رسید…";
        _search.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; RefreshGrid(); } };
        _statusFilter = Ui.Combo(140);
        _statusFilter.Items.AddRange(new object[] { "همه وضعیت‌ها", "در حال تعمیر", "آماده تحویل", "تحویل شده" });
        _statusFilter.SelectedIndex = 0;
        _statusFilter.SelectedIndexChanged += (s, e) => RefreshGrid();
        _from = new JalaliPicker { Width = 150 };
        _to = new JalaliPicker { Width = 150 };
        _from.ValueChanged += (s, e) => RefreshGrid();
        _to.ValueChanged += (s, e) => RefreshGrid();

        var frow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, WrapContents = true, RightToLeft = RightToLeft.No };
        frow.Controls.Add(_search);
        frow.Controls.Add(Cap("وضعیت:"));
        frow.Controls.Add(_statusFilter);
        frow.Controls.Add(Cap("از (شمسی):"));
        frow.Controls.Add(_from);
        frow.Controls.Add(Cap("تا:"));
        frow.Controls.Add(_to);
        frow.Controls.Add(Small("اعمال", Theme.Primary, (s, e) => RefreshGrid()));
        frow.Controls.Add(Small("🗑 حذف ردیف", Theme.Danger, (s, e) => DeleteSelected()));
        frow.Controls.Add(Small("نمایش همه", Theme.TextMuted, (s, e) => { _search.Text = ""; _statusFilter.SelectedIndex = 0; _from.Value = ""; _to.Value = ""; RefreshGrid(); }, true));
        filterCard.Controls.Add(frow);

        var gridCard = new CardPanel { Dock = DockStyle.Fill, Padding = new Padding(2) };
        _grid = Ui.MakeGrid();
        _grid.Columns.Add(Ui.Col("رسید", nameof(RepairRecord.ReceiptNo), 55));
        _grid.Columns.Add(Ui.Col("تاریخ", nameof(RepairRecord.RegDate), 80));
        _grid.Columns.Add(Ui.Col("نام مشتری", nameof(RepairRecord.CustomerName), 120));
        _grid.Columns.Add(Ui.Col("تماس", nameof(RepairRecord.CustomerPhone), 95));
        _grid.Columns.Add(Ui.Col("نوع", nameof(RepairRecord.DeviceType), 70));
        _grid.Columns.Add(Ui.Col("برند", nameof(RepairRecord.Brand), 70));
        _grid.Columns.Add(Ui.Col("مدل", nameof(RepairRecord.DeviceModel), 80));
        _grid.Columns.Add(Ui.Col("معایب", nameof(RepairRecord.Faults), 160));
        _grid.Columns.Add(Ui.Col("پیش‌بینی", nameof(RepairRecord.EstCost), 85, true));
        _grid.Columns.Add(Ui.Col("نهایی", nameof(RepairRecord.FinalCost), 85, true));
        _grid.Columns.Add(Ui.Col("وضعیت", nameof(RepairRecord.StatusText), 85));
        _grid.CellDoubleClick += (s, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not RepairRecord rr) return;
            var f = new RecordForm(rr.Id) { Owner = FindForm() };
            if (f.ShowDialog() == DialogResult.OK) RefreshGrid();
        };
        _grid.CellFormatting += (s, e) =>
        {
            if (e.RowIndex < 0 || _grid.Rows[e.RowIndex].DataBoundItem is not RepairRecord r) return;
            var name = _grid.Columns[e.ColumnIndex].Name;
            switch (name)
            {
                case "پیش‌بینی": e.Value = Ui.Money(r.EstCost); e.FormattingApplied = true; break;
                case "نهایی": e.Value = r.HasFinalCost ? Ui.Money(r.FinalCost) : "—"; e.FormattingApplied = true; break;
                case "وضعیت":
                    e.CellStyle.ForeColor = r.Status switch
                    {
                        RepairStatus.Delivered => Theme.Success,
                        RepairStatus.Ready => Theme.Warning,
                        _ => Theme.Danger
                    };
                    e.CellStyle.Font = Ui.Font(9.5f, FontStyle.Bold);
                    break;
            }
        };
        gridCard.Controls.Add(_grid);

        _summary = new Label();
        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 34, BackColor = Theme.Surface };
        _summary.Dock = DockStyle.Fill; _summary.Font = Ui.Font(); _summary.ForeColor = Theme.Text; _summary.TextAlign = ContentAlignment.MiddleLeft; _summary.Padding = new Padding(8, 0, 8, 0);
        bottom.Controls.Add(_summary);

        // ترتیب dock: اول fill، بعد top/bottom
        Controls.Add(gridCard);
        Controls.Add(filterCard);
        Controls.Add(bottom);
        bottom.BringToFront();
        filterCard.BringToFront();
        gridCard.BringToFront();
        Ui.ApplyRtl(this);
    }

    private static Label Cap(string t) => new()
    { Text = t, AutoSize = true, Font = Ui.Font(), ForeColor = Theme.TextMuted, Margin = new Padding(10, 8, 4, 0) };

    private RoundedButton Small(string text, Color fill, EventHandler onClick, bool ghost = false)
    {
        var b = new RoundedButton { Text = text, Fill = fill, Ghost = ghost, Width = 104, Height = 32, Radius = 9, Margin = new Padding(8, 4, 4, 0) };
        b.Click += onClick;
        return b;
    }

    public void RefreshGrid()
    {
        int status = _statusFilter.SelectedIndex - 1;
        string from = Jalali.IsValid(_from.Value) ? _from.Value.Trim() : "";
        string to = Jalali.IsValid(_to.Value) ? _to.Value.Trim() : "";
        try
        {
            _current = Db.Query(_search.Text.Trim(), status, from, to);
            _grid.DataSource = null;
            _grid.DataSource = _current;
            long se = _current.Sum(x => x.EstCost), sf = _current.Sum(x => x.FinalCost);
            _summary.Text = $"{Jalali.ToPersianDigits(_current.Count.ToString())} رکورد   |   جمع پیش‌بینی: {Ui.Money(se)}   |   جمع نهایی: {Ui.Money(sf)}";
        }
        catch (Exception ex) { Ui.Warn("خطا در بارگذاری داده‌ها:\n" + ex.Message); }
    }

    private void DeleteSelected()
    {
        if (_grid.CurrentRow?.DataBoundItem is not RepairRecord r) { Ui.Info("لطفاً یک ردیف را انتخاب کنید."); return; }
        if (Ui.Ask($"آیا از حذف رسید شماره {r.ReceiptNo} ({r.CustomerName}) مطمئن هستید؟\nاین عمل قابل بازگشت نیست.", "حذف رکورد") == DialogResult.Yes)
        {
            Db.Delete(r.Id);
            RefreshGrid();
        }
    }
}
