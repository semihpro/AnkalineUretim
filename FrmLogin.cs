using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Operatör giriş ekranı — şifresiz, isim tıkla-geç.
    /// Tam ekran koyu tema, 3 büyük operatör kartı.
    /// </summary>
    public class FrmLogin : Form
    {
        private string _secilenOperator;

        /// <summary>Seçilen operatör adı (DialogResult.OK ise dolu).</summary>
        public string SecilenOperator { get { return _secilenOperator; } }

        public FrmLogin()
        {
            this.Text = "Operatör Girişi";
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = Screen.PrimaryScreen.Bounds;
            this.BackColor = Color.FromArgb(25, 28, 38);
            this.DoubleBuffered = true;

            BuildUI();
        }

        private void BuildUI()
        {
            int W = this.Width;
            int H = this.Height;
            int centerX = W / 2;
            int centerY = H / 2;

            // ── Üst logo / firma alanı ──
            var lblFirma = new Label
            {
                Text = "MODBUS TCP",
                Location = new Point(0, centerY - 280),
                Size = new Size(W, 50),
                Font = new Font("Segoe UI", 14F, FontStyle.Regular),
                ForeColor = Color.FromArgb(90, 100, 120),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblFirma);

            var lblBaslik = new Label
            {
                Text = "Üretim Yönetim Sistemi",
                Location = new Point(0, centerY - 240),
                Size = new Size(W, 55),
                Font = new Font("Segoe UI", 30F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblBaslik);

            var lblAlt = new Label
            {
                Text = "Devam etmek için operatörünüzü seçin",
                Location = new Point(0, centerY - 185),
                Size = new Size(W, 30),
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(130, 140, 160),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblAlt);

            // ── Operatör kartları ──
            Color[] kartRenkleri = {
                Color.FromArgb(30, 90, 160),   // Mavi
                Color.FromArgb(46, 160, 67),   // Yeşil
                Color.FromArgb(180, 80, 160)   // Mor
            };

            string[] baslakHarfler = { "S", "C", "D" };

            int kartW = 220;
            int kartH = 260;
            int kartGap = 40;
            int toplamW = OperatorManager.Operatorler.Length * kartW +
                         (OperatorManager.Operatorler.Length - 1) * kartGap;
            int startX = (W - toplamW) / 2;
            int kartY = centerY - 80;

            for (int i = 0; i < OperatorManager.Operatorler.Length; i++)
            {
                string isim = OperatorManager.Operatorler[i];
                Color renk = kartRenkleri[i % kartRenkleri.Length];
                string harf = baslakHarfler[i];

                var pnlKart = new Panel
                {
                    Location = new Point(startX + i * (kartW + kartGap), kartY),
                    Size = new Size(kartW, kartH),
                    BackColor = Color.FromArgb(35, 40, 52),
                    Cursor = Cursors.Hand,
                    Tag = isim
                };

                // Üst renkli şerit
                var pnlSerit = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(kartW, 6),
                    BackColor = renk
                };
                pnlKart.Controls.Add(pnlSerit);

                // Avatar dairesi
                var pnlAvatar = new Panel
                {
                    Location = new Point((kartW - 80) / 2, 30),
                    Size = new Size(80, 80),
                    BackColor = Color.Transparent
                };
                pnlAvatar.Paint += (s, e) =>
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using (var brush = new SolidBrush(renk))
                        e.Graphics.FillEllipse(brush, 0, 0, 79, 79);
                };
                pnlKart.Controls.Add(pnlAvatar);

                // Avatar harfi
                var lblHarf = new Label
                {
                    Text = harf,
                    Location = new Point((kartW - 80) / 2, 30),
                    Size = new Size(80, 80),
                    Font = new Font("Segoe UI", 32F, FontStyle.Bold),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter,
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(lblHarf);
                lblHarf.BringToFront();

                // İsim
                var lblIsim = new Label
                {
                    Text = isim,
                    Location = new Point(0, 125),
                    Size = new Size(kartW, 35),
                    Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter
                };
                pnlKart.Controls.Add(lblIsim);

                // Rol
                var lblRol = new Label
                {
                    Text = "Operatör",
                    Location = new Point(0, 160),
                    Size = new Size(kartW, 22),
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(110, 120, 140),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                pnlKart.Controls.Add(lblRol);

                // Giriş butonu
                var btnGiris = new Button
                {
                    Text = "Giriş Yap",
                    Location = new Point(30, 200),
                    Size = new Size(kartW - 60, 40),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = renk,
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    Tag = isim
                };
                btnGiris.FlatAppearance.BorderSize = 0;
                btnGiris.Click += BtnGiris_Click;
                pnlKart.Controls.Add(btnGiris);

                // Hover efekti
                Color hoverBg = Color.FromArgb(45, 52, 68);
                Color normalBg = pnlKart.BackColor;

                EventHandler mouseEnter = (s, e) => { pnlKart.BackColor = hoverBg; };
                EventHandler mouseLeave = (s, e) => { pnlKart.BackColor = normalBg; };

                pnlKart.MouseEnter += mouseEnter;
                pnlKart.MouseLeave += mouseLeave;
                // Tüm alt kontrollere de uygula
                foreach (Control c in pnlKart.Controls)
                {
                    c.MouseEnter += mouseEnter;
                    c.MouseLeave += mouseLeave;
                }

                // Kart tıklama
                pnlKart.Click += (s, e) => GirisYap(isim);
                lblIsim.Click += (s, e) => GirisYap(isim);
                lblRol.Click += (s, e) => GirisYap(isim);
                lblHarf.Click += (s, e) => GirisYap(isim);
                pnlAvatar.Click += (s, e) => GirisYap(isim);

                this.Controls.Add(pnlKart);
            }

            // ── Saat göstergesi ──
            var lblSaat = new Label
            {
                Location = new Point(0, H - 80),
                Size = new Size(W, 30),
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(80, 90, 110),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(lblSaat);

            var tmr = new Timer { Interval = 1000 };
            tmr.Tick += (s, e) =>
            {
                lblSaat.Text = DateTime.Now.ToString("dd MMMM yyyy  —  HH:mm:ss");
            };
            tmr.Start();
            lblSaat.Text = DateTime.Now.ToString("dd MMMM yyyy  —  HH:mm:ss");

            // ── Kapat butonu ──
            var btnKapat = new Button
            {
                Text = "✕ Kapat",
                Location = new Point(W - 120, 20),
                Size = new Size(100, 36),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(140, 140, 150),
                BackColor = Color.Transparent,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            btnKapat.FlatAppearance.BorderSize = 0;
            btnKapat.FlatAppearance.MouseOverBackColor = Color.FromArgb(180, 50, 50);
            btnKapat.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(btnKapat);

            // ── Kamera durumu ──
            var lblKamera = new Label
            {
                Location = new Point(20, H - 40),
                Size = new Size(300, 20),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(70, 80, 100),
                Text = CameraService.KameraMevcut
                    ? "📷 Kamera aktif — işlemler fotoğraflanacak"
                    : "📷 Kamera bulunamadı — fotoğraf çekilmeyecek"
            };
            this.Controls.Add(lblKamera);
        }

        private void BtnGiris_Click(object sender, EventArgs e)
        {
            var btn = sender as Button;
            if (btn != null && btn.Tag != null)
                GirisYap(btn.Tag.ToString());
        }

        private void GirisYap(string isim)
        {
            _secilenOperator = isim;
            OperatorManager.AktifOperator = isim;
            OperatorManager.GirisZamani = DateTime.Now;

            // Giriş fotoğrafı
            CameraService.FotoCek("GIRIS", isim);

            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
