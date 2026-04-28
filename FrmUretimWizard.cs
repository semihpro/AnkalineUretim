using Modbus.Device;
using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Üretim Ekranı — 3 panelli proses merkezli tasarım.
    ///
    /// ┌──────────┬─────────────────────────────┬──────────────┐
    /// │ SOL      │        ORTA (CENTER)        │   SAĞ        │
    /// │ Makine   │  Header: Ürün + Batch bilgi │  Hammadde    │
    /// │ Listesi  │  Adım kartları (tıklanabilir)│  Paneli      │
    /// │ (N adet) │  Aktif adım detay alanı     │  (her zaman) │
    /// │          │  Footer: aksiyon butonları   │              │
    /// └──────────┴─────────────────────────────┴──────────────┘
    ///
    /// Proses adımları birincil navigasyondur.
    /// Hammaddeler her zaman erişilebilir sağ paneldedir.
    /// </summary>
    public class FrmUretimWizard : Form
    {
        // ── Servisler ──
        private readonly IRecipeRepository _recipeRepo;
        private readonly FileRunLogService _logSvc;
        private readonly BatchService _batchSvc;

        // ── Veri ──
        private List<Machine> _makineler;
        private Machine _seciliMakina;
        private Batch _aktifBatch;
        private int _seciliAdimIdx = -1;

        // ── Sabitler ──
        private const int LEFT_W = 200;
        private const int STEP_W = 170;     // Dikey adım paneli genişliği
        private const int RIGHT_W = 320;
        private const int HEADER_H = 70;

        // ── Sol panel ──
        private Panel _pnlLeft;
        private FlowLayoutPanel _flpMakineler;

        // ── Orta panel ──
        private Panel _pnlCenter;
        private Panel _pnlHeader;
        private Panel _pnlAdimlar;       // Adım kartları
        private Panel _pnlDetay;         // Aktif adım detay alanı
        private Panel _pnlFooter;

        // ── Sağ panel (Hammaddeler) ──
        private Panel _pnlRight;
        private FlowLayoutPanel _flpHammaddeler;

        // ── Timer ──
        private Timer _tmrKaristirma;
        private BatchStep _timerAdim;     // Timer'ın bağlı olduğu adım

        // ── Görünüm modu ──
        private enum ViewMode { Uretim, Baglanti, Loglar }
        private ViewMode _aktifView = ViewMode.Uretim;

        // ── PLC Bağlantısı ──
        private ModbusIpMaster _master;
        private TcpClient _tcpClient;
        private Timer _tmrRead;
        private bool _bagliMi;

        // Bağlantı paneli UI referansları
        private TextBox _txtIP, _txtPort, _txtRefresh;
        private Button _btnConnect, _btnRead;
        private Label _lblBaglantiDurum;
        private Label[] _lblAnalog = new Label[4];
        private Label[] _lblDigital = new Label[8];
        private Panel[] _pnlDigital = new Panel[8];

        // ── Header kontrolleri ──
        private Label _lblBatchInfo;
        private Label _lblUrunAdi;
        private Label _lblOperator;

        // ═══════════════════════════════════════════════════════════
        // CONSTRUCTOR
        // ═══════════════════════════════════════════════════════════
        public FrmUretimWizard(IRecipeRepository recipeRepo, FileRunLogService logSvc)
        {
            _recipeRepo = recipeRepo;
            _logSvc = logSvc;
            _batchSvc = new BatchService();

            this.Text = "Üretim Ekranı";
            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = Screen.PrimaryScreen.Bounds;
            this.FormBorderStyle = FormBorderStyle.None;
            this.BackColor = Color.FromArgb(30, 33, 40);
            this.DoubleBuffered = true;

            _tmrKaristirma = new Timer { Interval = 1000 };
            _tmrKaristirma.Tick += TmrKaristirma_Tick;

            _tmrRead = new Timer { Interval = 500 };
            _tmrRead.Tick += TmrRead_Tick;

            _makineler = _batchSvc.MakineleriGetir();

            BuildLayout();
            MakinaListesiGuncelle();

            // İlk makinayı seç
            if (_makineler.Count > 0)
                MakinaSec(_makineler[0]);
        }

        // ═══════════════════════════════════════════════════════════
        // ANA LAYOUT
        // ═══════════════════════════════════════════════════════════
        private void BuildLayout()
        {
            int W = this.Width;
            int H = this.Height;
            int centerW = W - LEFT_W - STEP_W - RIGHT_W;

            // ── SOL PANEL: Makine Listesi ──
            _pnlLeft = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(LEFT_W, H),
                BackColor = Color.FromArgb(22, 25, 32)
            };

            var lblMakinalar = new Label
            {
                Text = "MAKİNELER",
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(140, 150, 170),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(18, 20, 26)
            };
            _pnlLeft.Controls.Add(lblMakinalar);

            _flpMakineler = new FlowLayoutPanel
            {
                Location = new Point(0, 44),
                Size = new Size(LEFT_W, H - 44 - 250),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(22, 25, 32),
                Padding = new Padding(8, 4, 8, 4)
            };
            _pnlLeft.Controls.Add(_flpMakineler);

            // ── NAVİGASYON BUTONLARI ──
            int navY = H - 245;
            var lblNav = new Label
            {
                Text = "─── EKRANLAR ───",
                Location = new Point(0, navY - 22),
                Size = new Size(LEFT_W, 18),
                Font = new Font("Segoe UI", 7.5F),
                ForeColor = Color.FromArgb(90, 100, 120),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlLeft.Controls.Add(lblNav);

            var btnBaglanti = new Button
            {
                Text = "⚡ BAĞLANTI",
                Location = new Point(10, navY),
                Size = new Size(LEFT_W - 20, 34),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(100, 180, 255),
                BackColor = Color.FromArgb(30, 35, 50),
                FlatStyle = FlatStyle.Flat
            };
            btnBaglanti.FlatAppearance.BorderColor = Color.FromArgb(50, 60, 80);
            btnBaglanti.Click += (s, e) => ViewGecis(ViewMode.Baglanti);
            _pnlLeft.Controls.Add(btnBaglanti);

            var btnLoglar = new Button
            {
                Text = "📋 LOG & FOTO",
                Location = new Point(10, navY + 38),
                Size = new Size(LEFT_W - 20, 34),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 200, 140),
                BackColor = Color.FromArgb(30, 35, 50),
                FlatStyle = FlatStyle.Flat
            };
            btnLoglar.FlatAppearance.BorderColor = Color.FromArgb(50, 60, 80);
            btnLoglar.Click += (s, e) => ViewGecis(ViewMode.Loglar);
            _pnlLeft.Controls.Add(btnLoglar);

            // Alta küçült butonu (sol alt)
            var btnKucult = new Button
            {
                Text = "▼ ALTA AT",
                Location = new Point(10, H - 100),
                Size = new Size(LEFT_W - 20, 40),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 190, 210),
                BackColor = Color.FromArgb(35, 40, 50),
                FlatStyle = FlatStyle.Flat
            };
            btnKucult.FlatAppearance.BorderColor = Color.FromArgb(60, 65, 80);
            btnKucult.Click += (s, e) =>
            {
                this.WindowState = FormWindowState.Minimized;
            };
            _pnlLeft.Controls.Add(btnKucult);

            // Programı kapat butonu (sol en alt)
            var btnKapat = new Button
            {
                Text = "✕ PROGRAMI KAPAT",
                Location = new Point(10, H - 52),
                Size = new Size(LEFT_W - 20, 42),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 80, 80),
                BackColor = Color.FromArgb(40, 30, 30),
                FlatStyle = FlatStyle.Flat
            };
            btnKapat.FlatAppearance.BorderColor = Color.FromArgb(80, 40, 40);
            btnKapat.Click += (s, e) => { this.Close(); };
            _pnlLeft.Controls.Add(btnKapat);
            this.Controls.Add(_pnlLeft);

            // ── ADIM PANELİ (dikey, makine listesinin sağında) ──
            _pnlAdimlar = new Panel
            {
                Location = new Point(LEFT_W, 0),
                Size = new Size(STEP_W, H),
                BackColor = Color.FromArgb(35, 38, 48),
                AutoScroll = true,
                Padding = new Padding(4)
            };
            var lblAdimBaslik = new Label
            {
                Text = "PROSESLER",
                Dock = DockStyle.Top,
                Height = 36,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(160, 175, 200),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(28, 30, 38)
            };
            _pnlAdimlar.Controls.Add(lblAdimBaslik);
            this.Controls.Add(_pnlAdimlar);

            // ── ORTA PANEL ──
            _pnlCenter = new Panel
            {
                Location = new Point(LEFT_W + STEP_W, 0),
                Size = new Size(centerW, H),
                BackColor = Color.FromArgb(240, 242, 245)
            };

            // Header
            _pnlHeader = new Panel
            {
                Dock = DockStyle.Top,
                Height = HEADER_H,
                BackColor = Color.FromArgb(30, 90, 160)
            };

            _lblUrunAdi = new Label
            {
                Text = "Makine seçin",
                Location = new Point(20, 6),
                Size = new Size(centerW - 280, 32),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White
            };

            _lblBatchInfo = new Label
            {
                Text = "",
                Location = new Point(20, 40),
                Size = new Size(centerW - 280, 22),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(200, 220, 255)
            };

            _lblOperator = new Label
            {
                Text = "Op: " + (OperatorManager.AktifOperator ?? "-"),
                Location = new Point(centerW - 250, 10),
                Size = new Size(230, 50),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 220, 255),
                TextAlign = ContentAlignment.MiddleRight
            };

            _pnlHeader.Controls.AddRange(new Control[] { _lblUrunAdi, _lblBatchInfo, _lblOperator });
            _pnlCenter.Controls.Add(_pnlHeader);

            // Detay alanı (header altı, footer üstü — artık tam genişlik, adım şeridi yok)
            int detayTop = HEADER_H;
            _pnlDetay = new Panel
            {
                Location = new Point(0, detayTop),
                Size = new Size(centerW, H - detayTop - 70),
                BackColor = Color.White,
                AutoScroll = true
            };
            _pnlCenter.Controls.Add(_pnlDetay);

            // Footer
            _pnlFooter = new Panel
            {
                Location = new Point(0, H - 70),
                Size = new Size(centerW, 70),
                BackColor = Color.FromArgb(245, 245, 250)
            };
            _pnlCenter.Controls.Add(_pnlFooter);

            this.Controls.Add(_pnlCenter);

            // ── SAĞ PANEL: Hammaddeler ──
            _pnlRight = new Panel
            {
                Location = new Point(LEFT_W + STEP_W + centerW, 0),
                Size = new Size(RIGHT_W, H),
                BackColor = Color.FromArgb(248, 248, 252)
            };

            var lblHammaddeler = new Label
            {
                Text = "HAMMADDELER",
                Dock = DockStyle.Top,
                Height = 44,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 70),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(235, 237, 242)
            };
            _pnlRight.Controls.Add(lblHammaddeler);

            _flpHammaddeler = new FlowLayoutPanel
            {
                Location = new Point(0, 44),
                Size = new Size(RIGHT_W, H - 44),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(248, 248, 252),
                Padding = new Padding(6, 4, 6, 4)
            };
            _pnlRight.Controls.Add(_flpHammaddeler);

            this.Controls.Add(_pnlRight);
        }

        // ═══════════════════════════════════════════════════════════
        // SOL PANEL — MAKİNE LİSTESİ
        // ═══════════════════════════════════════════════════════════
        private void MakinaListesiGuncelle()
        {
            _makineler = _batchSvc.MakineleriGetir();
            _flpMakineler.SuspendLayout();
            _flpMakineler.Controls.Clear();

            foreach (var m in _makineler)
            {
                var btn = CreateMakinaButton(m);
                _flpMakineler.Controls.Add(btn);
            }

            _flpMakineler.ResumeLayout();
        }

        private Panel CreateMakinaButton(Machine m)
        {
            bool secili = _seciliMakina != null && _seciliMakina.Id == m.Id;

            Color bg, fg, statusColor;
            string statusText;

            switch (m.Durum)
            {
                case MachineDurum.Calisiyor:
                    bg = secili ? Color.FromArgb(30, 100, 50) : Color.FromArgb(35, 55, 35);
                    statusColor = Color.FromArgb(100, 255, 120);
                    statusText = "● Çalışıyor";
                    break;
                case MachineDurum.Beklemede:
                    bg = secili ? Color.FromArgb(90, 70, 20) : Color.FromArgb(50, 45, 25);
                    statusColor = Color.FromArgb(255, 200, 60);
                    statusText = "◐ Beklemede";
                    break;
                case MachineDurum.Ariza:
                    bg = secili ? Color.FromArgb(100, 30, 30) : Color.FromArgb(55, 30, 30);
                    statusColor = Color.FromArgb(255, 100, 100);
                    statusText = "⚠ Arıza";
                    break;
                case MachineDurum.Bakim:
                    bg = secili ? Color.FromArgb(60, 60, 80) : Color.FromArgb(40, 40, 55);
                    statusColor = Color.FromArgb(150, 150, 200);
                    statusText = "⚙ Bakım";
                    break;
                default: // Bos
                    bg = secili ? Color.FromArgb(40, 50, 70) : Color.FromArgb(30, 35, 45);
                    statusColor = Color.FromArgb(120, 130, 150);
                    statusText = "○ Boş";
                    break;
            }

            fg = secili ? Color.White : Color.FromArgb(180, 190, 210);

            var pnl = new Panel
            {
                Size = new Size(LEFT_W - 20, 64),
                Margin = new Padding(2),
                BackColor = bg,
                Cursor = Cursors.Hand,
                Tag = m
            };

            // Sol kenar çizgisi (seçili ise)
            if (secili)
            {
                var bar = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(4, 64),
                    BackColor = Color.FromArgb(70, 180, 255)
                };
                pnl.Controls.Add(bar);
            }

            var lblAd = new Label
            {
                Text = m.Ad,
                Location = new Point(14, 8),
                Size = new Size(LEFT_W - 40, 24),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = fg,
                BackColor = Color.Transparent
            };

            var lblStatus = new Label
            {
                Text = statusText,
                Location = new Point(14, 34),
                Size = new Size(LEFT_W - 40, 20),
                Font = new Font("Segoe UI", 9F),
                ForeColor = statusColor,
                BackColor = Color.Transparent
            };

            pnl.Controls.Add(lblAd);
            pnl.Controls.Add(lblStatus);

            // Tıklama
            Action click = () => MakinaSec(m);
            pnl.Click += (s, e) => click();
            lblAd.Click += (s, e) => click();
            lblStatus.Click += (s, e) => click();

            return pnl;
        }

        // ═══════════════════════════════════════════════════════════
        // MAKİNE SEÇİMİ
        // ═══════════════════════════════════════════════════════════
        private void MakinaSec(Machine m)
        {
            _tmrKaristirma.Stop();
            _timerAdim = null;
            _seciliMakina = m;
            _seciliAdimIdx = -1;
            _aktifView = ViewMode.Uretim;

            // Panelleri geri getir (log/bağlantı görünümünden dönüş)
            _pnlAdimlar.Visible = true;
            _pnlFooter.Visible = true;
            _pnlRight.Visible = true;

            // Center panel'i normal konumuna geri getir
            int normalCenterW = this.Width - LEFT_W - STEP_W - RIGHT_W;
            _pnlCenter.Location = new Point(LEFT_W + STEP_W, 0);
            _pnlCenter.Size = new Size(normalCenterW, this.Height);
            ResetDetayPanel();

            // Sol panel güncelle
            MakinaListesiGuncelle();

            // Bu makinadaki aktif batch'i yükle
            _aktifBatch = _batchSvc.AktifBatchGetir(m.Id);

            if (_aktifBatch != null)
            {
                // Aktif batch var → adımları göster
                HeaderGuncelle();
                AdimlarGoster();
                HammaddeListesiGuncelle();

                // Aktif adıma odaklan
                int aktifIdx = 0;
                for (int i = 0; i < _aktifBatch.Adimlar.Count; i++)
                {
                    if (_aktifBatch.Adimlar[i].Durum != StepStatus.Tamamlandi)
                    {
                        aktifIdx = i;
                        break;
                    }
                    if (i == _aktifBatch.Adimlar.Count - 1)
                        aktifIdx = i;
                }
                AdimSec(aktifIdx);
            }
            else
            {
                // Batch yok → yeni batch oluşturma ekranı
                YeniBatchEkrani();
            }
        }

        // ═══════════════════════════════════════════════════════════
        // YENİ BATCH OLUŞTURMA
        // ═══════════════════════════════════════════════════════════
        private void YeniBatchEkrani()
        {
            _pnlHeader.BackColor = Color.FromArgb(50, 55, 65);
            _lblUrunAdi.Text = _seciliMakina.Ad + " — Boş";
            _lblBatchInfo.Text = "Yeni batch oluşturmak için iş emri seçin";

            // Adım panelini temizle (başlık label'ını koru)
            for (int c = _pnlAdimlar.Controls.Count - 1; c >= 0; c--)
            {
                var ctrl = _pnlAdimlar.Controls[c];
                if (ctrl is Label && ctrl.Dock == DockStyle.Top) continue;
                _pnlAdimlar.Controls.RemoveAt(c);
            }
            _pnlDetay.Controls.Clear();
            _flpHammaddeler.Controls.Clear();
            _pnlFooter.Controls.Clear();

            int centerW = _pnlDetay.Width;
            int cx = centerW / 2;

            // İş emri seçimi
            var lblBaslik = new Label
            {
                Text = "YENİ BATCH OLUŞTUR",
                Location = new Point(cx - 250, 40),
                Size = new Size(500, 40),
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlDetay.Controls.Add(lblBaslik);

            var lblMakina = new Label
            {
                Text = "Makine: " + _seciliMakina.Ad,
                Location = new Point(cx - 250, 90),
                Size = new Size(500, 28),
                Font = new Font("Segoe UI", 14F),
                ForeColor = Color.FromArgb(80, 90, 100),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlDetay.Controls.Add(lblMakina);

            // İş Emri
            var lblIsEmri = new Label
            {
                Text = "İş Emri:",
                Location = new Point(cx - 250, 145),
                Size = new Size(100, 28),
                Font = new Font("Segoe UI", 12F),
                TextAlign = ContentAlignment.MiddleRight
            };

            var cmbIsEmri = new ComboBox
            {
                Location = new Point(cx - 140, 145),
                Size = new Size(390, 32),
                Font = new Font("Segoe UI", 12F),
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            var recipes = _recipeRepo.Listele();
            foreach (var r in recipes)
                cmbIsEmri.Items.Add(new ComboItem(r));
            if (cmbIsEmri.Items.Count > 0)
                cmbIsEmri.SelectedIndex = 0;

            _pnlDetay.Controls.Add(lblIsEmri);
            _pnlDetay.Controls.Add(cmbIsEmri);

            // Hedef Kg
            var lblHedef = new Label
            {
                Text = "Hedef kg:",
                Location = new Point(cx - 250, 195),
                Size = new Size(100, 28),
                Font = new Font("Segoe UI", 12F),
                TextAlign = ContentAlignment.MiddleRight
            };

            var txtHedefKg = new TextBox
            {
                Location = new Point(cx - 140, 195),
                Size = new Size(150, 32),
                Font = new Font("Consolas", 14F, FontStyle.Bold),
                TextAlign = HorizontalAlignment.Center,
                Text = recipes.Count > 0 ? recipes[0].ToplamKg.ToString("0.000") : "0"
            };

            cmbIsEmri.SelectedIndexChanged += (s, e) =>
            {
                var item = cmbIsEmri.SelectedItem as ComboItem;
                if (item != null)
                    txtHedefKg.Text = item.Recipe.ToplamKg.ToString("0.000");
            };

            _pnlDetay.Controls.Add(lblHedef);
            _pnlDetay.Controls.Add(txtHedefKg);

            // BAŞLAT
            var btnBaslat = new Button
            {
                Text = "▶  BATCH OLUŞTUR VE BAŞLAT",
                Location = new Point(cx - 250, 270),
                Size = new Size(500, 65),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            btnBaslat.FlatAppearance.BorderSize = 0;
            btnBaslat.Click += (s, e) =>
            {
                var item = cmbIsEmri.SelectedItem as ComboItem;
                if (item == null) return;

                string kgStr = txtHedefKg.Text.Trim().Replace(',', '.');
                decimal hedefKg;
                if (!decimal.TryParse(kgStr, System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out hedefKg) || hedefKg <= 0)
                {
                    MessageBox.Show("Geçerli bir hedef kg girin.", "Uyarı",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                try
                {
                    _aktifBatch = _batchSvc.BatchOlustur(
                        item.Recipe, _seciliMakina.Id, hedefKg,
                        OperatorManager.AktifOperator);
                    _batchSvc.BatchBaslat(_aktifBatch);

                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "BATCH_BASLAT",
                        _aktifBatch.Id + " " + item.Recipe.UrunAdi + " " + hedefKg + "kg");

                    CameraService.FotoCek("BATCH_BASLAT", _aktifBatch.Id);

                    // Makine listesini güncelle
                    MakinaListesiGuncelle();

                    // Ekranı batch moduna geçir
                    HeaderGuncelle();
                    AdimlarGoster();
                    HammaddeListesiGuncelle();
                    AdimSec(0);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Batch oluşturulurken hata: " + ex.Message,
                        "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            _pnlDetay.Controls.Add(btnBaslat);
        }

        // ═══════════════════════════════════════════════════════════
        // HEADER
        // ═══════════════════════════════════════════════════════════
        private void HeaderGuncelle()
        {
            if (_aktifBatch == null) return;

            var recipe = _recipeRepo.Getir(_aktifBatch.RecipeId);
            string urunAdi = recipe != null ? recipe.UrunAdi : _aktifBatch.RecipeId;

            // Tema rengi makineye göre (renkler döngüsel)
            Color[] temaRenkler = {
                Color.FromArgb(30, 90, 160),
                Color.FromArgb(200, 100, 30),
                Color.FromArgb(40, 120, 80),
                Color.FromArgb(120, 60, 150),
                Color.FromArgb(160, 40, 60)
            };
            int idx = (_seciliMakina.Id - 1) % temaRenkler.Length;
            _pnlHeader.BackColor = temaRenkler[idx];

            _lblUrunAdi.Text = urunAdi;
            string partInfo = _aktifBatch.PartNo > 1 ? "  |  Part " + _aktifBatch.PartNo : "";
            _lblBatchInfo.Text = string.Format("{0}{1}  |  {2}  |  {3} kg  |  {4}",
                _aktifBatch.Id,
                partInfo,
                recipe != null ? recipe.FormNo : "",
                _aktifBatch.HedefKg.ToString("0.000"),
                _seciliMakina.Ad);
        }

        // ═══════════════════════════════════════════════════════════
        // ADIM KARTLARI (dikey panel — makine listesinin sağında)
        // ═══════════════════════════════════════════════════════════
        private void AdimlarGoster()
        {
            _pnlAdimlar.SuspendLayout();
            // Başlık label'ını koru, diğerlerini temizle
            for (int c = _pnlAdimlar.Controls.Count - 1; c >= 0; c--)
            {
                var ctrl = _pnlAdimlar.Controls[c];
                if (ctrl is Label && ctrl.Dock == DockStyle.Top) continue;
                _pnlAdimlar.Controls.RemoveAt(c);
            }

            if (_aktifBatch == null || _aktifBatch.Adimlar.Count == 0)
            {
                _pnlAdimlar.ResumeLayout();
                return;
            }

            int adimSayisi = _aktifBatch.Adimlar.Count;
            int btnH = 60;
            int startY = 42; // Başlık altı

            for (int i = 0; i < adimSayisi; i++)
            {
                var adim = _aktifBatch.Adimlar[i];
                int capturedIdx = i;

                Color bg, fg, barColor;
                string icon;

                if (adim.Durum == StepStatus.Tamamlandi)
                {
                    bg = Color.FromArgb(35, 65, 40);
                    fg = Color.FromArgb(120, 255, 150);
                    barColor = Color.FromArgb(80, 200, 100);
                    icon = "✓";
                }
                else if (adim.Durum == StepStatus.Calisiyor || adim.Durum == StepStatus.EkSure)
                {
                    bg = Color.FromArgb(30, 70, 50);
                    fg = Color.FromArgb(100, 255, 120);
                    barColor = Color.FromArgb(46, 200, 80);
                    icon = "●";
                }
                else if (adim.Durum == StepStatus.Durduruldu)
                {
                    bg = Color.FromArgb(70, 50, 25);
                    fg = Color.FromArgb(255, 200, 80);
                    barColor = Color.FromArgb(220, 170, 50);
                    icon = "❚❚";
                }
                else if (adim.Durum == StepStatus.Ariza)
                {
                    bg = Color.FromArgb(70, 30, 30);
                    fg = Color.FromArgb(255, 100, 100);
                    barColor = Color.FromArgb(220, 60, 60);
                    icon = "⚠";
                }
                else
                {
                    bg = Color.FromArgb(42, 46, 56);
                    fg = Color.FromArgb(140, 150, 170);
                    barColor = Color.FromArgb(60, 65, 80);
                    icon = (i + 1).ToString();
                }

                // Seçili adım vurgula
                bool secili = (i == _seciliAdimIdx);
                if (secili)
                {
                    bg = Color.FromArgb(50, 80, 120);
                    fg = Color.White;
                    barColor = Color.FromArgb(70, 180, 255);
                }

                // Kart paneli
                var pnlKart = new Panel
                {
                    Location = new Point(4, startY + i * (btnH + 3)),
                    Size = new Size(STEP_W - 8, btnH),
                    BackColor = bg,
                    Cursor = Cursors.Hand
                };

                // Sol kenar çubuğu (durum rengi)
                var bar = new Panel
                {
                    Location = new Point(0, 0),
                    Size = new Size(4, btnH),
                    BackColor = barColor
                };
                pnlKart.Controls.Add(bar);

                // Sıra numarası / ikon
                var lblNum = new Label
                {
                    Text = icon,
                    Location = new Point(8, 4),
                    Size = new Size(24, 20),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = fg,
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(lblNum);

                // Adım tip kısaltması
                string tipKisa = "";
                switch (adim.Tip)
                {
                    case StepType.Karistirma: tipKisa = "KAR"; break;
                    case StepType.Bekleme: tipKisa = "BEK"; break;
                    case StepType.LabNumune: tipKisa = "LAB"; break;
                    case StepType.HammaddeEkleme: tipKisa = "HMD"; break;
                    case StepType.ManuelOnay: tipKisa = "ONY"; break;
                    default: tipKisa = adim.Tip.ToString().Substring(0, Math.Min(3, adim.Tip.ToString().Length)).ToUpper(); break;
                }
                var lblTip = new Label
                {
                    Text = tipKisa,
                    Location = new Point(34, 4),
                    Size = new Size(STEP_W - 50, 16),
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(180, fg.R, fg.G, fg.B),
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(lblTip);

                // Açıklama
                string aciklama = adim.Kaynak == "LabRed" ? "↻ " + adim.Aciklama : adim.Aciklama;
                var lblAciklama = new Label
                {
                    Text = KisaltBaslik(aciklama, 22),
                    Location = new Point(8, 22),
                    Size = new Size(STEP_W - 24, 16),
                    Font = new Font("Segoe UI", 8F),
                    ForeColor = fg,
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(lblAciklama);

                // Süre bilgisi
                string sureBilgi = "";
                if (adim.HedefSureSn > 0)
                    sureBilgi = FormatSure(adim.KalanSureSn > 0 ? adim.KalanSureSn : adim.HedefSureSn);
                var lblSure = new Label
                {
                    Text = sureBilgi,
                    Location = new Point(8, 40),
                    Size = new Size(STEP_W - 24, 14),
                    Font = new Font("Consolas", 8F),
                    ForeColor = Color.FromArgb(120, 140, 170),
                    BackColor = Color.Transparent
                };
                pnlKart.Controls.Add(lblSure);

                // Tıklama
                Action click = () => AdimSec(capturedIdx);
                pnlKart.Click += (s, e) => click();
                foreach (Control child in pnlKart.Controls)
                    child.Click += (s, e) => click();

                // Kaynak etiketi
                if (adim.Kaynak == "LabRed")
                    lblAciklama.ForeColor = Color.FromArgb(255, 180, 80);

                _pnlAdimlar.Controls.Add(pnlKart);
            }

            _pnlAdimlar.ResumeLayout();
        }

        // ═══════════════════════════════════════════════════════════
        // ADIM SEÇİMİ → DETAY ALANI
        // ═══════════════════════════════════════════════════════════
        private void AdimSec(int idx)
        {
            if (_aktifBatch == null || idx < 0 || idx >= _aktifBatch.Adimlar.Count) return;

            _seciliAdimIdx = idx;
            var adim = _aktifBatch.Adimlar[idx];

            // Üst şeritte seçimi güncelle
            AdimlarGoster();

            // Detay alanı
            _pnlDetay.SuspendLayout();
            _pnlDetay.Controls.Clear();
            _pnlDetay.AutoScrollPosition = Point.Empty;

            // Footer
            _pnlFooter.Controls.Clear();
            BuildFooter(adim, idx);

            switch (adim.Tip)
            {
                case StepType.Karistirma:
                case StepType.Bekleme:
                    BuildKaristirmaDetay(adim);
                    break;
                case StepType.HammaddeEkleme:
                    BuildHammaddeDetay(adim);
                    break;
                case StepType.LabNumune:
                    BuildLabDetay(adim);
                    break;
                default:
                    BuildManuelDetay(adim);
                    break;
            }

            _pnlDetay.ResumeLayout();
        }

        // ═══════════════════════════════════════════════════════════
        // FOOTER (aksiyon butonları)
        // ═══════════════════════════════════════════════════════════
        private void BuildFooter(BatchStep adim, int idx)
        {
            int centerW = _pnlFooter.Width;

            // Batch iptal
            var btnIptal = new Button
            {
                Text = "İPTAL",
                Location = new Point(10, 12),
                Size = new Size(100, 46),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(200, 60, 60),
                BackColor = Color.FromArgb(255, 235, 235),
                FlatStyle = FlatStyle.Flat
            };
            btnIptal.FlatAppearance.BorderColor = Color.FromArgb(200, 180, 180);
            btnIptal.Click += BtnBatchIptal_Click;
            _pnlFooter.Controls.Add(btnIptal);

            // Makine transferi
            var btnTransfer = new Button
            {
                Text = "↔ TRANSFER",
                Location = new Point(120, 12),
                Size = new Size(130, 46),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 150),
                BackColor = Color.FromArgb(235, 235, 255),
                FlatStyle = FlatStyle.Flat
            };
            btnTransfer.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 220);
            btnTransfer.Click += BtnMakinaTransfer_Click;
            _pnlFooter.Controls.Add(btnTransfer);

            // Batch beklet
            if (_aktifBatch.Durum == BatchDurum.Uretimde)
            {
                var btnBeklet = new Button
                {
                    Text = "❚❚ BEKLET",
                    Location = new Point(260, 12),
                    Size = new Size(120, 46),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(150, 100, 20),
                    BackColor = Color.FromArgb(255, 245, 220),
                    FlatStyle = FlatStyle.Flat
                };
                btnBeklet.FlatAppearance.BorderColor = Color.FromArgb(220, 200, 150);
                btnBeklet.Click += (s, e) =>
                {
                    _tmrKaristirma.Stop();
                    _batchSvc.BatchBeklet(_aktifBatch);
                    MakinaListesiGuncelle();
                    AdimSec(_seciliAdimIdx);
                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "BATCH_BEKLET", _aktifBatch.Id);
                };
                _pnlFooter.Controls.Add(btnBeklet);
            }
            else if (_aktifBatch.Durum == BatchDurum.Beklemede)
            {
                var btnDevam = new Button
                {
                    Text = "▶ DEVAM",
                    Location = new Point(260, 12),
                    Size = new Size(120, 46),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(46, 160, 67),
                    FlatStyle = FlatStyle.Flat
                };
                btnDevam.FlatAppearance.BorderSize = 0;
                btnDevam.Click += (s, e) =>
                {
                    _batchSvc.BatchBaslat(_aktifBatch);
                    MakinaListesiGuncelle();
                    AdimSec(_seciliAdimIdx);
                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "BATCH_DEVAM", _aktifBatch.Id);
                };
                _pnlFooter.Controls.Add(btnDevam);
            }

            // Tamamla (son adım tamamlandıysa)
            if (_aktifBatch.TumAdimlarTamamlandi)
            {
                var btnTamamla = new Button
                {
                    Text = "✓ ÜRETİMİ TAMAMLA",
                    Location = new Point(centerW - 260, 12),
                    Size = new Size(250, 46),
                    Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(30, 90, 160),
                    FlatStyle = FlatStyle.Flat
                };
                btnTamamla.FlatAppearance.BorderSize = 0;
                btnTamamla.Click += BtnUretimTamamla_Click;
                _pnlFooter.Controls.Add(btnTamamla);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // KARIŞTIRMA / BEKLEME DETAY
        // ═══════════════════════════════════════════════════════════
        private void BuildKaristirmaDetay(BatchStep adim)
        {
            int cx = _pnlDetay.Width / 2;
            bool tamamlandi = adim.Durum == StepStatus.Tamamlandi;

            // Başlık
            var lblBaslik = new Label
            {
                Text = "ADIM " + adim.AdimNo + " — " +
                    (adim.Tip == StepType.Karistirma ? "KARIŞTIRMA" : "BEKLEME"),
                Location = new Point(20, 10),
                Size = new Size(_pnlDetay.Width - 40, 30),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160)
            };
            if (adim.Kaynak == "LabRed")
            {
                lblBaslik.Text += " (Lab Red Sonrası)";
                lblBaslik.ForeColor = Color.FromArgb(200, 100, 20);
            }
            _pnlDetay.Controls.Add(lblBaslik);

            if (tamamlandi)
            {
                var lblOk = new Label
                {
                    Text = string.Format("✓ Tamamlandı — Gerçek: {0}sn, Duruş: {1}sn, Ek süre: {2}sn",
                        adim.GercekCalismaSn, adim.ToplamDurusSn, adim.ToplamEkSureSn),
                    Location = new Point(20, 48),
                    Size = new Size(_pnlDetay.Width - 40, 28),
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(46, 160, 67)
                };
                _pnlDetay.Controls.Add(lblOk);
                return;
            }

            // Büyük süre göstergesi
            var lblSure = new Label
            {
                Text = FormatSure(adim.KalanSureSn),
                Location = new Point(cx - 180, 55),
                Size = new Size(360, 100),
                Font = new Font("Consolas", 56F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 30, 35),
                TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(245, 245, 250),
                BorderStyle = BorderStyle.FixedSingle,
                Tag = "lblSure"
            };
            _pnlDetay.Controls.Add(lblSure);

            // Bilgi satırı
            string hizText = adim.HedefHiz.HasValue ? "Hız: " + adim.HedefHiz.Value.ToString("0.0") : "";
            int toplamSure = adim.HedefSureSn + adim.ToplamEkSureSn;
            var lblBilgi = new Label
            {
                Text = hizText + "   |   Hedef: " + (adim.HedefSureSn / 60) + " dk" +
                    (adim.ToplamEkSureSn > 0 ? " + Ek: " + (adim.ToplamEkSureSn / 60) + " dk" : ""),
                Location = new Point(cx - 200, 165),
                Size = new Size(400, 24),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlDetay.Controls.Add(lblBilgi);

            // Progress bar
            var prg = new ProgressBar
            {
                Location = new Point(40, 200),
                Size = new Size(_pnlDetay.Width - 80, 22),
                Minimum = 0,
                Maximum = Math.Max(1, toplamSure),
                Value = Math.Min(adim.GercekCalismaSn, Math.Max(1, toplamSure)),
                Tag = "prgKaristirma"
            };
            _pnlDetay.Controls.Add(prg);

            // Durum satırı
            string durumText = adim.Durum == StepStatus.Calisiyor ? "ÇALIŞIYOR..."
                : adim.Durum == StepStatus.Durduruldu ? "DURDURULDU"
                : adim.Durum == StepStatus.EkSure ? "EK SÜRE VERİLDİ"
                : "Başlatmak için butona basın";
            Color durumRenk = adim.Durum == StepStatus.Calisiyor ? Color.FromArgb(46, 160, 67)
                : adim.Durum == StepStatus.Durduruldu ? Color.FromArgb(230, 130, 50)
                : Color.FromArgb(100, 100, 110);

            var lblDurum = new Label
            {
                Text = durumText,
                Location = new Point(40, 228),
                Size = new Size(_pnlDetay.Width - 80, 22),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = durumRenk,
                TextAlign = ContentAlignment.MiddleCenter,
                Tag = "lblKDurum"
            };
            _pnlDetay.Controls.Add(lblDurum);

            // Butonlar
            bool calisiyor = adim.Durum == StepStatus.Calisiyor || adim.Durum == StepStatus.EkSure;

            var btnBaslat = new Button
            {
                Text = calisiyor ? "ÇALIŞIYOR" :
                    (adim.Durum == StepStatus.Durduruldu ? "▶ DEVAM" : "▶ BAŞLAT"),
                Location = new Point(cx - 310, 270),
                Size = new Size(180, 55),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat,
                Enabled = !calisiyor,
                Tag = "btnKBaslat"
            };
            btnBaslat.FlatAppearance.BorderSize = 0;

            var btnDurdur = new Button
            {
                Text = "❚❚ DURDUR",
                Location = new Point(cx - 120, 270),
                Size = new Size(140, 55),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(230, 130, 50),
                FlatStyle = FlatStyle.Flat,
                Enabled = calisiyor,
                Tag = "btnKDurdur"
            };
            btnDurdur.FlatAppearance.BorderSize = 0;

            var btnEkSure = new Button
            {
                Text = "+/- SÜRE",
                Location = new Point(cx + 30, 270),
                Size = new Size(130, 55),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40),
                BackColor = Color.FromArgb(255, 230, 150),
                FlatStyle = FlatStyle.Flat,
                Tag = "btnEkSure"
            };
            btnEkSure.FlatAppearance.BorderSize = 0;

            var btnOnayla = new Button
            {
                Text = "✓ TAMAMLA",
                Location = new Point(cx + 170, 270),
                Size = new Size(140, 55),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(100, 100, 110),
                FlatStyle = FlatStyle.Flat,
                Enabled = false,
                Tag = "btnAdimOnayla"
            };
            btnOnayla.FlatAppearance.BorderSize = 0;

            // BAŞLAT
            btnBaslat.Click += (s, e) =>
            {
                // PLC'ye yaz: motor AÇ
                PlcWriteCoil(GetMakinaRunCoil(), true);

                if (adim.Durum == StepStatus.Bekliyor)
                {
                    adim.Durum = StepStatus.Calisiyor;
                    adim.BaslamaZamani = DateTime.Now;
                    adim.Operator = OperatorManager.AktifOperator;
                    _batchSvc.AdimDurumGuncelle(adim);

                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "ADIM_BASLAT",
                        "Adım " + adim.AdimNo + " " + adim.Aciklama);
                    CameraService.FotoCek("ADIM_BASLAT", _aktifBatch.Id + "_A" + adim.AdimNo);
                }
                else if (adim.Durum == StepStatus.Durduruldu)
                {
                    // Son duruşu kapat
                    if (adim.Duruslar.Count > 0)
                    {
                        var sonDurus = adim.Duruslar[adim.Duruslar.Count - 1];
                        if (!sonDurus.Bitis.HasValue)
                        {
                            sonDurus.Bitis = DateTime.Now;
                            adim.ToplamDurusSn += sonDurus.SureSn;
                        }
                    }
                    adim.Durum = StepStatus.Calisiyor;
                    _batchSvc.AdimDurumGuncelle(adim);
                }

                _timerAdim = adim;
                _tmrKaristirma.Start();

                btnBaslat.Enabled = false;
                btnBaslat.Text = "ÇALIŞIYOR";
                btnDurdur.Enabled = true;
                lblDurum.Text = "ÇALIŞIYOR...";
                lblDurum.ForeColor = Color.FromArgb(46, 160, 67);
            };

            // DURDUR
            btnDurdur.Click += (s, e) =>
            {
                _tmrKaristirma.Stop();

                // PLC'ye yaz: motor KAPAT
                PlcWriteCoil(GetMakinaRunCoil(), false);

                // Duruş sebebi sor
                using (var dlg = new FrmDurusReason())
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        var durus = new StopRecord
                        {
                            Baslangic = DateTime.Now,
                            Sebep = dlg.SelectedReason,
                            Aciklama = dlg.Aciklama
                        };
                        _batchSvc.DurusEkle(adim, durus);

                        adim.Durum = StepStatus.Durduruldu;
                        _batchSvc.AdimDurumGuncelle(adim);

                        _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "DURUS",
                            "Adım " + adim.AdimNo + " " + dlg.SelectedReason + " " + dlg.Aciklama);
                        CameraService.FotoCek("DURUS", _aktifBatch.Id + "_A" + adim.AdimNo);

                        btnBaslat.Enabled = true;
                        btnBaslat.Text = "▶ DEVAM";
                        btnDurdur.Enabled = false;
                        lblDurum.Text = "DURDURULDU — " + dlg.SelectedReason;
                        lblDurum.ForeColor = Color.FromArgb(230, 130, 50);
                    }
                    else
                    {
                        // İptal edildiyse motor ve timer devam
                        PlcWriteCoil(GetMakinaRunCoil(), true);
                        _tmrKaristirma.Start();
                    }
                }
            };

            // EK SÜRE / SÜRE DÜŞÜR
            btnEkSure.Click += (s, e) =>
            {
                using (var dlg = new FrmEkSure(adim.KalanSureSn))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        var ek = new ExtendedTimeRecord
                        {
                            Zaman = DateTime.Now,
                            EklenenSn = dlg.SaniyeEklenecek,
                            Sebep = dlg.Sebep
                        };
                        _batchSvc.EkSureEkle(adim, ek);

                        // UI güncelle
                        lblSure.Text = FormatSure(adim.KalanSureSn);
                        int topSure = adim.HedefSureSn + adim.ToplamEkSureSn;
                        prg.Maximum = Math.Max(1, topSure);

                        string ekBilgi = adim.ToplamEkSureSn >= 0
                            ? " + Ek: " + (adim.ToplamEkSureSn / 60) + " dk"
                            : " - Düşürme: " + (Math.Abs(adim.ToplamEkSureSn) / 60) + " dk";
                        lblBilgi.Text = hizText + "   |   Hedef: " + (adim.HedefSureSn / 60) + " dk" + ekBilgi;

                        string logIslem = dlg.SaniyeEklenecek >= 0 ? "EK_SURE" : "SURE_DUSUR";
                        _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, logIslem,
                            "Adım " + adim.AdimNo + " " + (dlg.SaniyeEklenecek >= 0 ? "+" : "") +
                            dlg.SaniyeEklenecek + "sn " + dlg.Sebep);

                        // Süre düşürme ile kalan 0'a düştüyse tamamla butonunu aktif et
                        if (adim.KalanSureSn <= 0 && adim.Durum == StepStatus.Calisiyor)
                        {
                            _tmrKaristirma.Stop();
                            PlcWriteCoil(GetMakinaRunCoil(), false);
                            adim.Durum = StepStatus.Tamamlandi;
                            _batchSvc.AdimDurumGuncelle(adim);
                            btnOnayla.Enabled = true;
                        }

                        // Timer durdurulduysa enable tekrar
                        if (adim.Durum == StepStatus.Durduruldu)
                            btnOnayla.Enabled = false;
                    }
                }
            };

            // TAMAMLA
            btnOnayla.Click += (s, e) =>
            {
                AdimTamamla(adim);
            };

            // MANUEL TAMAMLA — makine çalıştı ama bilgisayar izlemedi senaryosu
            var btnManuel = new Button
            {
                Text = "MANUEL TAMAMLA",
                Location = new Point(cx - 310, 335),
                Size = new Size(620, 40),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(130, 100, 160),
                FlatStyle = FlatStyle.Flat,
                Tag = "btnManuelTamamla"
            };
            btnManuel.FlatAppearance.BorderSize = 0;
            btnManuel.Click += (s, e) => ManuelTamamlaDiyalog(adim);

            _pnlDetay.Controls.AddRange(new Control[] { btnBaslat, btnDurdur, btnEkSure, btnOnayla, btnManuel });

            // Duruş geçmişi (varsa)
            if (adim.Duruslar.Count > 0 || adim.EkSureler.Count > 0)
            {
                int y = 390;
                var lblGecmis = new Label
                {
                    Text = "Kayıtlar: " + adim.Duruslar.Count + " duruş, " + adim.EkSureler.Count + " ek süre",
                    Location = new Point(40, y),
                    Size = new Size(_pnlDetay.Width - 80, 22),
                    Font = new Font("Segoe UI", 9F),
                    ForeColor = Color.FromArgb(120, 120, 130)
                };
                _pnlDetay.Controls.Add(lblGecmis);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // HAMMADDE EKLEME DETAY
        // ═══════════════════════════════════════════════════════════
        private void BuildHammaddeDetay(BatchStep adim)
        {
            bool tamamlandi = adim.Durum == StepStatus.Tamamlandi;

            var lblBaslik = new Label
            {
                Text = "ADIM " + adim.AdimNo + " — HAMMADDE YÜKLEME",
                Location = new Point(20, 10),
                Size = new Size(_pnlDetay.Width - 40, 30),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160)
            };
            _pnlDetay.Controls.Add(lblBaslik);

            if (tamamlandi)
            {
                string onayTxt = adim.KismiOnay
                    ? "✓ Kısmi onay ile tamamlandı"
                    : "✓ Tüm hammaddeler yüklendi";
                var lblOk = new Label
                {
                    Text = onayTxt,
                    Location = new Point(20, 44),
                    Size = new Size(_pnlDetay.Width - 40, 28),
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(46, 160, 67)
                };
                _pnlDetay.Controls.Add(lblOk);
                return;
            }

            // Aciklama
            var lblAciklama = new Label
            {
                Text = adim.Aciklama ?? "",
                Location = new Point(20, 44),
                Size = new Size(_pnlDetay.Width - 40, 22),
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.FromArgb(80, 80, 90)
            };
            _pnlDetay.Controls.Add(lblAciklama);

            // İlgili hammaddeler
            var siraNolar = adim.GetHammaddeSiraNoListesi();
            var hammaddeler = new List<RawMaterial>();
            if (siraNolar.Count > 0)
            {
                foreach (var sn in siraNolar)
                {
                    var hm = _aktifBatch.Hammaddeler.Find(h => h.SiraNo == sn);
                    if (hm != null) hammaddeler.Add(hm);
                }
            }
            else
            {
                hammaddeler.AddRange(_aktifBatch.Hammaddeler);
            }

            int done = hammaddeler.Count(h => h.Yuklendi);
            var lblDurum = new Label
            {
                Text = string.Format("{0} / {1} hammadde yüklendi", done, hammaddeler.Count),
                Location = new Point(20, 70),
                Size = new Size(_pnlDetay.Width - 40, 26),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = done == hammaddeler.Count
                    ? Color.FromArgb(20, 130, 40) : Color.FromArgb(200, 120, 20),
                Tag = "lblHmDurum"
            };
            _pnlDetay.Controls.Add(lblDurum);

            // Kart listesi
            Color[] temaRenkler = {
                Color.FromArgb(30, 90, 160), Color.FromArgb(200, 100, 30),
                Color.FromArgb(40, 120, 80), Color.FromArgb(120, 60, 150)
            };
            Color tema = temaRenkler[(_seciliMakina.Id - 1) % temaRenkler.Length];

            var flp = new FlowLayoutPanel
            {
                Location = new Point(10, 100),
                Size = new Size(_pnlDetay.Width - 20, _pnlDetay.Height - 160),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(248, 248, 252),
                Padding = new Padding(4)
            };

            int kartW = flp.Width - 30;
            foreach (var hm in hammaddeler)
            {
                var kart = new HammaddeKart(hm, tema) { Width = kartW };

                kart.CardClicked += (s, e) =>
                {
                    using (var dlg = new FrmHammaddeYukle(hm, tema))
                    {
                        if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Updated)
                        {
                            kart.Refresh(hm);
                            HammaddeListesiGuncelle();

                            int d = hammaddeler.Count(h => h.Yuklendi);
                            lblDurum.Text = string.Format("{0} / {1} hammadde yüklendi", d, hammaddeler.Count);
                            lblDurum.ForeColor = d == hammaddeler.Count
                                ? Color.FromArgb(20, 130, 40) : Color.FromArgb(200, 120, 20);
                        }
                    }
                };

                flp.Controls.Add(kart);
            }
            _pnlDetay.Controls.Add(flp);

            // Onay butonları
            int btnY = _pnlDetay.Height - 55;

            // Lot zorunluluğu config'den kontrol
            bool lotZorunlu = AppSettings.LotGirisiZorunlu;
            bool tumYuklendi = done == hammaddeler.Count;
            string btnText = tumYuklendi ? "✓ ADIMI TAMAMLA"
                           : lotZorunlu  ? "✓ KISMİ ONAYLA VE İLERLE"
                                         : "✓ ADIMI TAMAMLA";
            Color btnColor = (tumYuklendi || !lotZorunlu)
                ? Color.FromArgb(46, 160, 67) : Color.FromArgb(200, 150, 30);

            var btnOnayla = new Button
            {
                Text = btnText,
                Location = new Point(_pnlDetay.Width - 310, btnY),
                Size = new Size(290, 45),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = btnColor,
                FlatStyle = FlatStyle.Flat
            };
            btnOnayla.FlatAppearance.BorderSize = 0;
            btnOnayla.Click += (s, e) =>
            {
                int d = hammaddeler.Count(h => h.Yuklendi);
                if (AppSettings.LotGirisiZorunlu && d < hammaddeler.Count)
                {
                    var r = MessageBox.Show(
                        "Tüm hammaddeler yüklenmedi. Kısmi onay ile devam etmek istiyor musunuz?",
                        "Kısmi Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                    if (r != DialogResult.Yes) return;
                    adim.KismiOnay = true;
                }

                adim.Operator = OperatorManager.AktifOperator;
                AdimTamamla(adim);
            };
            _pnlDetay.Controls.Add(btnOnayla);

            // Manuel tamamla (tamamlanmadıysa)
            if (!tamamlandi)
            {
                var btnManuelH = new Button
                {
                    Text = "MANUEL TAMAMLA",
                    Location = new Point(20, btnY),
                    Size = new Size(200, 45),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(130, 100, 160),
                    FlatStyle = FlatStyle.Flat
                };
                btnManuelH.FlatAppearance.BorderSize = 0;
                btnManuelH.Click += (s, e) => ManuelTamamlaDiyalog(adim);
                _pnlDetay.Controls.Add(btnManuelH);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // LAB NUMUNE DETAY
        // ═══════════════════════════════════════════════════════════
        private void BuildLabDetay(BatchStep adim)
        {
            bool tamamlandi = adim.Durum == StepStatus.Tamamlandi;
            int cx = _pnlDetay.Width / 2;

            var lblBaslik = new Label
            {
                Text = "ADIM " + adim.AdimNo + " — LAB NUMUNESİ",
                Location = new Point(20, 10),
                Size = new Size(_pnlDetay.Width - 40, 30),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(130, 60, 180)
            };
            _pnlDetay.Controls.Add(lblBaslik);

            if (tamamlandi)
            {
                var lblOk = new Label
                {
                    Text = "✓ Lab onayı verildi",
                    Location = new Point(20, 48),
                    Size = new Size(_pnlDetay.Width - 40, 28),
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(46, 160, 67)
                };
                _pnlDetay.Controls.Add(lblOk);
                return;
            }

            var lblInfo = new Label
            {
                Text = "Lab numunesi alınız. Sonuç geldiğinde onay veya red seçiniz.",
                Location = new Point(cx - 280, 50),
                Size = new Size(560, 30),
                Font = new Font("Segoe UI", 13F),
                ForeColor = Color.FromArgb(60, 60, 70),
                TextAlign = ContentAlignment.MiddleCenter
            };
            _pnlDetay.Controls.Add(lblInfo);

            // Not alanı
            var txtNot = new TextBox
            {
                Location = new Point(cx - 250, 100),
                Size = new Size(500, 70),
                Font = new Font("Segoe UI", 11F),
                Multiline = true,
                Text = ""
            };
            _pnlDetay.Controls.Add(txtNot);
            SpeechHelper.MikrofonEkle(txtNot, true, _pnlDetay);

            // ONAYLA butonu
            var btnOnay = new Button
            {
                Text = "✓ LAB ONAYI",
                Location = new Point(cx - 250, 190),
                Size = new Size(240, 55),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            btnOnay.FlatAppearance.BorderSize = 0;
            btnOnay.Click += (s, e) =>
            {
                var lab = new LabResult
                {
                    BatchStepId = adim.Id,
                    BatchId = _aktifBatch.Id,
                    NumuneNo = 1,
                    Sonuc = LabSonuc.Onaylandi,
                    Notlar = txtNot.Text.Trim(),
                    Operator = OperatorManager.AktifOperator,
                    SonucZamani = DateTime.Now
                };
                _batchSvc.LabSonucKaydet(lab);

                _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "LAB_ONAY",
                    "Adım " + adim.AdimNo + " Lab onayı. " + txtNot.Text.Trim());
                CameraService.FotoCek("LAB_ONAY", _aktifBatch.Id + "_A" + adim.AdimNo);

                AdimTamamla(adim);
            };

            // RED butonu
            var btnRed = new Button
            {
                Text = "✕ LAB RED",
                Location = new Point(cx + 10, 190),
                Size = new Size(240, 55),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(200, 50, 50),
                FlatStyle = FlatStyle.Flat
            };
            btnRed.FlatAppearance.BorderSize = 0;
            btnRed.Click += (s, e) =>
            {
                // Ek karıştırma süresi sor
                using (var dlg = new FrmEkSure(0))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        var lab = new LabResult
                        {
                            BatchStepId = adim.Id,
                            BatchId = _aktifBatch.Id,
                            NumuneNo = 1,
                            Sonuc = LabSonuc.Red,
                            Notlar = txtNot.Text.Trim(),
                            Operator = OperatorManager.AktifOperator,
                            SonucZamani = DateTime.Now
                        };
                        _batchSvc.LabSonucKaydet(lab);

                        // Lab red sonrası ek karıştırma adımı + yeni lab adımı ekle
                        int yeniAdimNo = adim.AdimNo + 1;
                        _batchSvc.LabRedAdimEkle(_aktifBatch, yeniAdimNo,
                            "Lab Red — Ek Karıştırma (" + dlg.Sebep + ")",
                            dlg.SaniyeEklenecek,
                            _aktifBatch.Adimlar.FirstOrDefault(a =>
                                a.Tip == StepType.Karistirma)?.HedefHiz);

                        // Yeni lab adımı da ekle (BatchService üzerinden)
                        _batchSvc.LabRedAdimEkle(_aktifBatch, yeniAdimNo + 1,
                            "Tekrar Lab Numunesi", 0, null);

                        _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "LAB_RED",
                            "Adım " + adim.AdimNo + " Lab red. Ek karıştırma: " +
                            dlg.SaniyeEklenecek + "sn. " + dlg.Sebep);
                        CameraService.FotoCek("LAB_RED", _aktifBatch.Id + "_A" + adim.AdimNo);

                        // Mevcut lab adımını tamamla ve yeni karıştırma adımına geç
                        AdimTamamla(adim);
                    }
                }
            };

            _pnlDetay.Controls.Add(btnOnay);
            _pnlDetay.Controls.Add(btnRed);

            // Manuel tamamla (tamamlanmadıysa)
            if (!tamamlandi)
            {
                var btnManuelL = new Button
                {
                    Text = "MANUEL TAMAMLA",
                    Location = new Point(cx - 250, 260),
                    Size = new Size(200, 45),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(130, 100, 160),
                    FlatStyle = FlatStyle.Flat
                };
                btnManuelL.FlatAppearance.BorderSize = 0;
                btnManuelL.Click += (s, e) => ManuelTamamlaDiyalog(adim);
                _pnlDetay.Controls.Add(btnManuelL);
            }
        }

        // ═══════════════════════════════════════════════════════════
        // MANUEL ONAY DETAY
        // ═══════════════════════════════════════════════════════════
        private void BuildManuelDetay(BatchStep adim)
        {
            bool tamamlandi = adim.Durum == StepStatus.Tamamlandi;

            var lblBaslik = new Label
            {
                Text = "ADIM " + adim.AdimNo + " — " + (adim.Aciklama ?? "MANUEL ONAY"),
                Location = new Point(20, 10),
                Size = new Size(_pnlDetay.Width - 40, 30),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 90, 160)
            };
            _pnlDetay.Controls.Add(lblBaslik);

            if (tamamlandi)
            {
                var lblOk = new Label
                {
                    Text = "✓ Tamamlandı",
                    Location = new Point(20, 50),
                    Size = new Size(_pnlDetay.Width - 40, 28),
                    Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(46, 160, 67)
                };
                _pnlDetay.Controls.Add(lblOk);
                return;
            }

            var btnOnay = new Button
            {
                Text = "✓ ONAYLA VE İLERLE",
                Location = new Point((_pnlDetay.Width - 360) / 2, 100),
                Size = new Size(360, 60),
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            btnOnay.FlatAppearance.BorderSize = 0;
            btnOnay.Click += (s, e) =>
            {
                adim.Operator = OperatorManager.AktifOperator;
                AdimTamamla(adim);
            };
            _pnlDetay.Controls.Add(btnOnay);
        }

        // ═══════════════════════════════════════════════════════════
        // SAĞ PANEL — HAMMADDE LİSTESİ
        // ═══════════════════════════════════════════════════════════
        private void HammaddeListesiGuncelle()
        {
            _flpHammaddeler.SuspendLayout();
            _flpHammaddeler.Controls.Clear();

            if (_aktifBatch == null || _aktifBatch.Hammaddeler.Count == 0)
            {
                _flpHammaddeler.ResumeLayout();
                return;
            }

            Color[] temaRenkler = {
                Color.FromArgb(30, 90, 160), Color.FromArgb(200, 100, 30),
                Color.FromArgb(40, 120, 80), Color.FromArgb(120, 60, 150)
            };
            Color tema = temaRenkler[(_seciliMakina.Id - 1) % temaRenkler.Length];

            foreach (var hm in _aktifBatch.Hammaddeler)
            {
                var miniKart = CreateMiniHammaddeKart(hm, tema);
                _flpHammaddeler.Controls.Add(miniKart);
            }

            _flpHammaddeler.ResumeLayout();
        }

        private Panel CreateMiniHammaddeKart(RawMaterial hm, Color tema)
        {
            Color bg, fgIcon;
            string icon;

            if (hm.Yuklendi)
            {
                bg = Color.FromArgb(232, 248, 233);
                fgIcon = Color.FromArgb(46, 160, 67);
                icon = "✓";
            }
            else if (hm.Lotlar.Count > 0)
            {
                bg = Color.FromArgb(255, 248, 225);
                fgIcon = Color.FromArgb(200, 160, 40);
                icon = "◐";
            }
            else
            {
                bg = Color.White;
                fgIcon = Color.FromArgb(150, 150, 160);
                icon = "○";
            }

            var pnl = new Panel
            {
                Size = new Size(RIGHT_W - 16, 50),
                Margin = new Padding(2),
                BackColor = bg,
                Cursor = Cursors.Hand
            };

            var lblIcon = new Label
            {
                Text = icon,
                Location = new Point(4, 4),
                Size = new Size(30, 42),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = fgIcon,
                TextAlign = ContentAlignment.MiddleCenter
            };

            var lblAd = new Label
            {
                Text = hm.SiraNo + ". " + hm.Ad,
                Location = new Point(36, 4),
                Size = new Size(RIGHT_W - 60, 22),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 50),
                BackColor = Color.Transparent
            };

            var lblMiktar = new Label
            {
                Text = hm.YuklenenToplamKg.ToString("0.#") + " / " + hm.MiktarKg.ToString("0.#") + " kg",
                Location = new Point(36, 26),
                Size = new Size(RIGHT_W - 60, 18),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(80, 80, 90),
                BackColor = Color.Transparent
            };

            pnl.Controls.Add(lblIcon);
            pnl.Controls.Add(lblAd);
            pnl.Controls.Add(lblMiktar);

            // Tıklayınca hammadde yükleme dialogu
            Action click = () =>
            {
                using (var dlg = new FrmHammaddeYukle(hm, tema))
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Updated)
                    {
                        HammaddeListesiGuncelle();
                        // Eğer aktif adım hammadde yüklemeyse onu da tazele
                        if (_seciliAdimIdx >= 0 && _aktifBatch.Adimlar[_seciliAdimIdx].Tip == StepType.HammaddeEkleme)
                            AdimSec(_seciliAdimIdx);
                    }
                }
            };

            pnl.Click += (s, e) => click();
            lblIcon.Click += (s, e) => click();
            lblAd.Click += (s, e) => click();
            lblMiktar.Click += (s, e) => click();

            return pnl;
        }

        // ═══════════════════════════════════════════════════════════
        // ADIM TAMAMLAMA
        // ═══════════════════════════════════════════════════════════
        /// <summary>
        /// Manuel tamamla diyaloğu — operatör açıklama girip herhangi bir adımı tamamlar.
        /// Makine çalıştı ama bilgisayar izlemedi, ya da batch dışarıda bitti senaryosu.
        /// </summary>
        private void ManuelTamamlaDiyalog(BatchStep adim)
        {
            using (var dlg = new Form())
            {
                dlg.Text = "Manuel Tamamla — Adım " + adim.AdimNo;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.ClientSize = new Size(460, 280);
                dlg.Font = new Font("Segoe UI", 10F);
                dlg.BackColor = Color.White;

                var lblUyari = new Label
                {
                    Text = "Bu adım manuel olarak tamamlanacak.\nLog kayıtlarında \"MANUEL\" olarak işaretlenir.",
                    Location = new Point(15, 15),
                    Size = new Size(430, 44),
                    Font = new Font("Segoe UI", 10F),
                    ForeColor = Color.FromArgb(130, 100, 160)
                };
                dlg.Controls.Add(lblUyari);

                var lblAck = new Label
                {
                    Text = "Açıklama (zorunlu):",
                    Location = new Point(15, 68),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                };
                dlg.Controls.Add(lblAck);

                var txtAck = new TextBox
                {
                    Location = new Point(15, 92),
                    Size = new Size(430, 80),
                    Multiline = true,
                    ScrollBars = ScrollBars.Vertical,
                    Font = new Font("Segoe UI", 11F),
                    Text = ""
                };
                dlg.Controls.Add(txtAck);
                SpeechHelper.MikrofonEkle(txtAck, true, dlg);

                var lblSure = new Label
                {
                    Text = "Gerçek çalışma süresi (dk, tahmini):",
                    Location = new Point(15, 185),
                    AutoSize = true
                };
                dlg.Controls.Add(lblSure);

                var numSure = new NumericUpDown
                {
                    Location = new Point(275, 182),
                    Size = new Size(80, 28),
                    Minimum = 0, Maximum = 9999,
                    Value = Math.Max(1, adim.HedefSureSn / 60),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold)
                };
                dlg.Controls.Add(numSure);

                var btnIptal = new Button
                {
                    Text = "İptal",
                    Location = new Point(230, 225),
                    Size = new Size(100, 40),
                    DialogResult = DialogResult.Cancel
                };

                var btnOk = new Button
                {
                    Text = "TAMAMLA",
                    Location = new Point(340, 225),
                    Size = new Size(105, 40),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(130, 100, 160),
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.OK
                };
                btnOk.FlatAppearance.BorderSize = 0;

                dlg.Controls.Add(btnIptal);
                dlg.Controls.Add(btnOk);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnIptal;

                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    string aciklama = txtAck.Text.Trim();
                    if (string.IsNullOrEmpty(aciklama))
                    {
                        MessageBox.Show("Manuel tamamlama için açıklama zorunludur.",
                            "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }

                    // Gerçek çalışma süresini kaydet
                    adim.GercekCalismaSn = (int)(numSure.Value * 60);
                    adim.KalanSureSn = 0;

                    AdimTamamla(adim, true, aciklama);
                }
            }
        }

        private void AdimTamamla(BatchStep adim, bool manuelMi = false, string manuelAciklama = null)
        {
            _tmrKaristirma.Stop();
            _timerAdim = null;

            // PLC'ye yaz: motor KAPAT (adım tamamlandı)
            if (adim.Tip == StepType.Karistirma)
                PlcWriteCoil(GetMakinaRunCoil(), false);

            adim.Durum = StepStatus.Tamamlandi;
            adim.BitisZamani = DateTime.Now;
            if (adim.Operator == null) adim.Operator = OperatorManager.AktifOperator;

            if (manuelMi)
            {
                adim.Kaynak = "Manuel";
                adim.Notlar = (adim.Notlar ?? "") + "[MANUEL] " + (manuelAciklama ?? "");
            }

            _batchSvc.AdimDurumGuncelle(adim);

            string logTip = manuelMi ? "ADIM_MANUEL_TAMAM" : "ADIM_TAMAM";
            string logDetay = manuelMi
                ? "Adım " + adim.AdimNo + " MANUEL tamamlandı: " + (manuelAciklama ?? "")
                : "Adım " + adim.AdimNo + " tamamlandı";
            _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, logTip, logDetay);

            // Sonraki tamamlanmamış adıma geç
            int sonrakiIdx = -1;
            for (int i = 0; i < _aktifBatch.Adimlar.Count; i++)
            {
                if (_aktifBatch.Adimlar[i].Durum != StepStatus.Tamamlandi)
                {
                    sonrakiIdx = i;
                    break;
                }
            }

            if (sonrakiIdx >= 0)
            {
                AdimSec(sonrakiIdx);
            }
            else
            {
                // Tüm adımlar tamamlandı
                AdimlarGoster();
                _pnlDetay.Controls.Clear();

                var lblTamam = new Label
                {
                    Text = "✓ TÜM ADIMLAR TAMAMLANDI",
                    Location = new Point(20, 40),
                    Size = new Size(_pnlDetay.Width - 40, 40),
                    Font = new Font("Segoe UI", 20F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(46, 160, 67),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                _pnlDetay.Controls.Add(lblTamam);

                var lblInfo = new Label
                {
                    Text = "Dolum işlemine geçmek için alt kısımdaki 'ÜRETİMİ TAMAMLA' butonuna basın.",
                    Location = new Point(20, 90),
                    Size = new Size(_pnlDetay.Width - 40, 30),
                    Font = new Font("Segoe UI", 12F),
                    ForeColor = Color.FromArgb(80, 80, 90),
                    TextAlign = ContentAlignment.MiddleCenter
                };
                _pnlDetay.Controls.Add(lblInfo);

                // Footer güncelle
                _pnlFooter.Controls.Clear();
                BuildFooter(_aktifBatch.Adimlar.Last(), _aktifBatch.Adimlar.Count - 1);
            }

            HammaddeListesiGuncelle();
        }

        // ═══════════════════════════════════════════════════════════
        // TIMER
        // ═══════════════════════════════════════════════════════════
        private void TmrKaristirma_Tick(object sender, EventArgs e)
        {
            if (_timerAdim == null) return;

            _timerAdim.KalanSureSn--;
            _timerAdim.GercekCalismaSn++;

            // Her 5 saniyede DB'ye persist
            if (_timerAdim.GercekCalismaSn % 5 == 0)
                _batchSvc.KalanSureGuncelle(_timerAdim.Id, _timerAdim.KalanSureSn, _timerAdim.GercekCalismaSn);

            // UI güncelle
            Label lblSure = FindControl<Label>(_pnlDetay, "lblSure");
            ProgressBar prg = FindControl<ProgressBar>(_pnlDetay, "prgKaristirma");
            Label lblDurum = FindControl<Label>(_pnlDetay, "lblKDurum");
            Button btnBaslat = FindControl<Button>(_pnlDetay, "btnKBaslat");
            Button btnDurdur = FindControl<Button>(_pnlDetay, "btnKDurdur");
            Button btnOnayla = FindControl<Button>(_pnlDetay, "btnAdimOnayla");

            if (_timerAdim.KalanSureSn <= 0)
            {
                _timerAdim.KalanSureSn = 0;
                _tmrKaristirma.Stop();

                // PLC'ye yaz: motor KAPAT (süre doldu)
                PlcWriteCoil(GetMakinaRunCoil(), false);

                _batchSvc.KalanSureGuncelle(_timerAdim.Id, 0, _timerAdim.GercekCalismaSn);

                if (lblSure != null) lblSure.Text = "00:00";
                if (lblDurum != null)
                {
                    lblDurum.Text = "✓ SÜRE TAMAMLANDI — Onaylayın";
                    lblDurum.ForeColor = Color.FromArgb(46, 160, 67);
                }
                if (btnBaslat != null) btnBaslat.Enabled = false;
                if (btnDurdur != null) btnDurdur.Enabled = false;
                if (btnOnayla != null)
                {
                    btnOnayla.Enabled = true;
                    btnOnayla.BackColor = Color.FromArgb(46, 160, 67);
                }
            }
            else
            {
                if (lblSure != null) lblSure.Text = FormatSure(_timerAdim.KalanSureSn);
                int toplamSure = _timerAdim.HedefSureSn + _timerAdim.ToplamEkSureSn;
                if (prg != null && _timerAdim.GercekCalismaSn <= prg.Maximum)
                    prg.Value = _timerAdim.GercekCalismaSn;
            }
        }

        // ═══════════════════════════════════════════════════════════
        // BATCH İPTAL
        // ═══════════════════════════════════════════════════════════
        private void BtnBatchIptal_Click(object sender, EventArgs e)
        {
            if (_aktifBatch == null) return;

            string sebep = "";
            var result = MessageBox.Show(
                "Bu batch'i iptal etmek istediğinize emin misiniz?\n" + _aktifBatch.Id,
                "Batch İptal", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;

            _tmrKaristirma.Stop();
            // PLC'ye yaz: motor KAPAT (batch iptal)
            PlcWriteCoil(GetMakinaRunCoil(), false);

            _batchSvc.BatchIptal(_aktifBatch, "Operatör iptal — " + OperatorManager.AktifOperator);
            _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "BATCH_IPTAL", _aktifBatch.Id);
            CameraService.FotoCek("BATCH_IPTAL", _aktifBatch.Id);

            _aktifBatch = null;
            MakinaListesiGuncelle();
            MakinaSec(_seciliMakina);
        }

        // ═══════════════════════════════════════════════════════════
        // MAKİNA TRANSFERİ
        // ═══════════════════════════════════════════════════════════
        private void BtnMakinaTransfer_Click(object sender, EventArgs e)
        {
            if (_aktifBatch == null) return;

            // Boş makineleri listele
            var bosMakineler = _makineler.Where(m =>
                m.Id != _seciliMakina.Id && m.Durum == MachineDurum.Bos).ToList();

            if (bosMakineler.Count == 0)
            {
                MessageBox.Show("Transfer edilecek boş makine yok.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Basit makine seçim dialog
            using (var dlg = new Form())
            {
                dlg.Text = "Makine Transferi — " + _aktifBatch.Id;
                dlg.ClientSize = new Size(400, 280);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;

                var lblInfo = new Label
                {
                    Text = "Hedef makine seçin:",
                    Location = new Point(15, 15),
                    Size = new Size(370, 24),
                    Font = new Font("Segoe UI", 12F)
                };
                dlg.Controls.Add(lblInfo);

                var cmbMakine = new ComboBox
                {
                    Location = new Point(15, 45),
                    Size = new Size(370, 30),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 11F)
                };
                foreach (var m in bosMakineler)
                    cmbMakine.Items.Add(m.Ad + " (ID:" + m.Id + ")");
                if (cmbMakine.Items.Count > 0) cmbMakine.SelectedIndex = 0;
                dlg.Controls.Add(cmbMakine);

                var lblSebep = new Label
                {
                    Text = "Sebep:",
                    Location = new Point(15, 85),
                    AutoSize = true,
                    Font = new Font("Segoe UI", 10F)
                };
                dlg.Controls.Add(lblSebep);

                var cmbSebep = new ComboBox
                {
                    Location = new Point(15, 108),
                    Size = new Size(370, 28),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 10F)
                };
                cmbSebep.Items.AddRange(Enum.GetNames(typeof(TransferSebep)));
                cmbSebep.SelectedIndex = 0;
                dlg.Controls.Add(cmbSebep);

                var txtAck = new TextBox
                {
                    Location = new Point(15, 145),
                    Size = new Size(370, 50),
                    Multiline = true,
                    Font = new Font("Segoe UI", 10F),
                    Text = ""
                };
                dlg.Controls.Add(txtAck);
                SpeechHelper.MikrofonEkle(txtAck, true, dlg);

                var btnOk = new Button
                {
                    Text = "Transfer Et",
                    Location = new Point(200, 220),
                    Size = new Size(180, 40),
                    Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                    BackColor = Color.FromArgb(46, 120, 200),
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.OK
                };
                dlg.Controls.Add(btnOk);
                dlg.AcceptButton = btnOk;

                if (dlg.ShowDialog(this) == DialogResult.OK && cmbMakine.SelectedIndex >= 0)
                {
                    _tmrKaristirma.Stop();
                    var hedefMakine = bosMakineler[cmbMakine.SelectedIndex];
                    var sebep = (TransferSebep)Enum.Parse(typeof(TransferSebep), cmbSebep.SelectedItem.ToString());

                    _batchSvc.MakinaTransfer(_aktifBatch, hedefMakine.Id, sebep, txtAck.Text.Trim());

                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "MAKINA_TRANSFER",
                        _aktifBatch.Id + " → " + hedefMakine.Ad);
                    CameraService.FotoCek("MAKINA_TRANSFER", _aktifBatch.Id);

                    // Yeni makineye geç
                    _seciliMakina = hedefMakine;
                    MakinaListesiGuncelle();
                    MakinaSec(_seciliMakina);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        // ÜRETİM TAMAMLA → DOLUM
        // ═══════════════════════════════════════════════════════════
        private void BtnUretimTamamla_Click(object sender, EventArgs e)
        {
            if (_aktifBatch == null) return;

            var recipe = _recipeRepo.Getir(_aktifBatch.RecipeId);
            if (recipe == null) recipe = new Recipe { UrunAdi = _aktifBatch.RecipeId, ToplamKg = _aktifBatch.HedefKg };

            // Batch hedef kg ile dolum
            var tempRecipe = recipe.Clone();
            tempRecipe.ToplamKg = _aktifBatch.HedefKg;

            using (var dlg = new FrmDolum(tempRecipe))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Onaylandi)
                {
                    // Dolum toplamını hesapla
                    decimal dolumToplam = 0;
                    foreach (var d in dlg.Dolumlar)
                        dolumToplam += d.ToplamKg;

                    _batchSvc.UretilenKgGuncelle(_aktifBatch, dolumToplam);
                    _batchSvc.BatchTamamla(_aktifBatch);

                    string partBilgi = _aktifBatch.PartNo > 1
                        ? " (Part " + _aktifBatch.PartNo + ")" : "";

                    _logSvc.OlayYaz(_aktifBatch.RecipeId, _seciliMakina.Id, "BATCH_TAMAM",
                        _aktifBatch.Id + partBilgi + " tamamlandı. Dolum: " + dlg.Dolumlar.Count +
                        " satır, " + dolumToplam.ToString("0.000") + " kg");
                    CameraService.FotoCek("BATCH_TAMAM", _aktifBatch.Id);

                    // Kalan miktar kontrolü — Part 2 oluşturma teklifi
                    decimal kalanKg = _aktifBatch.HedefKg - dolumToplam;
                    if (kalanKg > 0.5m) // 0.5 kg'dan fazla kaldıysa
                    {
                        int sonrakiPart = _aktifBatch.PartNo + 1;
                        var cevap = MessageBox.Show(
                            string.Format(
                                "Hedef: {0} kg\nÜretilen: {1} kg\nKalan: {2} kg\n\n" +
                                "Kalan miktar için Part {3} oluşturulsun mu?\n" +
                                "Aynı iş emri ile devam edilecektir.",
                                _aktifBatch.HedefKg.ToString("0.000"),
                                dolumToplam.ToString("0.000"),
                                kalanKg.ToString("0.000"),
                                sonrakiPart),
                            "Kalan Ürün — Part " + sonrakiPart,
                            MessageBoxButtons.YesNo,
                            MessageBoxIcon.Question);

                        if (cevap == DialogResult.Yes)
                        {
                            try
                            {
                                var devamBatch = _batchSvc.DevamBatchOlustur(
                                    _aktifBatch, recipe, _seciliMakina.Id,
                                    kalanKg, OperatorManager.AktifOperator);

                                _logSvc.OlayYaz(recipe.Id, _seciliMakina.Id, "PART_OLUSTUR",
                                    string.Format("Part {0} oluşturuldu: {1} ({2} kg). Ana batch: {3}",
                                        devamBatch.PartNo, devamBatch.Id, kalanKg.ToString("0.000"),
                                        devamBatch.ParentBatchId));

                                MessageBox.Show(
                                    string.Format("Part {0} oluşturuldu!\n{1}\nMiktar: {2} kg\n\n" +
                                        "Makine listesinden batch'i başlatabilirsiniz.",
                                        devamBatch.PartNo, devamBatch.Id, kalanKg.ToString("0.000")),
                                    "Part " + devamBatch.PartNo, MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            catch (Exception ex)
                            {
                                MessageBox.Show("Part oluşturulurken hata: " + ex.Message,
                                    "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                    }
                    else
                    {
                        MessageBox.Show("Batch başarıyla tamamlandı!\n" + _aktifBatch.Id + partBilgi,
                            "Tamamlandı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }

                    _aktifBatch = null;
                    MakinaListesiGuncelle();
                    MakinaSec(_seciliMakina);
                }
            }
        }

        // ═══════════════════════════════════════════════════════════
        // GÖRÜNÜM GEÇİŞİ (Üretim / Loglar / Fotoğraflar)
        // ═══════════════════════════════════════════════════════════
        private void ViewGecis(ViewMode hedef)
        {
            if (_aktifView == hedef && hedef != ViewMode.Uretim)
            {
                // Aynı butona tekrar basıldıysa üretime dön
                hedef = ViewMode.Uretim;
            }

            _aktifView = hedef;

            if (hedef == ViewMode.Uretim)
            {
                // Normal üretim görünümüne dön
                _pnlAdimlar.Visible = true;
                _pnlFooter.Visible = true;
                _pnlRight.Visible = true;

                // Center panel'i normal konumuna geri getir
                int normalCenterW = this.Width - LEFT_W - STEP_W - RIGHT_W;
                _pnlCenter.Location = new Point(LEFT_W + STEP_W, 0);
                _pnlCenter.Size = new Size(normalCenterW, this.Height);

                // Detay alanını normal konumuna geri getir
                ResetDetayPanel();

                if (_seciliMakina != null)
                    MakinaSec(_seciliMakina);
                return;
            }

            // Adım paneli, footer ve sağ paneli gizle — center panel genişlesin
            _pnlAdimlar.Visible = false;
            _pnlFooter.Visible = false;
            _pnlRight.Visible = false;

            // Center panel'i genişlet (adım paneli ve sağ panel gizli)
            _pnlCenter.Location = new Point(LEFT_W, 0);
            _pnlCenter.Size = new Size(this.Width - LEFT_W, this.Height);

            // Header güncelle
            if (hedef == ViewMode.Baglanti)
            {
                _pnlHeader.BackColor = Color.FromArgb(30, 90, 160);
                _lblUrunAdi.Text = "PLC Bağlantı & Sensörler";
                _lblBatchInfo.Text = _bagliMi ? "● Bağlı" : "● Bağlı Değil";
                _lblBatchInfo.ForeColor = _bagliMi ? Color.LightGreen : Color.FromArgb(255, 150, 150);
            }
            else if (hedef == ViewMode.Loglar)
            {
                _pnlHeader.BackColor = Color.FromArgb(40, 80, 50);
                _lblUrunAdi.Text = "Log & Fotoğraf İzleme";
                _lblBatchInfo.Text = "Üretime dönmek için makine seçin veya butona tekrar basın";
            }

            // Detay alanını genişlet (adım barı ve footer gizli)
            _pnlDetay.Location = new Point(0, HEADER_H);
            _pnlDetay.Size = new Size(_pnlCenter.Width, _pnlCenter.Height - HEADER_H);

            _pnlDetay.Controls.Clear();

            if (hedef == ViewMode.Baglanti)
                BuildBaglantiPanel();
            else if (hedef == ViewMode.Loglar)
                BuildLogPanel();
        }

        // ═══════════════════════════════════════════════════════════
        // LOG İZLEME PANELİ (center panel içinde)
        // ═══════════════════════════════════════════════════════════
        private void BuildLogPanel()
        {
            string logDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RunLogs");
            string fotoDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Fotograflar");

            // Filtre satırı
            var pnlFiltre = new Panel
            {
                Dock = DockStyle.Top,
                Height = 48,
                BackColor = Color.FromArgb(240, 242, 245),
                Padding = new Padding(10, 8, 10, 8)
            };

            var lblBas = new Label { Text = "Başlangıç:", AutoSize = true, Location = new Point(8, 14) };
            var dtpBas = new DateTimePicker
            {
                Location = new Point(72, 10), Size = new Size(115, 23),
                Format = DateTimePickerFormat.Short, Value = DateTime.Today.AddDays(-7)
            };
            var lblBit = new Label { Text = "Bitiş:", AutoSize = true, Location = new Point(196, 14) };
            var dtpBit = new DateTimePicker
            {
                Location = new Point(234, 10), Size = new Size(115, 23),
                Format = DateTimePickerFormat.Short, Value = DateTime.Today
            };
            var lblTip = new Label { Text = "Tip:", AutoSize = true, Location = new Point(360, 14) };
            var cmbTip = new ComboBox
            {
                Location = new Point(390, 10), Size = new Size(95, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cmbTip.Items.AddRange(new object[] { "Olaylar", "RunLog", "Tümü" });
            cmbTip.SelectedIndex = 0;

            var lblAra = new Label { Text = "Ara:", AutoSize = true, Location = new Point(498, 14) };
            var txtAra = new TextBox { Location = new Point(528, 10), Size = new Size(140, 23) };

            var btnFiltre = new Button
            {
                Text = "Filtrele", Location = new Point(678, 8), Size = new Size(75, 30),
                BackColor = Color.FromArgb(30, 90, 160), ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            btnFiltre.FlatAppearance.BorderSize = 0;

            var lblSayac = new Label
            {
                Location = new Point(762, 14), AutoSize = true,
                ForeColor = Color.FromArgb(100, 110, 130), Tag = "lblLogSayac"
            };

            pnlFiltre.Controls.AddRange(new Control[] { lblBas, dtpBas, lblBit, dtpBit, lblTip, cmbTip, lblAra, txtAra, btnFiltre, lblSayac });

            // ── Sağ taraf: Fotoğraf önizleme paneli ──
            var pnlFoto = new Panel
            {
                Dock = DockStyle.Right,
                Width = 300,
                BackColor = Color.FromArgb(30, 32, 38),
                Padding = new Padding(8)
            };

            var lblFotoBaslik = new Label
            {
                Text = "📷 FOTOĞRAF",
                Dock = DockStyle.Top,
                Height = 30,
                ForeColor = Color.FromArgb(220, 180, 100),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter
            };

            var picOnizleme = new PictureBox
            {
                Location = new Point(8, 38),
                Size = new Size(284, 340),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.FromArgb(20, 22, 28)
            };

            var lblFotoBilgi = new Label
            {
                Location = new Point(8, 385),
                Size = new Size(284, 100),
                ForeColor = Color.FromArgb(180, 190, 210),
                Font = new Font("Segoe UI", 8.5F),
                TextAlign = ContentAlignment.TopLeft
            };

            var lblFotoYok = new Label
            {
                Location = new Point(8, 180),
                Size = new Size(284, 40),
                ForeColor = Color.FromArgb(120, 130, 150),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                TextAlign = ContentAlignment.MiddleCenter,
                Text = "Log satırı seçin..."
            };

            pnlFoto.Controls.Add(lblFotoBaslik);
            pnlFoto.Controls.Add(picOnizleme);
            pnlFoto.Controls.Add(lblFotoBilgi);
            pnlFoto.Controls.Add(lblFotoYok);

            // DataGridView
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true, AllowUserToAddRows = false, AllowUserToDeleteRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                BackgroundColor = Color.White, BorderStyle = BorderStyle.None,
                RowHeadersVisible = false, Font = new Font("Consolas", 9F),
                AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(245, 248, 252) }
            };
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(200, 220, 245);
            grid.DefaultCellStyle.SelectionForeColor = Color.Black;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(30, 90, 160);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grid.EnableHeadersVisualStyles = false;

            grid.Columns.Add("Tarih", "Tarih");
            grid.Columns.Add("IsEmri", "İş Emri");
            grid.Columns.Add("Makine", "Makine");
            grid.Columns.Add("Tip", "Tip");
            grid.Columns.Add("Aciklama", "Açıklama");
            grid.Columns.Add("Operator", "Operatör");
            grid.Columns.Add("Foto", "📷");

            grid.Columns["Tarih"].FillWeight = 15;
            grid.Columns["IsEmri"].FillWeight = 12;
            grid.Columns["Makine"].FillWeight = 8;
            grid.Columns["Tip"].FillWeight = 12;
            grid.Columns["Aciklama"].FillWeight = 38;
            grid.Columns["Operator"].FillWeight = 10;
            grid.Columns["Foto"].FillWeight = 5;

            // Dock sırası önemli: önce Right, sonra Top, en son Fill
            _pnlDetay.Controls.Add(pnlFoto);
            _pnlDetay.Controls.Add(pnlFiltre);
            _pnlDetay.Controls.Add(grid);
            grid.BringToFront();

            // ── Fotoğraf eşleştirme: log tarihinden fotoğraf bul ──
            // Foto dosya adı: yyyyMMdd_HHmmss_operator_olay_ekBilgi.jpg
            // Log tarih formatı: dd.MM.yyyy HH:mm:ss
            Func<string, string> logTarihToFotoPrefix = (logTarih) =>
            {
                DateTime dt;
                if (DateTime.TryParseExact(logTarih, "dd.MM.yyyy HH:mm:ss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                {
                    return dt.ToString("yyyyMMdd_HHmmss");
                }
                // Farklı format denemeleri
                if (DateTime.TryParse(logTarih, CultureInfo.GetCultureInfo("tr-TR"), DateTimeStyles.None, out dt))
                {
                    return dt.ToString("yyyyMMdd_HHmmss");
                }
                return null;
            };

            // Fotoğraf dosyalarını önbelleğe al (dosya adı → tam yol)
            var fotoCache = new Dictionary<string, string>();
            if (Directory.Exists(fotoDir))
            {
                foreach (var f in Directory.GetFiles(fotoDir))
                {
                    string ext = Path.GetExtension(f).ToLower();
                    if (ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".png")
                    {
                        string ad = Path.GetFileNameWithoutExtension(f);
                        // İlk 15 karakter = yyyyMMdd_HHmmss
                        if (ad.Length >= 15)
                        {
                            string key = ad.Substring(0, 15);
                            if (!fotoCache.ContainsKey(key))
                                fotoCache[key] = f;
                        }
                    }
                }
            }

            // Fotoğrafı güvenli yükle (MemoryStream'e kopyala, stream dispose sorunu yok)
            Func<string, Image> guvenliYukle = (yol) =>
            {
                try
                {
                    byte[] bytes = File.ReadAllBytes(yol);
                    var ms = new MemoryStream(bytes);
                    return Image.FromStream(ms);
                    // ms kasıtlı olarak dispose edilmiyor — Image yaşadığı sürece stream açık kalmalı
                }
                catch { return null; }
            };

            // Grid satır seçildiğinde fotoğraf göster
            grid.SelectionChanged += (s, e) =>
            {
                if (grid.SelectedRows.Count == 0) return;
                var row = grid.SelectedRows[0];
                string tarih = (row.Cells["Tarih"].Value ?? "").ToString();
                string prefix = logTarihToFotoPrefix(tarih);

                // Eski resmi temizle
                if (picOnizleme.Image != null)
                {
                    picOnizleme.Image.Dispose();
                    picOnizleme.Image = null;
                }
                lblFotoBilgi.Text = "";

                if (prefix != null && fotoCache.ContainsKey(prefix))
                {
                    string fotoYol = fotoCache[prefix];
                    var img = guvenliYukle(fotoYol);
                    if (img != null)
                    {
                        picOnizleme.Image = img;
                        lblFotoBilgi.Text = FotoBilgiParse(Path.GetFileNameWithoutExtension(fotoYol))
                            + "\n" + Path.GetFileName(fotoYol);
                        lblFotoYok.Visible = false;
                        picOnizleme.Visible = true;
                        lblFotoBilgi.Visible = true;
                        return;
                    }
                }

                // Fotoğraf bulunamadı
                lblFotoYok.Visible = true;
                lblFotoYok.Text = "Bu log kaydına ait fotoğraf bulunamadı";
                picOnizleme.Visible = false;
                lblFotoBilgi.Visible = false;
            };

            // Yükleme fonksiyonu
            Action loadLogs = () =>
            {
                grid.Rows.Clear();
                if (!Directory.Exists(logDir)) { lblSayac.Text = "Log dizini yok"; return; }

                var rows = new List<string[]>();
                DateTime bas = dtpBas.Value.Date;
                DateTime bit = dtpBit.Value.Date.AddDays(1);
                string tipSec = cmbTip.SelectedItem.ToString();
                string arama = txtAra.Text.Trim().ToLower();

                var files = new List<string>();
                for (DateTime dt = bas; dt <= bit; dt = dt.AddDays(1))
                {
                    string ds = dt.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
                    if (tipSec == "Olaylar" || tipSec == "Tümü")
                    {
                        string ef = Path.Combine(logDir, "events_" + ds + ".log");
                        if (File.Exists(ef)) files.Add(ef);
                    }
                    if (tipSec == "RunLog" || tipSec == "Tümü")
                    {
                        string rf = Path.Combine(logDir, "runlogs_" + ds + ".log");
                        if (File.Exists(rf)) files.Add(rf);
                    }
                }

                // Fotoğraf cache'i yenile (filtre değiştirilmiş olabilir)
                fotoCache.Clear();
                if (Directory.Exists(fotoDir))
                {
                    foreach (var f in Directory.GetFiles(fotoDir))
                    {
                        string ext = Path.GetExtension(f).ToLower();
                        if (ext == ".jpg" || ext == ".jpeg" || ext == ".bmp" || ext == ".png")
                        {
                            string ad = Path.GetFileNameWithoutExtension(f);
                            if (ad.Length >= 15)
                            {
                                string key = ad.Substring(0, 15);
                                if (!fotoCache.ContainsKey(key))
                                    fotoCache[key] = f;
                            }
                        }
                    }
                }

                foreach (var file in files)
                {
                    string kaynak = Path.GetFileName(file).StartsWith("events_") ? "Olay" : "RunLog";
                    try
                    {
                        var lines = File.ReadAllLines(file, Encoding.UTF8);
                        foreach (var line in lines)
                        {
                            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("\t")) continue;
                            var parts = line.Split('|');
                            if (parts.Length < 4) continue;

                            string tarih = parts[0].Trim();
                            string isEmri = parts.Length > 1 ? parts[1].Trim() : "-";
                            string makine = parts.Length > 2 ? parts[2].Trim() : "-";
                            string tip = parts.Length > 3 ? parts[3].Trim() : "-";
                            string aciklama = parts.Length > 4 ? parts[4].Trim() : "";
                            string op = "";
                            for (int i = 5; i < parts.Length; i++)
                            {
                                string p = parts[i].Trim();
                                if (p.StartsWith("Op=")) op = p.Substring(3);
                                else aciklama += " | " + p;
                            }

                            if (!string.IsNullOrEmpty(arama) && !line.ToLower().Contains(arama)) continue;

                            // Fotoğraf var mı kontrol
                            string fotoPrefix = logTarihToFotoPrefix(tarih);
                            string fotoVar = (fotoPrefix != null && fotoCache.ContainsKey(fotoPrefix)) ? "📷" : "";

                            rows.Add(new[] { tarih, isEmri, makine, tip, aciklama, op, fotoVar });
                        }
                    }
                    catch { }
                }

                rows.Reverse();
                foreach (var r in rows) grid.Rows.Add(r);

                foreach (DataGridViewRow row in grid.Rows)
                {
                    string tip = (row.Cells["Tip"].Value ?? "").ToString().ToLower();
                    if (tip.Contains("hata") || tip.Contains("fault") || tip.Contains("arıza"))
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(200, 50, 50);
                    else if (tip.Contains("duruş") || tip.Contains("stop"))
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(200, 130, 20);
                    else if (tip.Contains("tamamla") || tip.Contains("başla"))
                        row.DefaultCellStyle.ForeColor = Color.FromArgb(20, 130, 60);
                }
                lblSayac.Text = rows.Count + " kayıt" + (fotoCache.Count > 0 ? " | " + fotoCache.Count + " fotoğraf" : "");
            };

            btnFiltre.Click += (s, e) => loadLogs();
            loadLogs(); // İlk yükleme
        }

        /// <summary>Fotoğraf dosya adından bilgi çıkarır.</summary>
        private static string FotoBilgiParse(string ad)
        {
            try
            {
                var parts = ad.Split('_');
                if (parts.Length < 4) return ad;
                DateTime tarih;
                if (DateTime.TryParseExact(parts[0] + parts[1], "yyyyMMddHHmmss",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out tarih))
                {
                    string opertor = parts.Length > 2 ? parts[2] : "-";
                    string olay = parts.Length > 3 ? parts[3] : "-";
                    string ek = parts.Length > 4 ? string.Join(" ", parts, 4, parts.Length - 4) : "";
                    return string.Format("Tarih: {0}\nOperatör: {1}\nOlay: {2}{3}",
                        tarih.ToString("dd.MM.yyyy HH:mm:ss"), opertor, olay,
                        string.IsNullOrEmpty(ek) ? "" : "\nDetay: " + ek);
                }
            }
            catch { }
            return ad;
        }

        // ═══════════════════════════════════════════════════════════
        // PLC BAĞLANTI PANELİ (center panel içinde)
        // ═══════════════════════════════════════════════════════════
        private void BuildBaglantiPanel()
        {
            int pw = _pnlDetay.Width;
            int ph = _pnlDetay.Height;

            // ── Bağlantı Ayarları ──
            var grpConnect = new GroupBox
            {
                Text = "Bağlantı Ayarları",
                Location = new Point(15, 10),
                Size = new Size(pw - 30, 90),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            var bigFont = new Font("Segoe UI", 11F);
            grpConnect.Controls.Add(new Label { Text = "IP Adresi:", Location = new Point(15, 32), AutoSize = true, Font = bigFont });
            _txtIP = new TextBox { Location = new Point(100, 28), Size = new Size(150, 28), Font = bigFont, Text = AppSettings.DefaultIp };
            grpConnect.Controls.Add(_txtIP);

            grpConnect.Controls.Add(new Label { Text = "Port:", Location = new Point(265, 32), AutoSize = true, Font = bigFont });
            _txtPort = new TextBox { Location = new Point(310, 28), Size = new Size(70, 28), Font = bigFont, Text = AppSettings.DefaultPort.ToString() };
            grpConnect.Controls.Add(_txtPort);

            grpConnect.Controls.Add(new Label { Text = "Yenileme (ms):", Location = new Point(400, 32), AutoSize = true, Font = bigFont });
            _txtRefresh = new TextBox { Location = new Point(520, 28), Size = new Size(70, 28), Font = bigFont, Text = AppSettings.DefaultRefreshMs.ToString() };
            grpConnect.Controls.Add(_txtRefresh);

            _btnConnect = new Button
            {
                Text = _bagliMi ? "Bağlantıyı Kes" : "Bağlan",
                Location = new Point(620, 22),
                Size = new Size(160, 45),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                BackColor = _bagliMi ? Color.FromArgb(190, 50, 50) : Color.FromArgb(46, 160, 67),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnConnect.FlatAppearance.BorderSize = 0;
            _btnConnect.Click += BtnPlcConnect_Click;
            grpConnect.Controls.Add(_btnConnect);

            _btnRead = new Button
            {
                Text = _tmrRead.Enabled ? "Okumayı Durdur" : "Okumayı Başlat",
                Location = new Point(790, 22),
                Size = new Size(170, 45),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                BackColor = Color.FromArgb(60, 90, 180),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            _btnRead.FlatAppearance.BorderSize = 0;
            _btnRead.Click += BtnPlcRead_Click;
            grpConnect.Controls.Add(_btnRead);

            _lblBaglantiDurum = new Label
            {
                Text = _bagliMi ? "● Bağlı" : "● Bağlı Değil",
                Location = new Point(980, 28),
                Size = new Size(200, 35),
                Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = _bagliMi ? Color.Green : Color.Red
            };
            grpConnect.Controls.Add(_lblBaglantiDurum);

            // Ayarlar butonu
            var btnAyarlar = new Button
            {
                Text = "⚙ Ayarlar",
                Location = new Point(pw - 230, 22),
                Size = new Size(180, 45),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.FromArgb(80, 80, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnAyarlar.FlatAppearance.BorderSize = 0;
            btnAyarlar.Click += (s, e) =>
            {
                if (_bagliMi)
                {
                    MessageBox.Show("Ayarları değiştirmek için önce bağlantıyı kesin.",
                        "Bağlı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                using (var dlg = new FrmSettings())
                {
                    if (dlg.ShowDialog(this) == DialogResult.OK)
                    {
                        _txtIP.Text = AppSettings.DefaultIp;
                        _txtPort.Text = AppSettings.DefaultPort.ToString();
                        _txtRefresh.Text = AppSettings.DefaultRefreshMs.ToString();
                        _logSvc.OlayYaz("-", null, "AYAR_DEGISTI", "Ayarlar kaydedildi");
                    }
                }
            };
            grpConnect.Controls.Add(btnAyarlar);

            _pnlDetay.Controls.Add(grpConnect);

            // ── Analog Değerler ──
            var grpAnalog = new GroupBox
            {
                Text = "Analog Değerler (D100~D103)",
                Location = new Point(15, 110),
                Size = new Size(pw / 2 - 25, 340),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            string[] analogLabels = { "CH1 (D100)", "CH2 (D101)", "CH3 (D102)", "CH4 (D103)" };
            for (int i = 0; i < 4; i++)
            {
                int xPos = 20 + (i % 2) * (grpAnalog.Width / 2 - 10);
                int yPos = 35 + (i / 2) * 150;
                grpAnalog.Controls.Add(new Label { Text = analogLabels[i], Location = new Point(xPos, yPos), AutoSize = true, Font = new Font("Segoe UI", 10F) });

                _lblAnalog[i] = new Label
                {
                    Text = "0.0",
                    Location = new Point(xPos, yPos + 25),
                    Size = new Size(grpAnalog.Width / 2 - 40, 100),
                    Font = new Font("Consolas", 28F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(30, 30, 30),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BorderStyle = BorderStyle.FixedSingle
                };
                grpAnalog.Controls.Add(_lblAnalog[i]);
            }
            _pnlDetay.Controls.Add(grpAnalog);

            // ── Dijital Girişler ──
            var grpDigital = new GroupBox
            {
                Text = "Dijital Girişler (X0~X7)",
                Location = new Point(pw / 2 + 5, 110),
                Size = new Size(pw / 2 - 25, 340),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            for (int i = 0; i < 8; i++)
            {
                int xPos = 20 + (i % 4) * (grpDigital.Width / 4 - 5);
                int yPos = 35 + (i / 4) * 150;
                grpDigital.Controls.Add(new Label { Text = "X" + i, Location = new Point(xPos, yPos), AutoSize = true, Font = new Font("Segoe UI", 11F, FontStyle.Bold) });

                _pnlDigital[i] = new Panel
                {
                    Location = new Point(xPos, yPos + 25),
                    Size = new Size(40, 100),
                    BackColor = Color.FromArgb(64, 64, 64),
                    BorderStyle = BorderStyle.FixedSingle
                };
                grpDigital.Controls.Add(_pnlDigital[i]);

                _lblDigital[i] = new Label
                {
                    Text = "0",
                    Location = new Point(xPos + 45, yPos + 25),
                    Size = new Size(grpDigital.Width / 4 - 60, 100),
                    Font = new Font("Consolas", 32F, FontStyle.Bold),
                    ForeColor = Color.White,
                    BackColor = Color.FromArgb(30, 30, 30),
                    TextAlign = ContentAlignment.MiddleCenter,
                    BorderStyle = BorderStyle.FixedSingle
                };
                grpDigital.Controls.Add(_lblDigital[i]);
            }
            _pnlDetay.Controls.Add(grpDigital);

            // ── Üretime Dön butonu ──
            var btnUretimeDon = new Button
            {
                Text = "▶ ÜRETİME DÖN",
                Location = new Point(pw / 2 - 150, ph - 70),
                Size = new Size(300, 50),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 160, 67),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            btnUretimeDon.FlatAppearance.BorderSize = 0;
            btnUretimeDon.Click += (s, e) => ViewGecis(ViewMode.Uretim);
            _pnlDetay.Controls.Add(btnUretimeDon);
        }

        // ═══════════════════════════════════════════════════════════
        // PLC BAĞLANTI / OKUMA MANTIĞI
        // ═══════════════════════════════════════════════════════════
        private void BtnPlcConnect_Click(object sender, EventArgs e)
        {
            if (!_bagliMi)
            {
                try
                {
                    string ip = _txtIP != null ? _txtIP.Text : AppSettings.DefaultIp;
                    int port = 502;
                    if (_txtPort != null) int.TryParse(_txtPort.Text, out port);

                    _tcpClient = new TcpClient();
                    _tcpClient.Connect(ip, port);
                    _master = ModbusIpMaster.CreateIp(_tcpClient);
                    _bagliMi = true;

                    if (_btnConnect != null) { _btnConnect.Text = "Bağlantıyı Kes"; _btnConnect.BackColor = Color.FromArgb(190, 50, 50); }
                    if (_lblBaglantiDurum != null) { _lblBaglantiDurum.Text = "● Bağlı"; _lblBaglantiDurum.ForeColor = Color.Green; }
                    _lblBatchInfo.Text = "● Bağlı";
                    _lblBatchInfo.ForeColor = Color.LightGreen;

                    _logSvc.OlayYaz("-", null, "BAGLAN", "PLC bağlantısı: " + ip + ":" + port);

                    // Otomatik okumayı başlat
                    int interval = AppSettings.DefaultRefreshMs;
                    if (_txtRefresh != null) int.TryParse(_txtRefresh.Text, out interval);
                    _tmrRead.Interval = Math.Max(100, interval);
                    _tmrRead.Enabled = true;
                    if (_btnRead != null) _btnRead.Text = "Okumayı Durdur";
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                PlcDisconnect();
            }
        }

        private void BtnPlcRead_Click(object sender, EventArgs e)
        {
            if (!_bagliMi) { MessageBox.Show("Önce PLC'ye bağlanın.", "Uyarı"); return; }

            if (_tmrRead.Enabled)
            {
                _tmrRead.Enabled = false;
                if (_btnRead != null) _btnRead.Text = "Okumayı Başlat";
            }
            else
            {
                int interval = 500;
                if (_txtRefresh != null) int.TryParse(_txtRefresh.Text, out interval);
                _tmrRead.Interval = Math.Max(100, interval);
                _tmrRead.Enabled = true;
                if (_btnRead != null) _btnRead.Text = "Okumayı Durdur";
            }
        }

        private void PlcDisconnect()
        {
            _tmrRead.Enabled = false;
            if (_btnRead != null) _btnRead.Text = "Okumayı Başlat";

            if (_master != null) { _master.Dispose(); _master = null; }
            if (_tcpClient != null) { _tcpClient.Close(); _tcpClient = null; }
            _bagliMi = false;

            if (_btnConnect != null) { _btnConnect.Text = "Bağlan"; _btnConnect.BackColor = Color.FromArgb(46, 160, 67); }
            if (_lblBaglantiDurum != null) { _lblBaglantiDurum.Text = "● Bağlı Değil"; _lblBaglantiDurum.ForeColor = Color.Red; }
            _logSvc.OlayYaz("-", null, "BAGLANTI_KES", "PLC bağlantısı kapatıldı");
        }

        private void TmrRead_Tick(object sender, EventArgs e)
        {
            if (_master == null || !_bagliMi) return;

            try
            {
                byte slaveId = AppSettings.SlaveId;

                // Analog değerler
                var analogValues = _master.ReadHoldingRegisters(slaveId, AppSettings.AnalogStartAddress, AppSettings.AnalogCount);
                for (int i = 0; i < Math.Min(analogValues.Length, 4); i++)
                {
                    string val = (Convert.ToDecimal(analogValues[i]) / 10).ToString("0.0");
                    if (_lblAnalog[i] != null) _lblAnalog[i].Text = val;
                }

                // Dijital girişler
                var inputs = _master.ReadInputs(slaveId, AppSettings.DigitalInStart, AppSettings.DigitalInCount);
                for (int i = 0; i < Math.Min(inputs.Length, 8); i++)
                {
                    if (_lblDigital[i] != null) _lblDigital[i].Text = inputs[i] ? "1" : "0";
                    if (_pnlDigital[i] != null) _pnlDigital[i].BackColor = inputs[i] ? Color.Lime : Color.FromArgb(64, 64, 64);
                }

                // ── Makine coil durumlarını oku ve sol paneli güncelle ──
                PlcMakineDurumGuncelle(slaveId);
            }
            catch (Exception ex)
            {
                _tmrRead.Enabled = false;
                PlcDisconnect();
                MessageBox.Show("Okuma hatası: " + ex.Message + "\nBağlantı kesildi.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>
        /// PLC'den makine coil'lerini okur, makine durumlarını günceller.
        /// Her makinenin RunCoil ve FaultCoil adresleri AppSettings'ten gelir.
        /// Dinamik makine sayısı desteklenir: ilk 2 makine AppSettings'teki M1/M2 coil'lerini kullanır,
        /// ek makineler DB'deki ModbusSlaveId ve sıra numarasına göre offset hesaplanır.
        /// </summary>
        private void PlcMakineDurumGuncelle(byte slaveId)
        {
            if (_makineler == null || _makineler.Count == 0) return;

            try
            {
                // Coil adreslerini makine listesine göre map'le
                var coilMap = new Dictionary<int, ushort[]>(); // MakinaId → [RunCoil, FaultCoil]

                for (int i = 0; i < _makineler.Count; i++)
                {
                    var m = _makineler[i];
                    ushort runCoil, faultCoil;

                    if (i == 0)
                    {
                        runCoil = AppSettings.M1RunCoil;
                        faultCoil = AppSettings.M1FaultCoil;
                    }
                    else if (i == 1)
                    {
                        runCoil = AppSettings.M2RunCoil;
                        faultCoil = AppSettings.M2FaultCoil;
                    }
                    else
                    {
                        // Dinamik makineler: Y0 base'den 2'şer offset
                        runCoil = (ushort)(AppSettings.DigitalOutStart + i * 2);
                        faultCoil = (ushort)(AppSettings.DigitalOutStart + i * 2 + 1);
                    }

                    coilMap[m.Id] = new[] { runCoil, faultCoil };
                }

                // Tüm çıkışları tek seferde oku (daha verimli)
                var outputs = _master.ReadCoils(slaveId, AppSettings.DigitalOutStart, (ushort)Math.Max(AppSettings.DigitalOutCount, (ushort)(_makineler.Count * 2)));

                bool listeGuncellendi = false;

                foreach (var m in _makineler)
                {
                    if (!coilMap.ContainsKey(m.Id)) continue;
                    var coils = coilMap[m.Id];
                    int runIdx = coils[0] - AppSettings.DigitalOutStart;
                    int faultIdx = coils[1] - AppSettings.DigitalOutStart;

                    bool running = runIdx >= 0 && runIdx < outputs.Length && outputs[runIdx];
                    bool fault = faultIdx >= 0 && faultIdx < outputs.Length && outputs[faultIdx];

                    MachineDurum yeniDurum;
                    if (fault)
                        yeniDurum = MachineDurum.Ariza;
                    else if (running)
                        yeniDurum = MachineDurum.Calisiyor;
                    else if (!string.IsNullOrEmpty(m.AktifBatchId))
                        yeniDurum = MachineDurum.Beklemede;
                    else
                        yeniDurum = MachineDurum.Bos;

                    if (m.Durum != yeniDurum)
                    {
                        m.Durum = yeniDurum;
                        listeGuncellendi = true;
                    }
                }

                // Sol paneldeki makine kartlarını güncelle (sadece değişiklik varsa)
                if (listeGuncellendi)
                    MakinaListesiGuncelle();
            }
            catch
            {
                // Coil okuma hatası — makine durumlarını değiştirme
            }
        }

        /// <summary>Üretim görünümüne geri dönerken detay panelini eski konumuna resetler.</summary>
        private void ResetDetayPanel()
        {
            int detayTop = HEADER_H;
            _pnlDetay.Location = new Point(0, detayTop);
            _pnlDetay.Size = new Size(_pnlCenter.Width, _pnlCenter.Height - detayTop - 70);
        }

        // ═══════════════════════════════════════════════════════════
        // YARDIMCILAR
        // ═══════════════════════════════════════════════════════════
        /// <summary>
        /// Seçili makinenin PLC Run Coil adresini döndürür.
        /// Makine 1 → M1RunCoil (1280), Makine 2 → M2RunCoil (1282), diğerleri → offset
        /// </summary>
        private ushort GetMakinaRunCoil()
        {
            if (_seciliMakina == null) return AppSettings.M1RunCoil;
            int idx = _makineler != null ? _makineler.FindIndex(m => m.Id == _seciliMakina.Id) : 0;
            if (idx == 0) return AppSettings.M1RunCoil;
            if (idx == 1) return AppSettings.M2RunCoil;
            return (ushort)(AppSettings.DigitalOutStart + idx * 2);
        }

        /// <summary>PLC'ye coil yazar — bağlı değilse sessizce atlar.</summary>
        private void PlcWriteCoil(ushort coil, bool value)
        {
            if (_master == null || !_bagliMi) return;
            try
            {
                _master.WriteSingleCoil(AppSettings.SlaveId, coil, value);
            }
            catch (Exception ex)
            {
                _logSvc.OlayYaz("-", _seciliMakina != null ? _seciliMakina.Id : 0,
                    "PLC_HATA", "Coil yazma hatası: " + ex.Message);
            }
        }

        private static string FormatSure(int saniye)
        {
            if (saniye < 0) saniye = 0;
            return (saniye / 60).ToString("00") + ":" + (saniye % 60).ToString("00");
        }

        private static string KisaltBaslik(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text)) return "";
            return text.Length <= maxLen ? text : text.Substring(0, maxLen - 2) + "..";
        }

        private static T FindControl<T>(Control parent, string tag) where T : Control
        {
            foreach (Control c in parent.Controls)
                if (c is T && c.Tag != null && c.Tag.ToString() == tag)
                    return (T)c;
            return null;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Kapatma onayı
            if (e.CloseReason == CloseReason.UserClosing)
            {
                var result = MessageBox.Show(
                    "Uygulamayı kapatmak istediğinize emin misiniz?\n\nÇalışan batch varsa durumu kaydedilir.",
                    "Kapatma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes) { e.Cancel = true; return; }
            }

            _tmrKaristirma.Stop();
            _tmrKaristirma.Dispose();

            // Çalışan motor varsa kapat
            if (_timerAdim != null && _bagliMi && _master != null)
            {
                try { _master.WriteSingleCoil(AppSettings.SlaveId, GetMakinaRunCoil(), false); } catch { }
            }

            // Çalışan timer varsa son durumu kaydet
            if (_timerAdim != null)
            {
                _batchSvc.KalanSureGuncelle(_timerAdim.Id, _timerAdim.KalanSureSn, _timerAdim.GercekCalismaSn);
                _batchSvc.AdimDurumGuncelle(_timerAdim);
            }

            // PLC bağlantısını kapat
            _tmrRead.Stop();
            _tmrRead.Dispose();
            if (_master != null) { _master.Dispose(); _master = null; }
            if (_tcpClient != null) { _tcpClient.Close(); _tcpClient = null; }

            base.OnFormClosing(e);
        }

        // ComboBox helper
        private class ComboItem
        {
            public Recipe Recipe { get; private set; }
            public ComboItem(Recipe r) { Recipe = r; }
            public override string ToString()
            {
                return Recipe.Id + " — " + Recipe.UrunAdi + " (" + Recipe.UrunKodu + ")  |  " +
                       Recipe.ToplamKg.ToString("0.000") + " kg";
            }
        }
    }
}
