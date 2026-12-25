namespace IntelRayanehServices;

/// <summary>وضعیت دستگاه در چرخه تعمیر.</summary>
public enum RepairStatus
{
    InRepair = 0,   // در حال تعمیر
    Ready = 1,      // آماده تحویل
    Delivered = 2   // تحویل شده
}

/// <summary>یک رکورد تعمیر/سرویس دستگاه.</summary>
public class RepairRecord
{
    public long Id { get; set; }
    public int ReceiptNo { get; set; }
    public string RegDate { get; set; } = "";        // تاریخ ثبت (جلالی yyyy/MM/dd)
    public string CustomerName { get; set; } = "";   // نام مشتری
    public string CustomerPhone { get; set; } = "";  // شماره مشتری
    public string Faults { get; set; } = "";         // معایب دستگاه
    public string Recipient { get; set; } = "";      // تحویل گیرنده (پذیرش‌کننده)
    public long EstCost { get; set; }                // هزینه پیش‌بینی‌شده
    public long FinalCost { get; set; }              // هزینه نهایی (۰ = ثبت نشده)
    public string Engineer { get; set; } = "";       // مهندس تعمیرکار
    public string DeviceModel { get; set; } = "";    // مدل دستگاه
    public string DeviceType { get; set; } = "";     // نوع دستگاه
    public string Brand { get; set; } = "";          // برند دستگاه
    public string Accessories { get; set; } = "";    // لوازم جانبی همراه
    public string DeviceCode { get; set; } = "";     // کد / رمز دستگاه
    public string Serial { get; set; } = "";         // شماره سریال
    public string DeliveryDate { get; set; } = "";   // تاریخ تحویل به مشتری
    public RepairStatus Status { get; set; } = RepairStatus.InRepair;
    public string Notes { get; set; } = "";          // توضیحات
    public string CreatedAt { get; set; } = "";
    public string UpdatedAt { get; set; } = "";

    public bool HasFinalCost => FinalCost > 0;

    /// <summary>درصد خطای پیش‌بینی نسبت به هزینه نهایی.</summary>
    public double EstErrorPct
    {
        get
        {
            if (FinalCost <= 0 || EstCost <= 0) return 0;
            return (double)(FinalCost - EstCost) / EstCost * 100.0;
        }
    }

    public string StatusText => Status switch
    {
        RepairStatus.InRepair => "در حال تعمیر",
        RepairStatus.Ready => "آماده تحویل",
        RepairStatus.Delivered => "تحویل شده",
        _ => ""
    };
}

/// <summary>تنظیمات فروشگاه / تعمیرگاه (یک ردیف).</summary>
public class AppSettings
{
    public string StoreName { get; set; } = "خدمات و تعمیرات اینتل رایانه";
    public string AdText { get; set; } = "";
    public string Phone1 { get; set; } = "";
    public string Phone2 { get; set; } = "";
    public string Phone3 { get; set; } = "";
    public string Address { get; set; } = "";
    public int FirstReceiptNo { get; set; } = 1000;
    public int ValidityDays { get; set; } = 30;
    public long CallCostThreshold { get; set; } = 0;   // سقف هزینه؛ در صورت افزایش تماس با مشتری
    public string ReceiptFooter { get; set; } = "جهت پی‌گیری، ۴۸ ساعت پس از تحویل دستگاه تماس بگیرید";
    public string LogoPath { get; set; } = "";         // مسیر فایل لوگو
    public string FollowUpNote { get; set; } = "سلامتی همه ام آرزوست";
    public string PasswordHash { get; set; } = "";      // هش رمز ورود
}

/// <summary>یک آیتم از فهرست‌های قابل‌ویرایش (مهندس، برند، نوع دستگاه).</summary>
public class ListItem
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public bool Active { get; set; } = true;
    public int Sort { get; set; }
}

/// <summary>یک شرط یا تعهد چاپ‌شده روی رسید.</summary>
public class Term
{
    public long Id { get; set; }
    public string Text { get; set; } = "";
    public int Sort { get; set; }
}
