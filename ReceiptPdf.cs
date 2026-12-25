using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace IntelRayanehServices;

/// <summary>خروجی PDF رسید (بر پایه تصویر رندرشده برای نمایش دقیق فارسی).</summary>
public static class ReceiptPdf
{
    public static void Export(RepairRecord rec, AppSettings s, IReadOnlyList<Term> terms,
        ReceiptSize size, string path)
    {
        using var bmp = ReceiptImage.RenderSheet(rec, s, terms, size);
        using var ms = new MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        ms.Position = 0;

        var doc = Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Size(size == ReceiptSize.A5 ? PageSizes.A5 : PageSizes.A4);
                page.Margin(0);
                page.Content().Image(ms).FitArea();
            });
        });
        doc.GeneratePdf(path);
    }
}
