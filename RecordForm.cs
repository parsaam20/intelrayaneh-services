using System.Drawing;
using System.Windows.Forms;

namespace IntelRayanehServices;

/// <summary>فرم ثبت یا ویرایش یک رکورد تعمیر (طراحی کارت‌محور).</summary>
public class RecordForm : Form
{
    private readonly long? _editId;
    private TextBox _receipt = null!, _regDate = null!, _custName = null!, _custPhone = null!,
        _faults = null!, _recipient = null!, _estCost = null!, _finalCost = null!, _model = null!,
        _accessories = null!, _deviceCode = null!, _serial = null!, _deliveryDate = null!, _notes = null!;
    private ComboBox _engineer = null!, _devType = null!, _brand = null!, _status = null!;

    public RecordForm(long? editId)
    {
        _editId = editId;
        Text = editId == null ? "ثبت دستگاه جدید" : "ویرایش رکورد تعمیر";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        BackColor = Theme.Background;
        Ui.ApplyIcon(this);
        BuildUi();
        Load += (_, _) => Populate();
    }

    // برچسب + ورودی داخل کارت
    private T Add<T>(CardPanel card, string label, T input, int x, int y, int w) where T : Control
    {
        var lbl = new Label { Text = label, Location = new Point(x, y), AutoSize = true, Font = Ui.Font(9f), ForeColor = Theme.TextMuted };
        input.Location = new Point(x, y + 20);
        input.Width = w;
        card.Controls.Add(lbl);
        card.Controls.Add(input);
        return input;
    }

    // کمبو + دکمهٔ «＋» برای تعریف آیتم جدید همان‌جا
    private ComboBox ComboPlus(CardPanel card, string label, string kind, int x, int y, int w)
    {
        int plusW = 36, gap = 6;
        int comboW = w - plusW - gap;
        var lbl = new Label { Text = label, Location = new Point(x, y), AutoSize = true, Font = Ui.Font(9f), ForeColor = Theme.TextMuted };
        var combo = Ui.Combo(0, true);
        combo.Location = new Point(x, y + 20);
        combo.Width = comboW;
        var plus = new RoundedButton { Text = "＋", Width = plusW, Height = 28, Radius = 8, Fill = Theme.Accent, Location = new Point(x + comboW + gap, y + 20) };
        plus.Click += (s, e) =>
        {
            var v = Ui.Prompt(card.FindForm(), "تعریف «" + label.TrimEnd(':') + "»", "مقدار جدید:", "");
            if (!string.IsNullOrWhiteSpace(v))
            {
                Db.AddListItem(kind, v!);
                combo.Items.Add(v!);
                combo.Text = v;
            }
        };
        card.Controls.Add(lbl);
        card.Controls.Add(combo);
        card.Controls.Add(plus);
        return combo;
    }

    private void BuildUi()
    {
        int cw = 344, gap = 16, x1 = 18, x2 = x1 + cw + gap;   // x2 = 378
        int half = 328;                                         // (704 - 2*16 - 16) / 2
        int colR = 16 + half + 16;                              // 360

        // ---------- کارت مشتری ----------
        var c1 = new CardPanel { Title = "مشتری و پذیرش", Location = new Point(x1, 16), Size = new Size(cw, 284) };
        _custName = Add(c1, "نام مشتری", Ui.Input(0), 16, 46, cw - 32);
        _custPhone = Add(c1, "شماره تماس", Ui.Input(0), 16, 104, cw - 32);
        _recipient = Add(c1, "تحویل‌گیرنده", Ui.Input(0), 16, 162, cw - 32);
        _engineer = ComboPlus(c1, "مهندس تعمیرکار:", "engineer", 16, 220, cw - 32);
        Controls.Add(c1);

        // ---------- کارت دستگاه ----------
        var c2 = new CardPanel { Title = "مشخصات دستگاه", Location = new Point(x2, 16), Size = new Size(cw, 284) };
        _devType = ComboPlus(c2, "نوع دستگاه:", "devicetype", 16, 46, cw - 32);
        _brand = ComboPlus(c2, "برند:", "brand", 16, 104, (cw - 32) / 2 - 6);
        _model = Add(c2, "مدل دستگاه", Ui.Input(0), 16 + (cw - 32) / 2 + 6, 104, (cw - 32) / 2 - 6);
        _deviceCode = Add(c2, "کد / رمز", Ui.Input(0), 16, 162, (cw - 32) / 2 - 6);
        _serial = Add(c2, "شماره سریال", Ui.Input(0), 16 + (cw - 32) / 2 + 6, 162, (cw - 32) / 2 - 6);
        _accessories = Add(c2, "لوازم جانبی همراه", Ui.Input(0), 16, 220, cw - 32);
        Controls.Add(c2);

        // ---------- کارت هزینه و وضعیت ----------
        int y2 = 16 + 284 + gap;
        var c3 = new CardPanel { Title = "هزینه، وضعیت و تاریخ‌ها", Location = new Point(x1, y2), Size = new Size(cw * 2 + gap, 226) };
        _estCost = Add(c3, "هزینه پیش‌بینی (ریال)", Ui.Input(0), 16, 46, half);
        _estCost.TextChanged += (s, e) => FormatMoney(_estCost);
        _finalCost = Add(c3, "هزینه نهایی (ریال)", Ui.Input(0), colR, 46, half);
        _finalCost.TextChanged += (s, e) => FormatMoney(_finalCost);
        _status = Add(c3, "وضعیت", Ui.Combo(0), 16, 104, half);
        _status.Items.AddRange(new object[] { "در حال تعمیر", "آماده تحویل", "تحویل شده" });
        _status.SelectedIndex = 0;
        _receipt = Add(c3, "شماره رسید", Ui.Input(0), colR, 104, half);
        _regDate = Add(c3, "تاریخ ثبت", Ui.Input(0), 16, 162, 260);
        _regDate.MaxLength = 10;
        _deliveryDate = Add(c3, "تاریخ تحویل", Ui.Input(0), colR, 162, 260);
        _deliveryDate.MaxLength = 10;
        var btnToday = new RoundedButton { Text = "امروز", Width = 64, Height = 28, Radius = 8, Fill = Theme.Accent, Location = new Point(16 + 266, 182) };
        btnToday.Click += (s, e) => _regDate.Text = Jalali.Today();
        var btnToday2 = new RoundedButton { Text = "امروز", Width = 64, Height = 28, Radius = 8, Fill = Theme.Accent, Location = new Point(colR + 266, 182) };
        btnToday2.Click += (s, e) => _deliveryDate.Text = Jalali.Today();
        c3.Controls.Add(btnToday); c3.Controls.Add(btnToday2);
        Controls.Add(c3);

        // ---------- کارت معایب و توضیحات ----------
        int y3 = y2 + 226 + gap;
        var c4 = new CardPanel { Title = "معایب و توضیحات", Location = new Point(x1, y3), Size = new Size(cw * 2 + gap, 150) };
        _faults = Add(c4, "معایب / ایرادات اعلام‌شده", Ui.Input(0, 62), 16, 46, half);
        _faults.Multiline = true; _faults.ScrollBars = ScrollBars.Vertical;
        _notes = Add(c4, "توضیحات / یادداشت", Ui.Input(0, 62), colR, 46, half);
        _notes.Multiline = true; _notes.ScrollBars = ScrollBars.Vertical;
        Controls.Add(c4);

        // ---------- دکمه‌ها ----------
        int by = y3 + 150 + 16;
        var btnSavePrint = new RoundedButton { Text = "💾  ذخیره و چاپ رسید", Fill = Theme.Success, Width = 210, Height = 46, Location = new Point(x1, by) };
        btnSavePrint.Click += (s, e) => Save(true);
        var btnSave = new RoundedButton { Text = "ذخیره", Fill = Theme.Primary, Width = 140, Height = 46, Location = new Point(x1 + 220, by) };
        btnSave.Click += (s, e) => Save(false);
        var btnCancel = new RoundedButton { Text = "انصراف", Ghost = true, Fill = Theme.Danger, Width = 130, Height = 46, Location = new Point(x1 + 370, by) };
        btnCancel.Click += (s, e) => { DialogResult = DialogResult.Cancel; Close(); };
        Controls.AddRange(new Control[] { btnSavePrint, btnSave, btnCancel });

        ClientSize = new Size(cw * 2 + gap + x1 * 2, by + 46 + 18);
        Ui.ApplyRtl(this);
    }

    private void FormatMoney(TextBox t)
    {
        int caret = t.SelectionStart;
        string digits = new string(t.Text.Where(char.IsDigit).ToArray());
        if (long.TryParse(digits, out var v))
        {
            t.Text = Ui.Money(v);
            t.SelectionStart = Math.Min(caret, t.Text.Length);
        }
    }

    private void Populate()
    {
        _engineer.Items.AddRange(Db.GetActiveNames("engineer").ToArray());
        _brand.Items.AddRange(Db.GetActiveNames("brand").ToArray());
        _devType.Items.AddRange(Db.GetActiveNames("devicetype").ToArray());

        if (_editId == null)
        {
            _receipt.Text = Db.NextReceiptNo().ToString();
            _regDate.Text = Jalali.Today();
        }
        else
        {
            var r = Db.GetById(_editId.Value);
            if (r == null) { Close(); return; }
            _receipt.Text = r.ReceiptNo.ToString();
            _regDate.Text = r.RegDate;
            _custName.Text = r.CustomerName;
            _custPhone.Text = r.CustomerPhone;
            _engineer.Text = r.Engineer;
            _recipient.Text = r.Recipient;
            _devType.Text = r.DeviceType;
            _brand.Text = r.Brand;
            _model.Text = r.DeviceModel;
            _deviceCode.Text = r.DeviceCode;
            _serial.Text = r.Serial;
            _accessories.Text = r.Accessories;
            _status.SelectedIndex = (int)r.Status;
            _deliveryDate.Text = r.DeliveryDate;
            _faults.Text = r.Faults;
            _notes.Text = r.Notes;
            _estCost.Text = r.EstCost > 0 ? Ui.Money(r.EstCost) : "";
            _finalCost.Text = r.FinalCost > 0 ? Ui.Money(r.FinalCost) : "";
        }
        _custName.Focus();
    }

    private void Save(bool print)
    {
        if (string.IsNullOrWhiteSpace(_custName.Text))
        { Ui.Warn("نام مشتری را وارد کنید."); _custName.Focus(); return; }
        if (!Jalali.TryParse(_regDate.Text, out _))
        { Ui.Warn("تاریخ ثبت معتبر نیست. فرمت صحیح: yyyy/MM/dd"); _regDate.Focus(); return; }
        if (!int.TryParse(_receipt.Text.Trim(), out int rn) || rn <= 0)
        { Ui.Warn("شماره رسید باید یک عدد معتبر باشد."); return; }

        var rec = new RepairRecord
        {
            ReceiptNo = rn,
            RegDate = _regDate.Text.Trim(),
            CustomerName = _custName.Text.Trim(),
            CustomerPhone = _custPhone.Text.Trim(),
            Faults = _faults.Text.Trim(),
            Recipient = _recipient.Text.Trim(),
            EstCost = Ui.ParseMoney(_estCost.Text),
            FinalCost = Ui.ParseMoney(_finalCost.Text),
            Engineer = _engineer.Text.Trim(),
            DeviceModel = _model.Text.Trim(),
            DeviceType = _devType.Text.Trim(),
            Brand = _brand.Text.Trim(),
            Accessories = _accessories.Text.Trim(),
            DeviceCode = _deviceCode.Text.Trim(),
            Serial = _serial.Text.Trim(),
            DeliveryDate = _deliveryDate.Text.Trim(),
            Status = (RepairStatus)_status.SelectedIndex,
            Notes = _notes.Text.Trim(),
        };

        try
        {
            if (_editId == null) rec.Id = Db.Insert(rec);
            else { rec.Id = _editId.Value; Db.Update(rec); }
        }
        catch (Exception ex)
        {
            if (ex.Message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase))
                Ui.Warn($"شماره رسید {rn} قبلاً استفاده شده است. یک شمارهٔ دیگر انتخاب کنید.");
            else Ui.Warn("خطا در ذخیره:\n" + ex.Message);
            return;
        }

        if (print)
        {
            var pv = new ReceiptPreviewForm(rec.Id) { Owner = this };
            pv.ShowDialog();
        }
        else Ui.Info("رکورد با موفقیت ذخیره شد.");
        DialogResult = DialogResult.OK;
        Close();
    }
}
