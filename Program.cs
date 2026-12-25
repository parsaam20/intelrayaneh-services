using System.Windows.Forms;

namespace IntelRayanehServices;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (s, e) =>
        {
            // از نمایش دیالوگ خام .NET جلوگیری می‌کنیم
            try { Ui.Warn("خطای غیرمنتظره‌ای رخ داد و نادیده گرفته شد:\n" + e.Exception.Message); }
            catch { }
        };
        AppDomain.CurrentDomain.UnhandledException += (s, e) => { /* ثبت خاموش */ };
        try
        {
            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        }
        catch { /* net8: available, but guard anyway */ }

        try { Fonts.Init(); } catch { }

        try
        {
            Db.Init();
        }
        catch (Exception ex)
        {
            MessageBox.Show("خطا در آماده‌سازی پایگاه داده:\n" + ex.Message, "intelrayaneh services",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (var login = new LoginForm())
        {
            if (login.ShowDialog() != DialogResult.OK) return;
        }

        Application.Run(new MainForm());
    }
}
