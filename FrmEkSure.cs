using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Süre ayarlama diyaloğu — ek süre ekle VEYA süre düşür.
    /// Süreyi dakika cinsinden alır, içeride saniyeye çevirir.
    /// Negatif değer = süre düşürme.
    /// </summary>
    public class FrmEkSure : Form
    {
        private NumericUpDown _numDakika;
        private TextBox       _txtSebep;
        private Button        _btnOk;
        private Button        _btnCancel;
        private RadioButton   _rbEkle;
        private RadioButton   _rbDusur;

        /// <summary>
        /// Pozitif = ekleme, Negatif = düşürme (saniye cinsinden).
        /// </summary>
        public int SaniyeEklenecek { get; private set; }
        public string Sebep { get; private set; }

        /// <param name="kalanSn">Mevcut kalan süre — düşürme üst limitini belirler. 0 verilirse sadece ekleme modu.</param>
        public FrmEkSure(int kalanSn = 0)
        {
            this.Text = "Süre Ayarla";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(420, 270);
            this.Font = new Font("Segoe UI", 9F);

            // İşlem seçimi
            _rbEkle = new RadioButton
            {
                Text = "+ Süre Ekle",
                Location = new Point(15, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 160, 67),
                Checked = true
            };
            _rbDusur = new RadioButton
            {
                Text = "- Süre Düşür",
                Location = new Point(200, 16),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(220, 60, 60)
            };

            var lblSure = new Label { Text = "Miktar (dk):", Location = new Point(15, 56), AutoSize = true };
            _numDakika = new NumericUpDown
            {
                Location = new Point(115, 52),
                Size = new Size(80, 23),
                Minimum = 1, Maximum = 240,
                Value = 5,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            int kalanDk = kalanSn / 60;
            var lblKalan = new Label
            {
                Text = kalanSn > 0
                    ? string.Format("(Kalan: {0} dk {1} sn)", kalanDk, kalanSn % 60)
                    : "",
                Location = new Point(205, 56),
                AutoSize = true,
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 100, 110)
            };

            // Düşürme modunda max'ı kalan süreyle sınırla
            _rbDusur.CheckedChanged += (s, e) =>
            {
                if (_rbDusur.Checked)
                {
                    int maxDk = Math.Max(1, kalanDk);
                    _numDakika.Maximum = maxDk;
                    if (_numDakika.Value > maxDk) _numDakika.Value = maxDk;
                    _txtSebep.Text = "Manuel düzeltme";
                    _btnOk.BackColor = Color.FromArgb(255, 200, 200);
                }
                else
                {
                    _numDakika.Maximum = 240;
                    _txtSebep.Text = "Lab: kıvam yetersiz";
                    _btnOk.BackColor = Color.LightGoldenrodYellow;
                }
            };

            var lblSebep = new Label { Text = "Sebep:", Location = new Point(15, 90), AutoSize = true };
            _txtSebep = new TextBox
            {
                Location = new Point(85, 90),
                Size = new Size(310, 80),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Text = "Lab: kıvam yetersiz"
            };

            _btnOk = new Button
            {
                Text = "Uygula",
                Location = new Point(195, 215),
                Size = new Size(95, 36),
                DialogResult = DialogResult.OK,
                BackColor = Color.LightGoldenrodYellow,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            _btnOk.Click += (s, e) =>
            {
                int saniye = (int)(_numDakika.Value * 60);
                SaniyeEklenecek = _rbDusur.Checked ? -saniye : saniye;
                Sebep = _txtSebep.Text.Trim();
            };

            _btnCancel = new Button
            {
                Text = "İptal",
                Location = new Point(295, 215),
                Size = new Size(95, 36),
                DialogResult = DialogResult.Cancel
            };

            this.AcceptButton = _btnOk;
            this.CancelButton = _btnCancel;

            this.Controls.AddRange(new Control[]
            {
                _rbEkle, _rbDusur,
                lblSure, _numDakika, lblKalan,
                lblSebep, _txtSebep,
                _btnOk, _btnCancel
            });

            // Ses ile sebep girişi
            SpeechHelper.MikrofonEkle(_txtSebep, true);
        }
    }
}
