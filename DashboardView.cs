using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>داشبورد: کارت‌های آماری، نمودار ۶ ماه، پرتکرارترین نوع دستگاه، آخرین سوابق.</summary>
public class DashboardView : UserControl
{
    public event Action? OpenRecords;
    private readonly List<KpiCard> _kpis = new();
    private readonly BarChart _bar = new();
    private readonly HBarList _hbar = new();
    private DataGridView _recent = null!;
    private readonly TableLayoutPanel _root = new();

    public DashboardView()
    {
        BackColor = Theme.Background;
        BuildUi();
        Load += (_, _) => RefreshData();
    }

    private void BuildUi()
    {
        _root.Dock = DockStyle.Fill;
        _root.ColumnCount = 1;
        _root.BackColor = Theme.Background;
        _root.Padding = new Padding(4);
        _root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 120)); // KPI row
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));   // charts
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));   // recent

        // ---------- کارت‌ها ----------
        var kpiRow = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 1 };
        for (int i = 0; i < 5; i++) kpiRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
        var k1 = new KpiCard { Title = "کل سوابق", Glyph = "\uE9D2", IconColor = Theme.Primary };
        var k2 = new KpiCard { Title = "در حال تعمیر", Glyph = "\uE9F9", IconColor = Theme.Danger };
        var k5 = new KpiCard { Title = "آماده تحویل", Glyph = "\uE7B5", IconColor = Theme.Warning };
        var k3 = new KpiCard { Title = "تحویل شده", Glyph = "\uE73E", IconColor = Theme.Success };
        var k4 = new KpiCard { Title = "جمع هزینه نهایی", Glyph = "\uE8B1", IconColor = Theme.Accent };
        _kpis.AddRange(new[] { k1, k2, k5, k3, k4 });
        kpiRow.Controls.Add(k1, 0, 0); kpiRow.Controls.Add(k2, 1, 0); kpiRow.Controls.Add(k5, 2, 0);
        kpiRow.Controls.Add(k3, 3, 0); kpiRow.Controls.Add(k4, 4, 0);
        foreach (var k in _kpis) { k.Margin = new Padding(6); }

        // ---------- نمودارها ----------
        var charts = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        charts.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        _bar.Margin = new Padding(6);
        _hbar.Margin = new Padding(6);
        charts.Controls.Add(_bar, 0, 0);
        charts.Controls.Add(_hbar, 1, 0);

        // ---------- آخرین سوابق ----------
        var recentCard = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(6), Title = "آخرین سوابق", Padding = new Padding(14, 44, 14, 14) };
        _recent = Ui.MakeGrid();
        _recent.Dock = DockStyle.Fill;
        _recent.Columns.Add(Ui.Col("رسید", nameof(RepairRecord.ReceiptNo), 55));
        _recent.Columns.Add(Ui.Col("تاریخ", nameof(RepairRecord.RegDate), 80));
        _recent.Columns.Add(Ui.Col("نام مشتری", nameof(RepairRecord.CustomerName), 130));
        _recent.Columns.Add(Ui.Col("نوع", nameof(RepairRecord.DeviceType), 80));
        _recent.Columns.Add(Ui.Col("مدل", nameof(RepairRecord.DeviceModel), 90));
        _recent.Columns.Add(Ui.Col("وضعیت", nameof(RepairRecord.StatusText), 90));
        recentCard.Controls.Add(_recent);

        _root.Controls.Add(kpiRow, 0, 0);
        _root.Controls.Add(charts, 0, 1);
        _root.Controls.Add(recentCard, 0, 2);

        Controls.Add(_root);
        Ui.ApplyRtl(this);
    }

    public void RefreshData()
    {
        var all = Db.GetAll();
        _kpis[0].Value = Jalali.ToPersianDigits(all.Count.ToString());
        _kpis[1].Value = Jalali.ToPersianDigits(all.Count(x => x.Status == RepairStatus.InRepair).ToString());
        _kpis[2].Value = Jalali.ToPersianDigits(all.Count(x => x.Status == RepairStatus.Ready).ToString());
        _kpis[3].Value = Jalali.ToPersianDigits(all.Count(x => x.Status == RepairStatus.Delivered).ToString());
        _kpis[4].Value = Ui.Money(all.Sum(x => x.FinalCost));
        foreach (var k in _kpis) k.Invalidate();

        // نمودار ۶ ماه اخیر (شمسی)
        var now = Jalali.ToJalaliParts(DateTime.Today);
        var months = new List<(string, int, Color)>();
        for (int back = 5; back >= 0; back--)
        {
            int m = now.m - back; int y = now.y;
            while (m <= 0) { m += 12; y--; }
            string prefix = $"{y:D4}/{m:D2}";
            int cnt = all.Count(x => x.RegDate.StartsWith(prefix));
            months.Add((Jalali.MonthNames[m - 1], cnt, Theme.Primary));
        }
        _bar.Data = months;
        _bar.Invalidate();

        // پرتکرارترین نوع دستگاه
        var groups = all.GroupBy(x => string.IsNullOrWhiteSpace(x.DeviceType) ? "نامشخص" : x.DeviceType)
                        .OrderByDescending(g => g.Count()).Take(5).ToList();
        double maxc = groups.Count == 0 ? 1 : groups.Max(g => g.Count());
        var palette = new[] { Theme.Primary, Theme.Accent, Theme.Warning, Theme.Info, Theme.Success };
        _hbar.Data = groups.Select((g, i) => (g.Key, (double)g.Count(), maxc, palette[i % palette.Length])).ToList();
        _hbar.Invalidate();

        // آخرین ۶ رکورد
        _recent.DataSource = null;
        _recent.DataSource = all.OrderByDescending(x => x.ReceiptNo).Take(6).ToList();
    }
}
