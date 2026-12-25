using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>تنظیمات فروشگاه، فهرست‌ها و شرایط رسید.</summary>
public class SettingsForm : Form
{
    private TextBox _store = null!, _ad = null!, _p1 = null!, _p2 = null!, _p3 = null!, _addr = null!,
        _firstNo = null!, _validity = null!, _threshold = null!, _footer = null!, _follow = null!, _logo = null!;

    public SettingsForm()
    {
        Text = "تنظیمات";
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Size = new Size(760, 620);
        MinimumSize = new Size(680, 520);
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => LoadSettings();
    }

    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Font = Ui.Font() };

    private void BuildUi()
    {
        _tabs.TabPages.Add(BuildStoreTab());
        _tabs.TabPages.Add(BuildListTab("مهندسین تعمیرکار", "engineer"));
        _tabs.TabPages.Add(BuildListTab("برندهای دستگاه", "brand"));
        _tabs.TabPages.Add(BuildListTab("انواع دستگاه", "devicetype"));
        _tabs.TabPages.Add(BuildTermsTab());
        _tabs.TabPages.Add(BuildSecurityTab());

        var bottom = new Panel { Dock = DockStyle.Bottom, Height = 56, BackColor = Theme.Surface };
        var btnSave = new RoundedButton { Text = "💾  ذخیره تنظیمات", Location = new Point(20, 11), Size = new Size(170, 36), Radius = 10, Fill = Theme.Success };
        btnSave.Click += (s, e) => Save();
        var btnClose = new RoundedButton { Text = "بستن", Location = new Point(200, 11), Size = new Size(110, 36), Radius = 10, Ghost = true, Fill = Theme.Danger };
        btnClose.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        bottom.Controls.AddRange(new Control[] { btnSave, btnClose });

        Controls.Add(_tabs);
        Controls.Add(bottom);
        Ui.ApplyRtl(this);
    }

    private TabPage BuildStoreTab()
    {
        var tp = new TabPage("فروشگاه و رسید") { RightToLeft = RightToLeft.Yes, AutoScroll = true };
        _store = new TextBox(); _ad = new TextBox { Multiline = true, Height = 54 };
        _p1 = new TextBox(); _p2 = new TextBox(); _p3 = new TextBox();
        _addr = new TextBox { Multiline = true, Height = 54 };
        _firstNo = new TextBox(); _validity = new TextBox(); _threshold = new TextBox();
        _footer = new TextBox(); _follow = new TextBox(); _logo = new TextBox();

        var grid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RightToLeft = RightToLeft.Yes,
            BackColor = Color.White,
            Padding = new Padding(16, 12, 16, 12),
            AutoScroll = true
        };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        int row = 0;
        void AddRow(string label, Control box, int h = 28)
        {
            var lbl = new Label { Text = label, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Font = Ui.Font(), ForeColor = Theme.Text, AutoSize = false, Height = h + 12 };
            box.Dock = DockStyle.Top; box.Height = h; box.Font = Ui.Font();
            box.BackColor = Color.FromArgb(246, 250, 251);
            if (box is TextBox tbx) tbx.BorderStyle = BorderStyle.FixedSingle;
            var cell = new Panel { Dock = DockStyle.Fill, Height = h + 14, Padding = new Padding(0, 4, 0, 0) };
            cell.Controls.Add(box);
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, h + 14));
            grid.Controls.Add(lbl, 0, row);
            grid.Controls.Add(cell, 1, row);
            row++;
        }
        AddRow("نام فروشگاه / تعمیرگاه:", _store);
        AddRow("متن تبلیغ / توضیح:", _ad, 54);
        AddRow("شماره تماس ۱:", _p1);
        AddRow("شماره تماس ۲:", _p2);
        AddRow("شماره تماس ۳:", _p3);
        AddRow("نشانی:", _addr, 54);
        AddRow("شماره اولین رسید:", _firstNo);
        AddRow("مدت اعتبار قبض (روز):", _validity);
        AddRow("سقف هزینه (تماس مشتری):", _threshold);
        AddRow("پاورقی رسید:", _footer);
        AddRow("یادداشت پی‌گیری:", _follow);
        AddRow("فایل لوگو:", _logo);

        var btnLogo = new RoundedButton { Text = "انتخاب لوگو…", Width = 120, Height = 28, Radius = 8, Fill = Theme.Primary, Dock = DockStyle.Right };
        btnLogo.Click += (s, e) => PickLogo();
        ((Panel)grid.GetControlFromPosition(1, row - 1))!.Controls.Add(btnLogo);

        tp.Controls.Add(grid);
        return tp;
    }

    private void PickLogo()
    {
        using var dlg = new OpenFileDialog { Filter = "تصویر|*.png;*.jpg;*.jpeg;*.bmp;*.gif" };
        if (dlg.ShowDialog() == DialogResult.OK)
        {
            // کپی در پوشه داده برای اطمینان از دسترسی
            try
            {
                Directory.CreateDirectory(Db.AppDir);
                string dest = Path.Combine(Db.AppDir, "logo" + Path.GetExtension(dlg.FileName));
                File.Copy(dlg.FileName, dest, true);
                _logo.Text = dest;
            }
            catch { _logo.Text = dlg.FileName; }
        }
    }

    private TabPage BuildSecurityTab()
    {
        var tp = new TabPage("امنیت و رمز") { RightToLeft = RightToLeft.Yes, BackColor = Color.White };
        var cur = new TextBox { Location = new Point(20, 40), Width = 300, UseSystemPasswordChar = true, Font = Ui.Font(), BorderStyle = BorderStyle.FixedSingle };
        var nw = new TextBox { Location = new Point(20, 100), Width = 300, UseSystemPasswordChar = true, Font = Ui.Font(), BorderStyle = BorderStyle.FixedSingle };
        var cf = new TextBox { Location = new Point(20, 160), Width = 300, UseSystemPasswordChar = true, Font = Ui.Font(), BorderStyle = BorderStyle.FixedSingle };
        tp.Controls.Add(new Label { Text = "رمز فعلی:", Location = new Point(20, 16), AutoSize = true, Font = Ui.Font(), ForeColor = Theme.Text });
        tp.Controls.Add(new Label { Text = "رمز جدید:", Location = new Point(20, 76), AutoSize = true, Font = Ui.Font(), ForeColor = Theme.Text });
        tp.Controls.Add(new Label { Text = "تکرار رمز جدید:", Location = new Point(20, 136), AutoSize = true, Font = Ui.Font(), ForeColor = Theme.Text });
        tp.Controls.Add(cur); tp.Controls.Add(nw); tp.Controls.Add(cf);

        var btn = new RoundedButton { Text = "ذخیرهٔ رمز جدید", Location = new Point(20, 200), Size = new Size(180, 38), Radius = 10, Fill = Theme.Success };
        btn.Click += (s, e) =>
        {
            if (!Db.VerifyPassword(cur.Text)) { Ui.Warn("رمز فعلی درست نیست."); return; }
            if (string.IsNullOrWhiteSpace(nw.Text)) { Ui.Warn("رمز جدید نمی‌تواند خالی باشد."); return; }
            if (nw.Text != cf.Text) { Ui.Warn("تکرار رمز جدید مطابقت ندارد."); return; }
            Db.ChangePassword(nw.Text);
            cur.Clear(); nw.Clear(); cf.Clear();
            Ui.Info("رمز ورود با موفقیت تغییر کرد.");
        };
        tp.Controls.Add(btn);

        var lbl = new Label { Text = "رمز پیش‌فرض برنامه «intel» است.", Location = new Point(20, 250), AutoSize = true, Font = Ui.Font(9f), ForeColor = Theme.TextMuted };
        tp.Controls.Add(lbl);
        return tp;
    }

    private TabPage BuildListTab(string title, string kind)
    {
        var tp = new TabPage(title);
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            RowHeadersVisible = false,
            AutoGenerateColumns = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            BackgroundColor = Color.White,
            Font = Ui.Font(),
            RightToLeft = RightToLeft.Yes
        };
        grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "نام", DataPropertyName = nameof(ListItem.Name), FillWeight = 70 });
        grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "فعال", DataPropertyName = nameof(ListItem.Active), FillWeight = 20 });
        grid.Tag = kind;

        var panel = new Panel { Dock = DockStyle.Bottom, Height = 50, BackColor = Color.FromArgb(245, 247, 250) };
        var input = new TextBox { Location = new Point(20, 13), Width = 300, Font = Ui.Font() };
        var btnAdd = new Button { Text = "افزودن", Location = new Point(330, 11), Size = new Size(90, 29), Font = Ui.Font(), FlatStyle = FlatStyle.Flat };
        var btnDel = new Button { Text = "حذف انتخاب", Location = new Point(430, 11), Size = new Size(100, 29), Font = Ui.Font(), FlatStyle = FlatStyle.Flat };
        panel.Controls.AddRange(new Control[] { input, btnAdd, btnDel });

        void Reload()
        {
            var items = Db.GetListItems(kind);
            grid.DataSource = null;
            grid.DataSource = items;
        }
        btnAdd.Click += (s, e) =>
        {
            if (string.IsNullOrWhiteSpace(input.Text)) return;
            Db.AddListItem(kind, input.Text);
            input.Clear();
            Reload();
        };
        input.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; btnAdd.PerformClick(); } };
        btnDel.Click += (s, e) =>
        {
            if (grid.CurrentRow?.DataBoundItem is ListItem li)
            {
                if (Ui.Ask($"«{li.Name}» حذف شود؟") == DialogResult.Yes) { Db.DeleteListItem(li.Id); Reload(); }
            }
        };
        grid.CellEndEdit += (s, e) =>
        {
            if (grid.Rows[e.RowIndex].DataBoundItem is ListItem li && e.ColumnIndex == 1)
            {
                grid.EndEdit();
                bool active = Convert.ToBoolean(grid.Rows[e.RowIndex].Cells[1].Value ?? false);
                Db.UpdateListItem(li.Id, li.Name, active);
            }
        };

        tp.Controls.Add(grid);
        tp.Controls.Add(panel);
        tp.Tag = (Action)Reload;
        tp.Enter += (s, e) => Reload();
        return tp;
    }

    private TabPage BuildTermsTab()
    {
        var tp = new TabPage("شرایط و تعهدات");
        var list = new ListBox { Dock = DockStyle.Fill, Font = Ui.Font(), HorizontalScrollbar = true, IntegralHeight = false };
        list.Tag = "terms";

        var panel = new Panel { Dock = DockStyle.Bottom, Height = 90, BackColor = Color.FromArgb(245, 247, 250) };
        var input = new TextBox { Location = new Point(20, 12), Width = 600, Height = 46, Multiline = true, Font = Ui.Font() };
        var btnAdd = new Button { Text = "افزودن شرط", Location = new Point(630, 12), Size = new Size(100, 30), Font = Ui.Font(), FlatStyle = FlatStyle.Flat };
        var btnDel = new Button { Text = "حذف انتخاب", Location = new Point(630, 48), Size = new Size(100, 30), Font = Ui.Font(), FlatStyle = FlatStyle.Flat };
        panel.Controls.AddRange(new Control[] { input, btnAdd, btnDel });

        void Reload()
        {
            list.Items.Clear();
            foreach (var t in Db.GetTerms()) list.Items.Add(t);
        }
        btnAdd.Click += (s, e) => { if (!string.IsNullOrWhiteSpace(input.Text)) { Db.AddTerm(input.Text); input.Clear(); Reload(); } };
        btnDel.Click += (s, e) => { if (list.SelectedItem is Term t) { if (Ui.Ask("این شرط حذف شود؟") == DialogResult.Yes) { Db.DeleteTerm(t.Id); Reload(); } } };
        list.DoubleClick += (s, e) => { if (list.SelectedItem is Term t) { input.Text = t.Text; Db.UpdateTerm(t.Id, input.Text); Reload(); } };

        tp.Controls.Add(list);
        tp.Controls.Add(panel);
        tp.Enter += (s, e) => Reload();
        return tp;
    }

    private void LoadSettings()
    {
        var s = Db.GetSettings();
        _store.Text = s.StoreName; _ad.Text = s.AdText;
        _p1.Text = s.Phone1; _p2.Text = s.Phone2; _p3.Text = s.Phone3; _addr.Text = s.Address;
        _firstNo.Text = s.FirstReceiptNo.ToString(); _validity.Text = s.ValidityDays.ToString();
        _threshold.Text = s.CallCostThreshold > 0 ? Ui.Money(s.CallCostThreshold) : "";
        _footer.Text = s.ReceiptFooter; _follow.Text = s.FollowUpNote; _logo.Text = s.LogoPath;
    }

    private void Save()
    {
        var s = new AppSettings
        {
            StoreName = _store.Text.Trim(),
            AdText = _ad.Text.Trim(),
            Phone1 = _p1.Text.Trim(),
            Phone2 = _p2.Text.Trim(),
            Phone3 = _p3.Text.Trim(),
            Address = _addr.Text.Trim(),
            FirstReceiptNo = int.TryParse(_firstNo.Text.Trim(), out var fn) ? fn : 1000,
            ValidityDays = int.TryParse(_validity.Text.Trim(), out var vd) ? vd : 30,
            CallCostThreshold = Ui.ParseMoney(_threshold.Text),
            ReceiptFooter = _footer.Text.Trim(),
            FollowUpNote = _follow.Text.Trim(),
            LogoPath = _logo.Text.Trim(),
        };
        // حفظ هش رمز فعلی (تا «ذخیرهٔ تنظیمات» رمز را ریست نکند)
        s.PasswordHash = Db.GetSettings().PasswordHash;
        Db.SaveSettings(s);
        Ui.Info("تنظیمات ذخیره شد.");
        DialogResult = DialogResult.OK;
    }
}
