using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IntelRayanehServices;

/// <summary>خروجی گرفتن از گزارش‌ها به اکسل و PDF.</summary>
public static class Export
{
    private static string[] Headers() => new[]
    {
        "شماره رسید", "تاریخ ثبت", "نام مشتری", "شماره تماس", "معایب دستگاه", "تحویل گیرنده",
        "هزینه پیش‌بینی", "هزینه نهایی", "مهندس تعمیرکار", "نوع دستگاه", "برند", "مدل دستگاه",
        "لوازم جانبی", "کد/رمز", "تاریخ تحویل", "وضعیت"
    };

    private static object[] Row(RepairRecord r) => new object[]
    {
        r.ReceiptNo, r.RegDate, r.CustomerName, r.CustomerPhone, r.Faults, r.Recipient,
        r.EstCost, r.FinalCost, r.Engineer, r.DeviceType, r.Brand, r.DeviceModel,
        r.Accessories, r.DeviceCode, r.DeliveryDate, r.StatusText
    };

    public static void ToExcel(List<RepairRecord> records, AppSettings s, string path)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("سوابق تعمیر");
        ws.RightToLeft = true;

        // سربرگ اطلاعات فروشگاه
        ws.Cell(1, 1).Value = s.StoreName;
        ws.Cell(1, 1).Style.Font.Bold = true;
        ws.Cell(1, 1).Style.Font.FontSize = 14;
        ws.Range(1, 1, 1, 5).Merge();

        var headers = Headers();
        int startRow = 3;
        for (int c = 0; c < headers.Length; c++)
        {
            var cell = ws.Cell(startRow, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EBEEF5");
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cell.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        int row = startRow + 1;
        foreach (var r in records)
        {
            var vals = Row(r);
            for (int c = 0; c < vals.Length; c++)
            {
                var cell = ws.Cell(row, c + 1);
                if (vals[c] is long) cell.Value = (long)vals[c];
                else if (vals[c] is int) cell.Value = (int)vals[c];
                else cell.Value = vals[c]?.ToString() ?? "";
                if (c is 6 or 7) cell.Style.NumberFormat.Format = "#,##0";
                cell.Style.Border.OutsideBorder = XLBorderStyleValues.Hair;
            }
            row++;
        }

        // جمع‌ها
        long sumEst = records.Sum(x => x.EstCost);
        long sumFinal = records.Sum(x => x.FinalCost);
        row++;
        ws.Cell(row, 6).Value = "جمع پیش‌بینی:";
        ws.Cell(row, 6).Style.Font.Bold = true;
        ws.Cell(row, 7).Value = sumEst;
        ws.Cell(row, 7).Style.NumberFormat.Format = "#,##0";
        ws.Cell(row + 1, 6).Value = "جمع نهایی:";
        ws.Cell(row + 1, 6).Style.Font.Bold = true;
        ws.Cell(row + 1, 7).Value = sumFinal;
        ws.Cell(row + 1, 7).Style.NumberFormat.Format = "#,##0";

        ws.Columns().AdjustToContents(1, Math.Min(row, 200));
        wb.SaveAs(path);
    }

    public static void ReportToPdf(List<RepairRecord> records, AppSettings s, string path)
    {
        var pages = ReportImage.RenderPages(records, s);
        var doc = Document.Create(container =>
        {
            foreach (var bmp in pages)
            {
                using var ms = new MemoryStream();
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                ms.Position = 0;
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(0);
                    page.Content().Image(ms).FitArea();
                });
                bmp.Dispose();
            }
        });
        doc.GeneratePdf(path);
    }
}
