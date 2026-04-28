using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// PLC adresleri ve bağlantı varsayılanlarını ayarlamak için diyalog.
    /// Saha mühendisi PLC tarafındaki gerçek wiring'e göre coil adreslerini düzeltebilir.
    /// </summary>
    public class FrmSettings : Form
    {
        private NumericUpDown _numSlaveId, _numM1Run, _numM1Fault, _numM2Run, _numM2Fault;
        private NumericUpDown _numAnalogStart, _numAnalogCount, _numDinStart, _numDinCount, _numDoutStart, _numDoutCount;
        private TextBox       _txtDefaultIp;
        private NumericUpDown _numDefaultPort, _numDefaultRefresh;
        private Button        _btnOk, _btnCancel, _btnReset;

        public FrmSettings()
        {
            this.Text = "⚙ Uygulama Ayarları — PLC Adresleri";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(640, 580);
            this.Font = new Font("Segoe UI", 10F);

            int y = 16;
            AddHeader("PLC Bağlantısı", y); y += 32;
            _numSlaveId = AddNumeric("Slave ID:", y, 0, 247, AppSettings.SlaveId); y += 36;
            _txtDefaultIp = AddText("Varsayılan IP:", y, AppSettings.DefaultIp); y += 36;
            _numDefaultPort = AddNumeric("Varsayılan Port:", y, 1, 65535, AppSettings.DefaultPort); y += 36;
            _numDefaultRefresh = AddNumeric("Yenileme (ms):", y, 100, 60000, AppSettings.DefaultRefreshMs); y += 44;

            AddHeader("Makine 1 (Mavi)", y); y += 32;
            _numM1Run   = AddNumeric("Run Coil (Y0):",   y, 0, 65535, AppSettings.M1RunCoil); y += 36;
            _numM1Fault = AddNumeric("Fault Coil (Y1):", y, 0, 65535, AppSettings.M1FaultCoil); y += 44;

            AddHeader("Makine 2 (Turuncu)", y); y += 32;
            _numM2Run   = AddNumeric("Run Coil (Y2):",   y, 0, 65535, AppSettings.M2RunCoil); y += 36;
            _numM2Fault = AddNumeric("Fault Coil (Y3):", y, 0, 65535, AppSettings.M2FaultCoil); y += 44;

            AddHeader("Modbus Adres Blokları (ileri seviye)", y); y += 32;
            _numAnalogStart = AddNumeric("Analog Start (D100):", y, 0, 65535, AppSettings.AnalogStartAddress); y += 36;
            _numAnalogCount = AddNumeric("Analog Adet:",         y, 1,    32, AppSettings.AnalogCount);        y += 4;

            // Sağ kolon: Dijital
            _numDinStart  = AddNumeric("DIn Start (X0):",  y - 76, 0, 65535, AppSettings.DigitalInStart, leftCol: false);
            _numDinCount  = AddNumeric("DIn Adet:",        y - 40, 1,    32, AppSettings.DigitalInCount, leftCol: false);
            _numDoutStart = AddNumeric("DOut Start (Y0):", y - 4,  0, 65535, AppSettings.DigitalOutStart, leftCol: false);
            _numDoutCount = AddNumeric("DOut Adet:",       y + 32, 1,    32, AppSettings.DigitalOutCount, leftCol: false);
            y += 44;

            // Bilgi mesajı
            var lblInfo = new Label
            {
                Text = "ℹ Eğer Makine 2 yanlış bir lambayı yakıyorsa M2 Run Coil değerini değiştirin.\n" +
                       "Örnek: Y3 yanıyorsa → M2 Run Coil = 1283 yapın.",
                Location = new Point(16, 470),
                Size = new Size(608, 50),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.FromArgb(100, 100, 100)
            };
            this.Controls.Add(lblInfo);

            // Butonlar
            _btnReset = new Button
            {
                Text = "Varsayılana Dön",
                Location = new Point(16, 530),
                Size = new Size(160, 36),
                Font = new Font("Segoe UI", 10F)
            };
            _btnReset.Click += (s, e) => ResetToDefaults();

            _btnCancel = new Button
            {
                Text = "İptal",
                Location = new Point(420, 530),
                Size = new Size(100, 36),
                DialogResult = DialogResult.Cancel,
                Font = new Font("Segoe UI", 10F)
            };

            _btnOk = new Button
            {
                Text = "Kaydet",
                Location = new Point(528, 530),
                Size = new Size(100, 36),
                DialogResult = DialogResult.OK,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 160, 67),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnOk.FlatAppearance.BorderSize = 0;
            _btnOk.Click += (s, e) => ApplyAndSave();

            this.AcceptButton = _btnOk;
            this.CancelButton = _btnCancel;
            this.Controls.AddRange(new Control[] { _btnReset, _btnCancel, _btnOk });
        }

        // Yardımcı: header label
        private void AddHeader(string text, int y)
        {
            var lbl = new Label
            {
                Text = text,
                Location = new Point(16, y),
                Size = new Size(608, 24),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160)
            };
            this.Controls.Add(lbl);
            // Alt çizgi
            var sep = new Panel
            {
                Location = new Point(16, y + 24),
                Size = new Size(608, 1),
                BackColor = Color.FromArgb(30, 90, 160)
            };
            this.Controls.Add(sep);
        }

        private NumericUpDown AddNumeric(string caption, int y, int min, int max, int value, bool leftCol = true)
        {
            int xLabel = leftCol ? 16 : 320;
            int xField = leftCol ? 200 : 504;
            var lbl = new Label
            {
                Text = caption,
                Location = new Point(xLabel, y + 4),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F)
            };
            var num = new NumericUpDown
            {
                Location = new Point(xField, y),
                Size = new Size(110, 26),
                Minimum = min,
                Maximum = max,
                Value = Math.Min(Math.Max(value, min), max),
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(lbl);
            this.Controls.Add(num);
            return num;
        }

        private TextBox AddText(string caption, int y, string value)
        {
            var lbl = new Label
            {
                Text = caption,
                Location = new Point(16, y + 4),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F)
            };
            var txt = new TextBox
            {
                Location = new Point(200, y),
                Size = new Size(150, 26),
                Text = value ?? "",
                Font = new Font("Segoe UI", 10F)
            };
            this.Controls.Add(lbl);
            this.Controls.Add(txt);
            return txt;
        }

        private void ResetToDefaults()
        {
            if (MessageBox.Show("Tüm ayarlar fabrika varsayılanlarına dönecek. Devam edilsin mi?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            _numSlaveId.Value = 1;
            _txtDefaultIp.Text = "192.168.1.5";
            _numDefaultPort.Value = 502;
            _numDefaultRefresh.Value = 500;
            _numM1Run.Value = 1280; _numM1Fault.Value = 1281;
            _numM2Run.Value = 1282; _numM2Fault.Value = 1283;
            _numAnalogStart.Value = 0x1064; _numAnalogCount.Value = 4;
            _numDinStart.Value = 1024; _numDinCount.Value = 8;
            _numDoutStart.Value = 1280; _numDoutCount.Value = 4;
        }

        private void ApplyAndSave()
        {
            AppSettings.SlaveId            = (byte)_numSlaveId.Value;
            AppSettings.DefaultIp          = _txtDefaultIp.Text.Trim();
            AppSettings.DefaultPort        = (int)_numDefaultPort.Value;
            AppSettings.DefaultRefreshMs   = (int)_numDefaultRefresh.Value;
            AppSettings.M1RunCoil          = (ushort)_numM1Run.Value;
            AppSettings.M1FaultCoil        = (ushort)_numM1Fault.Value;
            AppSettings.M2RunCoil          = (ushort)_numM2Run.Value;
            AppSettings.M2FaultCoil        = (ushort)_numM2Fault.Value;
            AppSettings.AnalogStartAddress = (ushort)_numAnalogStart.Value;
            AppSettings.AnalogCount        = (ushort)_numAnalogCount.Value;
            AppSettings.DigitalInStart     = (ushort)_numDinStart.Value;
            AppSettings.DigitalInCount     = (ushort)_numDinCount.Value;
            AppSettings.DigitalOutStart    = (ushort)_numDoutStart.Value;
            AppSettings.DigitalOutCount    = (ushort)_numDoutCount.Value;
            AppSettings.Save();
        }
    }
}
