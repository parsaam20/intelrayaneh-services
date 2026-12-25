using Microsoft.Data.Sqlite;

namespace IntelRayanehServices;

/// <summary>دسترسی به پایگاه داده SQLite.</summary>
public static class Db
{
    public static string DataDir { get; } = ResolveDataDir();

    private static string ResolveDataDir()
    {
        var env = Environment.GetEnvironmentVariable("INTELRAYANEH_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(env)) return env;
        // حالت portable: اگر پوشه data کنار فایل اجرایی باشد، همان استفاده می‌شود
        try
        {
            var exeDir = AppContext.BaseDirectory;
            var portable = Path.Combine(exeDir, "data");
            if (Directory.Exists(portable)) return portable;
        }
        catch { }
        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "intelrayaneh-services");
    }

    public static string DbPath { get; } = Path.Combine(DataDir, "intelrayaneh.db");

    private static string ConnStr => $"Data Source={DbPath}";

    public static string AppDir { get; } = DataDir;

    public static SqliteConnection Open()
    {
        Directory.CreateDirectory(DataDir);
        var con = new SqliteConnection(ConnStr);
        con.Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = "PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL;";
        cmd.ExecuteNonQuery();
        return con;
    }

    public static void Init()
    {
        Directory.CreateDirectory(DataDir);
        using var con = Open();
        using var cmd = con.CreateCommand();
        cmd.CommandText = @"
CREATE TABLE IF NOT EXISTS repair (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    receipt_no INTEGER UNIQUE NOT NULL,
    reg_date TEXT NOT NULL,
    customer_name TEXT NOT NULL,
    customer_phone TEXT,
    faults TEXT,
    recipient TEXT,
    est_cost INTEGER DEFAULT 0,
    final_cost INTEGER DEFAULT 0,
    engineer TEXT,
    device_model TEXT,
    device_type TEXT,
    brand TEXT,
    accessories TEXT,
    device_code TEXT,
    serial TEXT,
    delivery_date TEXT,
    status INTEGER DEFAULT 0,
    notes TEXT,
    created_at TEXT,
    updated_at TEXT
);
CREATE TABLE IF NOT EXISTS settings (
    id INTEGER PRIMARY KEY CHECK (id=1),
    store_name TEXT, ad_text TEXT, phone1 TEXT, phone2 TEXT, phone3 TEXT, address TEXT,
    first_receipt_no INTEGER, validity_days INTEGER, call_cost_threshold INTEGER,
    receipt_footer TEXT, logo_path TEXT, follow_up_note TEXT, password_hash TEXT
);
CREATE TABLE IF NOT EXISTS list_item (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    kind TEXT NOT NULL,      -- engineer | brand | devicetype
    name TEXT NOT NULL,
    active INTEGER DEFAULT 1,
    sort INTEGER DEFAULT 0
);
CREATE TABLE IF NOT EXISTS term (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    text TEXT NOT NULL,
    sort INTEGER DEFAULT 0
);
CREATE INDEX IF NOT EXISTS idx_repair_status ON repair(status);
CREATE INDEX IF NOT EXISTS idx_repair_regdate ON repair(reg_date);
CREATE INDEX IF NOT EXISTS idx_repair_customer ON repair(customer_name);
CREATE INDEX IF NOT EXISTS idx_repair_phone ON repair(customer_phone);
CREATE INDEX IF NOT EXISTS idx_listitem_kind ON list_item(kind);
";
        cmd.ExecuteNonQuery();
        // مهاجرت: افزودن ستون رمز به دیتابیس‌های قدیمی
        try
        {
            using var chk = con.CreateCommand();
            chk.CommandText = "SELECT COUNT(*) FROM pragma_table_info('settings') WHERE name='password_hash'";
            if (Convert.ToInt64(chk.ExecuteScalar()) == 0)
            {
                using var alt = con.CreateCommand();
                alt.CommandText = "ALTER TABLE settings ADD COLUMN password_hash TEXT";
                alt.ExecuteNonQuery();
            }
        }
        catch { }
        SeedIfEmpty(con);
    }

    private static void SeedIfEmpty(SqliteConnection con)
    {
        using var c = con.CreateCommand();
        c.CommandText = "SELECT COUNT(*) FROM settings";
        long n = (long)c.ExecuteScalar();
        if (n == 0)
        {            var s = new AppSettings();
            c.CommandText = @"INSERT INTO settings (id,store_name,ad_text,phone1,phone2,phone3,address,
                first_receipt_no,validity_days,call_cost_threshold,receipt_footer,logo_path,follow_up_note,password_hash)
                VALUES (1,@sn,@ad,@p1,@p2,@p3,@addr,@frn,@vd,@cct,@rf,@lp,@fun,@ph)";
            c.Parameters.AddWithValue("@sn", s.StoreName);
            c.Parameters.AddWithValue("@ad", s.AdText);
            c.Parameters.AddWithValue("@p1", s.Phone1);
            c.Parameters.AddWithValue("@p2", s.Phone2);
            c.Parameters.AddWithValue("@p3", s.Phone3);
            c.Parameters.AddWithValue("@addr", s.Address);
            c.Parameters.AddWithValue("@frn", s.FirstReceiptNo);
            c.Parameters.AddWithValue("@vd", s.ValidityDays);
            c.Parameters.AddWithValue("@cct", s.CallCostThreshold);
            c.Parameters.AddWithValue("@rf", s.ReceiptFooter);
            c.Parameters.AddWithValue("@lp", s.LogoPath);
            c.Parameters.AddWithValue("@fun", s.FollowUpNote);
            c.Parameters.AddWithValue("@ph", HashPassword("intel"));
            c.ExecuteNonQuery();
        }

        c.CommandText = "SELECT COUNT(*) FROM term";
        if ((long)c.ExecuteScalar() == 0)
        {
            string[] defaults =
            {
                "تعمیرگاه در قبال آب‌خوردگی، ضربه و شکستگی و دستگاهی که قبلاً تعمیر شده است مسئول نمی‌باشد.",
                "دستگاه شما به آورنده این برگه تحویل داده خواهد شد. در حفظ و نگهداری این برگه کوشا باشید.",
                "با توجه به ارتقای نرم‌افزاری دستگاه، کلیه اطلاعات شخصی شما پاک و غیرقابل‌بازیافت خواهند بود.",
                "تعمیرگاه در مقابل عیوبی که مشتری عنوان می‌کند پاسخگو بوده و تعهدی در برابر سایر عیوب ندارد.",
                "تعمیرگاه هیچ توضیحی در برابر قطعات تعویض‌شده نمی‌دهد. قطعات تعویضی تحویل داده نخواهد شد.",
                "تحویل دستگاه در پذیرش به منزله ارائه خدمات گارانتی نمی‌باشد.",
                "تحویل دستگاه جهت تعمیر به منزله قبول شرایط بالا می‌باشد.",
                "شرایط فوق و خاموشی دستگاه را حین تعمیر می‌پذیرم.",
                "*** هزینه نهایی، بعد از اتمام تعمیر دستگاه مشخص خواهد شد ***",
            };
            for (int i = 0; i < defaults.Length; i++)
            {
                c.CommandText = "INSERT INTO term (text, sort) VALUES (@t, @s)";
                c.Parameters.Clear();
                c.Parameters.AddWithValue("@t", defaults[i]);
                c.Parameters.AddWithValue("@s", i + 1);
                c.ExecuteNonQuery();
            }
        }

        // مهاجرت نام پیش‌فرض قدیمی به برند جدید (فقط اگر کاربر تغییرش نداده باشد)
        c.CommandText = "UPDATE settings SET store_name = 'خدمات و تعمیرات اینتل رایانه' WHERE store_name = 'فروشگاه و تعمیرگاه'";
        c.ExecuteNonQuery();
    }

    // ---------- تنظیمات ----------
    public static AppSettings GetSettings()
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "SELECT * FROM settings WHERE id=1";
        using var r = c.ExecuteReader();
        if (!r.Read()) return new AppSettings();
        return new AppSettings
        {
            StoreName = Str(r, "store_name"),
            AdText = Str(r, "ad_text"),
            Phone1 = Str(r, "phone1"),
            Phone2 = Str(r, "phone2"),
            Phone3 = Str(r, "phone3"),
            Address = Str(r, "address"),
            FirstReceiptNo = Int(r, "first_receipt_no"),
            ValidityDays = Int(r, "validity_days"),
            CallCostThreshold = Long(r, "call_cost_threshold"),
            ReceiptFooter = Str(r, "receipt_footer"),
            LogoPath = Str(r, "logo_path"),
            FollowUpNote = Str(r, "follow_up_note"),
            PasswordHash = Str(r, "password_hash"),
        };
    }

    public static void SaveSettings(AppSettings s)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = @"UPDATE settings SET store_name=@sn, ad_text=@ad, phone1=@p1, phone2=@p2, phone3=@p3,
            address=@addr, first_receipt_no=@frn, validity_days=@vd, call_cost_threshold=@cct,
            receipt_footer=@rf, logo_path=@lp, follow_up_note=@fun, password_hash=@ph WHERE id=1";
        c.Parameters.AddWithValue("@sn", s.StoreName);
        c.Parameters.AddWithValue("@ad", s.AdText);
        c.Parameters.AddWithValue("@p1", s.Phone1);
        c.Parameters.AddWithValue("@p2", s.Phone2);
        c.Parameters.AddWithValue("@p3", s.Phone3);
        c.Parameters.AddWithValue("@addr", s.Address);
        c.Parameters.AddWithValue("@frn", s.FirstReceiptNo);
        c.Parameters.AddWithValue("@vd", s.ValidityDays);
        c.Parameters.AddWithValue("@cct", s.CallCostThreshold);
        c.Parameters.AddWithValue("@rf", s.ReceiptFooter);
        c.Parameters.AddWithValue("@lp", s.LogoPath);
        c.Parameters.AddWithValue("@fun", s.FollowUpNote);
        c.Parameters.AddWithValue("@ph", s.PasswordHash ?? "");
        c.ExecuteNonQuery();
    }

    // ---------- رمز ورود ----------
    public static string HashPassword(string pwd)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        var bytes = sha.ComputeHash(System.Text.Encoding.UTF8.GetBytes("irs::" + (pwd ?? "")));
        return Convert.ToHexString(bytes);
    }

    public static bool VerifyPassword(string pwd)
    {
        var s = GetSettings();
        string stored = string.IsNullOrEmpty(s.PasswordHash) ? HashPassword("intel") : s.PasswordHash;
        return string.Equals(stored, HashPassword(pwd), StringComparison.OrdinalIgnoreCase);
    }

    public static void ChangePassword(string newPwd)
    {
        var s = GetSettings();
        s.PasswordHash = HashPassword(newPwd);
        SaveSettings(s);
    }

    // ---------- شماره بعدی رسید ----------
    public static int NextReceiptNo()
    {
        var s = GetSettings();
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "SELECT MAX(receipt_no) FROM repair";
        var o = c.ExecuteScalar();
        int max = o == null || o is DBNull ? 0 : Convert.ToInt32(o);
        return Math.Max(max + 1, s.FirstReceiptNo);
    }

    // ---------- فهرست‌ها ----------
    public static List<ListItem> GetListItems(string kind)
    {
        var list = new List<ListItem>();
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "SELECT id,name,active,sort FROM list_item WHERE kind=@k ORDER BY sort, id";
        c.Parameters.AddWithValue("@k", kind);
        using var r = c.ExecuteReader();
        while (r.Read())
            list.Add(new ListItem { Id = Long(r, "id"), Name = Str(r, "name"), Active = Int(r, "active") != 0, Sort = Int(r, "sort") });
        return list;
    }

    public static List<string> GetActiveNames(string kind)
        => GetListItems(kind).Where(x => x.Active).Select(x => x.Name).ToList();

    public static void AddListItem(string kind, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return;
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "INSERT INTO list_item (kind,name,active,sort) VALUES (@k,@n,1,(SELECT IFNULL(MAX(sort),0)+1 FROM list_item WHERE kind=@k))";
        c.Parameters.AddWithValue("@k", kind);
        c.Parameters.AddWithValue("@n", name.Trim());
        c.ExecuteNonQuery();
    }

    public static void UpdateListItem(long id, string name, bool active)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "UPDATE list_item SET name=@n, active=@a WHERE id=@id";
        c.Parameters.AddWithValue("@n", name.Trim());
        c.Parameters.AddWithValue("@a", active ? 1 : 0);
        c.Parameters.AddWithValue("@id", id);
        c.ExecuteNonQuery();
    }

    public static void DeleteListItem(long id)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "DELETE FROM list_item WHERE id=@id";
        c.Parameters.AddWithValue("@id", id);
        c.ExecuteNonQuery();
    }

    // ---------- شرایط و تعهدات ----------
    public static List<Term> GetTerms()
    {
        var list = new List<Term>();
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "SELECT id,text,sort FROM term ORDER BY sort, id";
        using var r = c.ExecuteReader();
        while (r.Read())
            list.Add(new Term { Id = Long(r, "id"), Text = Str(r, "text"), Sort = Int(r, "sort") });
        return list;
    }

    public static void AddTerm(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "INSERT INTO term (text, sort) VALUES (@t, (SELECT IFNULL(MAX(sort),0)+1 FROM term))";
        c.Parameters.AddWithValue("@t", text.Trim());
        c.ExecuteNonQuery();
    }

    public static void UpdateTerm(long id, string text)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "UPDATE term SET text=@t WHERE id=@id";
        c.Parameters.AddWithValue("@t", text.Trim());
        c.Parameters.AddWithValue("@id", id);
        c.ExecuteNonQuery();
    }

    public static void DeleteTerm(long id)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "DELETE FROM term WHERE id=@id";
        c.Parameters.AddWithValue("@id", id);
        c.ExecuteNonQuery();
    }

    // ---------- رکوردها ----------
    public static long Insert(RepairRecord rec)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = @"INSERT INTO repair (receipt_no,reg_date,customer_name,customer_phone,faults,recipient,
            est_cost,final_cost,engineer,device_model,device_type,brand,accessories,device_code,serial,
            delivery_date,status,notes,created_at,updated_at)
            VALUES (@rn,@rd,@cn,@cp,@f,@rc,@ec,@fc,@en,@dm,@dt,@br,@ac,@dc,@se,@dd,@st,@no,@ca,@ua);
            SELECT last_insert_rowid();";
        Map(c, rec);
        return (long)c.ExecuteScalar();
    }

    public static void Update(RepairRecord rec)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = @"UPDATE repair SET receipt_no=@rn,reg_date=@rd,customer_name=@cn,customer_phone=@cp,
            faults=@f,recipient=@rc,est_cost=@ec,final_cost=@fc,engineer=@en,device_model=@dm,device_type=@dt,
            brand=@br,accessories=@ac,device_code=@dc,serial=@se,delivery_date=@dd,status=@st,notes=@no,updated_at=@ua
            WHERE id=@id";
        c.Parameters.AddWithValue("@id", rec.Id);
        Map(c, rec);
        c.ExecuteNonQuery();
    }

    private static void Map(SqliteCommand c, RepairRecord r)
    {
        var now = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        c.Parameters.AddWithValue("@rn", r.ReceiptNo);
        c.Parameters.AddWithValue("@rd", r.RegDate);
        c.Parameters.AddWithValue("@cn", r.CustomerName);
        c.Parameters.AddWithValue("@cp", r.CustomerPhone);
        c.Parameters.AddWithValue("@f", r.Faults);
        c.Parameters.AddWithValue("@rc", r.Recipient);
        c.Parameters.AddWithValue("@ec", r.EstCost);
        c.Parameters.AddWithValue("@fc", r.FinalCost);
        c.Parameters.AddWithValue("@en", r.Engineer);
        c.Parameters.AddWithValue("@dm", r.DeviceModel);
        c.Parameters.AddWithValue("@dt", r.DeviceType);
        c.Parameters.AddWithValue("@br", r.Brand);
        c.Parameters.AddWithValue("@ac", r.Accessories);
        c.Parameters.AddWithValue("@dc", r.DeviceCode);
        c.Parameters.AddWithValue("@se", r.Serial);
        c.Parameters.AddWithValue("@dd", r.DeliveryDate);
        c.Parameters.AddWithValue("@st", (int)r.Status);
        c.Parameters.AddWithValue("@no", r.Notes);
        c.Parameters.AddWithValue("@ca", string.IsNullOrEmpty(r.CreatedAt) ? now : r.CreatedAt);
        c.Parameters.AddWithValue("@ua", now);
    }

    public static void Delete(long id)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "DELETE FROM repair WHERE id=@id";
        c.Parameters.AddWithValue("@id", id);
        c.ExecuteNonQuery();
    }

    public static RepairRecord? GetById(long id)
    {
        using var con = Open();
        using var c = con.CreateCommand();
        c.CommandText = "SELECT * FROM repair WHERE id=@id";
        c.Parameters.AddWithValue("@id", id);
        using var r = c.ExecuteReader();
        return r.Read() ? Read(r) : null;
    }

    public static List<RepairRecord> Query(string keyword = "", int status = -1, string from = "", string to = "")
    {
        var list = new List<RepairRecord>();
        using var con = Open();
        using var c = con.CreateCommand();
        var sb = new System.Text.StringBuilder("SELECT * FROM repair WHERE 1=1");
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            sb.Append(" AND (customer_name LIKE @kw OR customer_phone LIKE @kw OR device_model LIKE @kw OR brand LIKE @kw OR faults LIKE @kw OR CAST(receipt_no AS TEXT) LIKE @kw OR device_code LIKE @kw)");
            c.Parameters.AddWithValue("@kw", "%" + keyword.Trim() + "%");
        }
        if (status >= 0) { sb.Append(" AND status=@st"); c.Parameters.AddWithValue("@st", status); }
        if (!string.IsNullOrEmpty(from)) { sb.Append(" AND reg_date>=@from"); c.Parameters.AddWithValue("@from", from); }
        if (!string.IsNullOrEmpty(to)) { sb.Append(" AND reg_date<=@to"); c.Parameters.AddWithValue("@to", to); }
        sb.Append(" ORDER BY receipt_no DESC");
        c.CommandText = sb.ToString();
        using var r = c.ExecuteReader();
        while (r.Read()) list.Add(Read(r));
        return list;
    }

    public static List<RepairRecord> GetAll() => Query();

    private static RepairRecord Read(SqliteDataReader r) => new()
    {
        Id = Long(r, "id"),
        ReceiptNo = Int(r, "receipt_no"),
        RegDate = Str(r, "reg_date"),
        CustomerName = Str(r, "customer_name"),
        CustomerPhone = Str(r, "customer_phone"),
        Faults = Str(r, "faults"),
        Recipient = Str(r, "recipient"),
        EstCost = Long(r, "est_cost"),
        FinalCost = Long(r, "final_cost"),
        Engineer = Str(r, "engineer"),
        DeviceModel = Str(r, "device_model"),
        DeviceType = Str(r, "device_type"),
        Brand = Str(r, "brand"),
        Accessories = Str(r, "accessories"),
        DeviceCode = Str(r, "device_code"),
        Serial = Str(r, "serial"),
        DeliveryDate = Str(r, "delivery_date"),
        Status = (RepairStatus)Int(r, "status"),
        Notes = Str(r, "notes"),
        CreatedAt = Str(r, "created_at"),
        UpdatedAt = Str(r, "updated_at"),
    };

    // ---------- پشتیبان‌گیری ----------
    public static void BackupTo(string destFile)
    {
        // مطمئن شو WAL روی دیسک نوشته شود
        using (var con = Open())
        using (var c = con.CreateCommand()) { c.CommandText = "PRAGMA wal_checkpoint(TRUNCATE);"; c.ExecuteNonQuery(); }
        File.Copy(DbPath, destFile, true);
    }

    public static void RestoreFrom(string srcFile)
    {
        using (var con = Open()) { }
        // حذف WAL/shm قدیمی
        foreach (var ext in new[] { "-wal", "-shm" })
        {
            var p = DbPath + ext;
            if (File.Exists(p)) SafeDelete(p);
        }
        File.Copy(srcFile, DbPath, true);
    }

    private static void SafeDelete(string p)
    {
        try { File.Delete(p); } catch { /* best effort */ }
    }

    // ---------- کمک ----------
    private static string Str(SqliteDataReader r, string name)
    {
        var o = r[name];
        return o == null || o is DBNull ? "" : o.ToString()!;
    }
    private static int Int(SqliteDataReader r, string name)
    {
        var o = r[name];
        return o == null || o is DBNull ? 0 : Convert.ToInt32(o);
    }
    private static long Long(SqliteDataReader r, string name)
    {
        var o = r[name];
        return o == null || o is DBNull ? 0 : Convert.ToInt64(o);
    }
}
