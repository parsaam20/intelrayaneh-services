using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>پنجرهٔ ورود با رمز عبور (پیش‌فرض: intel).</summary>
public class LoginForm : Form
{
    private readonly TextBox _pwd = new();
    private bool _firstRunHint;

    public LoginForm()
    {
        Text = "ورود به intelrayaneh services";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(420, 300);
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
    }

    private void BuildUi()
    {
        var top = new Panel { Dock = DockStyle.Top, Height = 96, BackColor = Theme.Primary };
        top.Paint += (s, e) =>
        {
            var g = e.Graphics;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            var sf = new StringFormat { Alignment = StringAlignment.Center };
            using var ft = Theme.Title(18f);
            g.DrawString("intelrayaneh services", ft, Brushes.White, new RectangleF(0, 26, top.Width, 30), sf);
            using var fs = Theme.Bold(10f);
            using var sm = new SolidBrush(Color.FromArgb(225, 255, 255, 255));
            g.DrawString("خدمات و تعمیرات اینتل رایانه", fs, sm, new RectangleF(0, 58, top.Width, 22), sf);
        };

        var body = new CardPanel { Dock = DockStyle.Fill, Margin = new Padding(20, 16, 20, 20), Padding = new Padding(18, 46, 18, 18), Title = "رمز ورود" };
        _pwd.Dock = DockStyle.Top;
        _pwd.Height = 34;
        _pwd.UseSystemPasswordChar = true;
        _pwd.Font = Ui.Font(12f);
        _pwd.BorderStyle = BorderStyle.FixedSingle;
        _pwd.BackColor = Color.FromArgb(246, 250, 251);
        _pwd.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryLogin(); } };

        var lblHint = new Label
        {
            Dock = DockStyle.Top, Height = 26, Font = Ui.Font(9f), ForeColor = Theme.TextMuted,
            Text = "رمز پیش‌فرض «intel» است. می‌توانید از بخش تنظیمات آن را تغییر دهید.",
            TextAlign = ContentAlignment.MiddleLeft
        };
        var btn = new RoundedButton { Text = "ورود", Height = 42, Dock = DockStyle.Top, Radius = 10, Fill = Theme.Success };
        btn.Click += (s, e) => TryLogin();
        var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };

        body.Controls.Add(btn);
        body.Controls.Add(spacer);
        body.Controls.Add(lblHint);
        body.Controls.Add(_pwd);

        Controls.Add(body);
        Controls.Add(top);
        Ui.ApplyRtl(this);
        AcceptButton = btn;
        Shown += (s, e) => _pwd.Focus();
    }

    private void TryLogin()
    {
        if (Db.VerifyPassword(_pwd.Text))
        {
            DialogResult = DialogResult.OK;
            Close();
        }
        else
        {
            Ui.Warn("رمز عبور اشتباه است.");
            _pwd.SelectAll();
            _pwd.Focus();
        }
    }
}
