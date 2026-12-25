using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>پشتیبان‌گیری و بازیابی پایگاه داده.</summary>
public class BackupForm : Form
{
    private Label _info = null!;

    public BackupForm()
    {
        Text = "پشتیبان‌گیری و بازیابی";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(520, 300);
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => RefreshInfo();
    }

    private void BuildUi()
    {
        int y = 20;
        Controls.Add(Ui.Lbl("مسیر پایگاه داده:", 20, y, 130, 24));
        var pathBox = new TextBox { Location = new Point(150, y), Width = 350, Font = Ui.Font(), ReadOnly = true, Text = Db.DbPath };
        Controls.Add(pathBox);
        y += 44;

        _info = Ui.Lbl("", 20, y, 480, 44);
        Controls.Add(_info);
        y += 54;

        var btnBackup = new RoundedButton { Text = "ساخت فایل پشتیبان (.db)", Location = new Point(20, y), Size = new Size(230, 42), Radius = 10, Fill = Theme.Success };
        btnBackup.Click += (s, e) => DoBackup();
        var btnRestore = new RoundedButton { Text = "بازیابی از فایل پشتیبان", Location = new Point(270, y), Size = new Size(230, 42), Radius = 10, Fill = Theme.Warning };
        btnRestore.Click += (s, e) => DoRestore();
        Controls.AddRange(new Control[] { btnBackup, btnRestore });
        y += 56;

        var btnClose = new RoundedButton { Text = "بستن", Location = new Point(20, y), Size = new Size(120, 34), Radius = 9, Ghost = true, Fill = Theme.Primary };
        btnClose.Click += (s, e) => { DialogResult = DialogResult.OK; Close(); };
        Controls.Add(btnClose);

        Ui.ApplyRtl(this);
    }

    private void RefreshInfo()
    {
        int count = Db.GetAll().Count;
        string size = "—";
        if (File.Exists(Db.DbPath))
        {
            var fi = new FileInfo(Db.DbPath);
            size = $"{fi.Length / 1024.0:F0} کیلوبایت • آخرین تغییر: {fi.LastWriteTime:yyyy/MM/dd HH:mm}";
        }
        _info.Text = $"تعداد رکوردها: {Jalali.ToPersianDigits(count.ToString())}\nحجم فایل: {size}";
    }

    private void DoBackup()
    {
        string defName = $"intelrayaneh-backup-{DateTime.Now:yyyyMMdd-HHmmss}.db";
        using var dlg = new SaveFileDialog { Filter = "پایگاه داده|*.db", FileName = defName, Title = "ذخیره فایل پشتیبان" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            Db.BackupTo(dlg.FileName);
            Ui.Info("فایل پشتیبان با موفقیت ساخته شد:\n" + dlg.FileName);
        }
        catch (Exception ex) { Ui.Warn("خطا در پشتیبان‌گیری:\n" + ex.Message); }
    }

    private void DoRestore()
    {
        if (Ui.Ask("با بازیابی، تمام اطلاعات فعلی جایگزین فایل پشتیبان می‌شود.\nآیا ادامه می‌دهید؟", "بازیابی") != DialogResult.Yes) return;
        using var dlg = new OpenFileDialog { Filter = "پایگاه داده|*.db", Title = "انتخاب فایل پشتیبان" };
        if (dlg.ShowDialog() != DialogResult.OK) return;
        try
        {
            // یک پشتیبان خودکار قبل از بازیابی
            Db.BackupTo(Path.Combine(Db.AppDir, "auto-before-restore.db"));
            Db.RestoreFrom(dlg.FileName);
            Ui.Info("بازیابی انجام شد. برای اعمال، برنامه را یک‌بار ببندید و دوباره باز کنید.");
        }
        catch (Exception ex) { Ui.Warn("خطا در بازیابی:\n" + ex.Message); }
    }
}
