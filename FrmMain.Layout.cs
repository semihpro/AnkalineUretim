// =====================================================================
// FrmMain.Layout.cs — Karmaşık layout inşası (Designer'dan ayrılmış)
//
// Visual Studio Form Designer parser'ı çok karmaşık InitializeComponent
// içeriğini parse edemediği için tüm Build* metodları ve helper'lar buraya
// taşındı. Designer.cs sadece field instantiation + basit form ayarları içerir.
//
// Constructor (FrmMain.cs) InitializeComponent() sonrası BuildLayout() çağırır.
// =====================================================================

using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    partial class FrmMain
    {
        // ---------------------------------------------------------------
        // RENK TEMALARI — Operatör hangi makineyle çalıştığını görsel
        //                 olarak anında ayırt etsin diye.
        // ---------------------------------------------------------------
        private static readonly Color M1_THEME       = Color.FromArgb(30, 90, 160);    // Royal Blue
        private static readonly Color M1_THEME_LIGHT = Color.FromArgb(220, 230, 245);
        private static readonly Color M2_THEME       = Color.FromArgb(220, 110, 35);   // Orange
        private static readonly Color M2_THEME_LIGHT = Color.FromArgb(250, 235, 215);

        // Kolon genişliği ve kolonlar arası boşluk
        private const int COL_WIDTH    = 860;
        private const int COL_GAP      = 100;
        private const int COL_HEIGHT   = 980;
        private const int SCROLL_BTN_W = 56;

        // ---------------------------------------------------------------
        // BuildLayout — InitializeComponent SONRASI çağrılır.
        // Tüm karmaşık tab/banner/panel inşası burada.
        // ---------------------------------------------------------------
        private void BuildLayout()
        {
            // TAB 1: Bağlantı & Sensörler
            BuildConnectionTab();

            // TAB 2: M1 ve M2 makine kolonları
            BuildMachineColumn(
                parent: this.PnlColM1, x: 8, machineId: 1,
                theme: M1_THEME, themeLight: M1_THEME_LIGHT,
                pnlBanner: this.PnlBannerM1, lblBanner: this.LblBannerM1, lblStatusPill: this.LblM1StatusPill,
                grpWO: this.GrpWO1, cmbWO: this.CmbWO1, btnLoadWO: this.BtnLoadWO1,
                lblUrunAdi: this.LblUrunAdi1, lblUrunKodu: this.LblUrunKodu1, lblToplam: this.LblToplam1,
                grpMat: this.GrpMat1, grdMat: this.GrdMaterials1,
                grpSteps: this.GrpSteps1, grdSteps: this.GrdSteps1,
                grpMachine: this.GrpMachine1, lblStep: this.LblM1Step, lblCountdown: this.LblM1Countdown,
                progress: this.PrgM1, lblStatus: this.LblM1Status, pnlStatus: this.PnlM1Status,
                btnStart: this.BtnM1Start, btnPause: this.BtnM1Pause, btnResume: this.BtnM1Resume,
                btnExtend: this.BtnM1Extend, btnComplete: this.BtnM1Complete);

            BuildMachineColumn(
                parent: this.PnlColM2, x: 8 + COL_WIDTH + COL_GAP, machineId: 2,
                theme: M2_THEME, themeLight: M2_THEME_LIGHT,
                pnlBanner: this.PnlBannerM2, lblBanner: this.LblBannerM2, lblStatusPill: this.LblM2StatusPill,
                grpWO: this.GrpWO2, cmbWO: this.CmbWO2, btnLoadWO: this.BtnLoadWO2,
                lblUrunAdi: this.LblUrunAdi2, lblUrunKodu: this.LblUrunKodu2, lblToplam: this.LblToplam2,
                grpMat: this.GrpMat2, grdMat: this.GrdMaterials2,
                grpSteps: this.GrpSteps2, grdSteps: this.GrdSteps2,
                grpMachine: this.GrpMachine2, lblStep: this.LblM2Step, lblCountdown: this.LblM2Countdown,
                progress: this.PrgM2, lblStatus: this.LblM2Status, pnlStatus: this.PnlM2Status,
                btnStart: this.BtnM2Start, btnPause: this.BtnM2Pause, btnResume: this.BtnM2Resume,
                btnExtend: this.BtnM2Extend, btnComplete: this.BtnM2Complete);

            // M1 buton olayları
            this.BtnLoadWO1.Click   += this.BtnLoadWO1_Click;
            this.BtnM1Start.Click   += this.BtnM1Start_Click;
            this.BtnM1Pause.Click   += this.BtnM1Pause_Click;
            this.BtnM1Resume.Click  += this.BtnM1Resume_Click;
            this.BtnM1Extend.Click  += this.BtnM1Extend_Click;
            this.BtnM1Complete.Click+= this.BtnM1Complete_Click;
            // M2 buton olayları
            this.BtnLoadWO2.Click   += this.BtnLoadWO2_Click;
            this.BtnM2Start.Click   += this.BtnM2Start_Click;
            this.BtnM2Pause.Click   += this.BtnM2Pause_Click;
            this.BtnM2Resume.Click  += this.BtnM2Resume_Click;
            this.BtnM2Extend.Click  += this.BtnM2Extend_Click;
            this.BtnM2Complete.Click+= this.BtnM2Complete_Click;

            // ÜRETİM sekmesi — wizard otomatik açılır, sekme içeriği bilgi paneli
            var pnlWizardInfo = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(35, 40, 50)
            };
            var lblWizardInfo = new Label
            {
                Text = "Üretim Ekranı ayrı pencerede açıldı.\n\nKapatmak için wizard penceresindeki × butonunu kullanın.",
                Font = new Font("Segoe UI", 16F),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            };
            var btnWizardAc = new Button
            {
                Text = "▶ ÜRETİM EKRANINI AÇ",
                Size = new Size(400, 70),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                BackColor = Color.FromArgb(46, 160, 67),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.None
            };
            btnWizardAc.FlatAppearance.BorderSize = 0;
            btnWizardAc.Location = new Point(
                (this.TabProduction.Width - btnWizardAc.Width) / 2,
                (this.TabProduction.Height - btnWizardAc.Height) / 2 + 60);
            btnWizardAc.Click += (s, e) =>
            {
                if (_wizardAcik != null && !_wizardAcik.IsDisposed)
                {
                    _wizardAcik.BringToFront();
                    _wizardAcik.Focus();
                }
                else
                {
                    _wizardAcik = new FrmUretimWizard(_recipeRepo, _runLogSvc);
                    _wizardAcik.FormClosed += (s2, e2) => { _wizardAcik = null; };
                    _wizardAcik.Show();
                }
            };
            pnlWizardInfo.Controls.Add(lblWizardInfo);
            pnlWizardInfo.Controls.Add(btnWizardAc);
            btnWizardAc.BringToFront();
            this.TabProduction.Controls.Add(pnlWizardInfo);

            // TAB 3: Olay Kayıtları
            BuildEventsTab();

            // ⚙ Ayarlar butonu — saha mühendisi için PLC adres yapılandırması
            this.BtnSettings = new Button
            {
                Location = new Point(1620, 26),
                Size = new Size(220, 50),
                Text = "⚙ Ayarlar (PLC Adresleri)",
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.FromArgb(80, 80, 90),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat
            };
            this.BtnSettings.FlatAppearance.BorderSize = 0;
            this.BtnSettings.Click += this.BtnSettings_Click;
            this.GrpConnection.Controls.Add(this.BtnSettings);

            // Aktif operatör bilgisi
            var lblOperator = new Label
            {
                Location = new Point(1080, 58),
                Size = new Size(530, 24),
                Text = "Operatör: " + (OperatorManager.AktifOperator ?? "-"),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 160, 67)
            };
            this.GrpConnection.Controls.Add(lblOperator);

            // ÜRETİM sekmesine tıklandığında wizard otomatik açılır
            this.TabsMain.SelectedIndexChanged += TabsMain_SelectedIndexChanged;

            // Tour butonu (sağ üst, sekme şeridinin üzerine)
            this.BtnTour.Location = new Point(1716, 12);
            this.BtnTour.Size = new Size(150, 32);
            this.BtnTour.Text = "❓ Tanıtım Turu";
            this.BtnTour.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.BtnTour.BackColor = Color.FromArgb(60, 60, 70);
            this.BtnTour.ForeColor = Color.White;
            this.BtnTour.FlatStyle = FlatStyle.Flat;
            this.BtnTour.FlatAppearance.BorderSize = 0;
            this.BtnTour.Click += this.BtnTour_Click;

            this.Controls.Add(this.BtnTour);
            this.BtnTour.BringToFront();
        }

        // ---------------------------------------------------------------
        // TAB 1 — Bağlantı & Sensörler
        // ---------------------------------------------------------------
        private void BuildConnectionTab()
        {
            this.GrpConnection.Location = new Point(8, 8);
            this.GrpConnection.Size = new Size(1840, 90);
            this.GrpConnection.Text = "Bağlantı Ayarları";
            this.GrpConnection.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            this.GrpConnection.Controls.Add(this.GrpConnect);
            this.GrpConnection.Controls.Add(this.BtnConnect);
            this.GrpConnection.Controls.Add(this.LblStatus);
            this.GrpConnection.Controls.Add(this.BtnRead);

            this.GrpConnect.Location = new Point(8, 22);
            this.GrpConnect.Size = new Size(680, 60);
            this.GrpConnect.BackColor = Color.Transparent;

            var bigFont = new Font("Segoe UI", 11F);

            var lblIP = new Label { Text = "IP Adresi:", Location = new Point(10, 22), AutoSize = true, Font = bigFont };
            this.TxtIP.Location = new Point(95, 18);
            this.TxtIP.Size = new Size(150, 28);
            this.TxtIP.Text = "192.168.1.5";
            this.TxtIP.Font = bigFont;

            var lblPort = new Label { Text = "Port:", Location = new Point(260, 22), AutoSize = true, Font = bigFont };
            this.TxtPort.Location = new Point(305, 18);
            this.TxtPort.Size = new Size(70, 28);
            this.TxtPort.Text = "502";
            this.TxtPort.Font = bigFont;

            var lblRefresh = new Label { Text = "Yenileme (ms):", Location = new Point(390, 22), AutoSize = true, Font = bigFont };
            this.TxtRefresh.Location = new Point(510, 18);
            this.TxtRefresh.Size = new Size(70, 28);
            this.TxtRefresh.Text = "500";
            this.TxtRefresh.Font = bigFont;

            this.GrpConnect.Controls.Add(lblIP);
            this.GrpConnect.Controls.Add(this.TxtIP);
            this.GrpConnect.Controls.Add(lblPort);
            this.GrpConnect.Controls.Add(this.TxtPort);
            this.GrpConnect.Controls.Add(lblRefresh);
            this.GrpConnect.Controls.Add(this.TxtRefresh);

            this.BtnConnect.Location = new Point(700, 26);
            this.BtnConnect.Size = new Size(160, 50);
            this.BtnConnect.Text = "Bağlan";
            this.BtnConnect.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.BtnConnect.BackColor = Color.FromArgb(46, 160, 67);
            this.BtnConnect.ForeColor = Color.White;
            this.BtnConnect.FlatStyle = FlatStyle.Flat;
            this.BtnConnect.FlatAppearance.BorderSize = 0;

            this.BtnRead.Location = new Point(870, 26);
            this.BtnRead.Size = new Size(180, 50);
            this.BtnRead.Text = "Okumayı Başlat";
            this.BtnRead.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            this.BtnRead.BackColor = Color.FromArgb(60, 90, 180);
            this.BtnRead.ForeColor = Color.White;
            this.BtnRead.FlatStyle = FlatStyle.Flat;
            this.BtnRead.FlatAppearance.BorderSize = 0;

            this.LblStatus.Location = new Point(1080, 32);
            this.LblStatus.Size = new Size(530, 30);
            this.LblStatus.Text = "● Bağlı Değil";
            this.LblStatus.ForeColor = Color.Red;
            this.LblStatus.Font = new Font("Segoe UI", 16F, FontStyle.Bold);

            this.BtnConnect.Click += this.BtnConnect_Click;
            this.BtnRead.Click += this.BtnRead_Click;

            // Analog
            this.GrpAnalog.Location = new Point(8, 106);
            this.GrpAnalog.Size = new Size(910, 380);
            this.GrpAnalog.Text = "Analog Değerler (D100~D103)";
            this.GrpAnalog.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            var analogLabels = new[] { "CH1 (D100)", "CH2 (D101)", "CH3 (D102)", "CH4 (D103)" };
            var analogValueLabels = new[] { this.LblAnalog1, this.LblAnalog2, this.LblAnalog3, this.LblAnalog4 };
            for (int i = 0; i < 4; i++)
            {
                int xPos = 24 + (i % 2) * 440;
                int yPos = 40 + (i / 2) * 160;
                var t = new Label { Text = analogLabels[i], Location = new Point(xPos, yPos), Font = new Font("Segoe UI", 11F), AutoSize = true };
                this.GrpAnalog.Controls.Add(t);

                analogValueLabels[i].Location = new Point(xPos, yPos + 28);
                analogValueLabels[i].Size = new Size(420, 110);
                analogValueLabels[i].Text = "0.0";
                analogValueLabels[i].Font = new Font("Consolas", 32F, FontStyle.Bold);
                analogValueLabels[i].ForeColor = Color.White;
                analogValueLabels[i].BackColor = Color.FromArgb(30, 30, 30);
                analogValueLabels[i].TextAlign = ContentAlignment.MiddleCenter;
                analogValueLabels[i].BorderStyle = BorderStyle.FixedSingle;
                this.GrpAnalog.Controls.Add(analogValueLabels[i]);
            }

            // Dijital Girişler
            this.GrpDigitalInputs.Location = new Point(930, 106);
            this.GrpDigitalInputs.Size = new Size(918, 380);
            this.GrpDigitalInputs.Text = "Dijital Girişler (X0~X7)";
            this.GrpDigitalInputs.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            var lblXTitles = new[] { this.LblX0, this.LblX1, this.LblX2, this.LblX3, this.LblX4, this.LblX5, this.LblX6, this.LblX7 };
            var pnlXIndic  = new[] { this.PnlX0, this.PnlX1, this.PnlX2, this.PnlX3, this.PnlX4, this.PnlX5, this.PnlX6, this.PnlX7 };
            for (int i = 0; i < 8; i++)
            {
                int xPos = 24 + (i % 4) * 220;
                int yPos = 40 + (i / 4) * 160;
                var t = new Label { Text = "X" + i, Location = new Point(xPos, yPos), Font = new Font("Segoe UI", 12F, FontStyle.Bold), AutoSize = true };
                this.GrpDigitalInputs.Controls.Add(t);

                pnlXIndic[i].Location = new Point(xPos, yPos + 28);
                pnlXIndic[i].Size = new Size(50, 110);
                pnlXIndic[i].BackColor = Color.FromArgb(64, 64, 64);
                pnlXIndic[i].BorderStyle = BorderStyle.FixedSingle;

                lblXTitles[i].Location = new Point(xPos + 55, yPos + 28);
                lblXTitles[i].Size = new Size(140, 110);
                lblXTitles[i].Text = "0";
                lblXTitles[i].Font = new Font("Consolas", 42F, FontStyle.Bold);
                lblXTitles[i].ForeColor = Color.White;
                lblXTitles[i].BackColor = Color.FromArgb(30, 30, 30);
                lblXTitles[i].TextAlign = ContentAlignment.MiddleCenter;
                lblXTitles[i].BorderStyle = BorderStyle.FixedSingle;

                this.GrpDigitalInputs.Controls.Add(pnlXIndic[i]);
                this.GrpDigitalInputs.Controls.Add(lblXTitles[i]);
            }

            this.TabConnection.Controls.Add(this.GrpConnection);
            this.TabConnection.Controls.Add(this.GrpAnalog);
            this.TabConnection.Controls.Add(this.GrpDigitalInputs);
        }

        // ---------------------------------------------------------------
        // Bir makine kolonu inşa eder (M1 ve M2 için)
        // ---------------------------------------------------------------
        private void BuildMachineColumn(
            Panel parent, int x, int machineId, Color theme, Color themeLight,
            Panel pnlBanner, Label lblBanner, Label lblStatusPill,
            GroupBox grpWO, ComboBox cmbWO, Button btnLoadWO,
            Label lblUrunAdi, Label lblUrunKodu, Label lblToplam,
            GroupBox grpMat, DataGridView grdMat,
            GroupBox grpSteps, DataGridView grdSteps,
            GroupBox grpMachine, Label lblStep, Label lblCountdown,
            ProgressBar progress, Label lblStatus, Panel pnlStatus,
            Button btnStart, Button btnPause, Button btnResume,
            Button btnExtend, Button btnComplete)
        {
            // Kolon ana paneli
            parent.Location = new Point(x, 0);
            parent.Size = new Size(COL_WIDTH, COL_HEIGHT);
            parent.BackColor = themeLight;
            parent.BorderStyle = BorderStyle.None;
            parent.Padding = new Padding(8);

            // BANNER (başlık + status pill + sayaç)
            pnlBanner.Location = new Point(8, 8);
            pnlBanner.Size = new Size(COL_WIDTH - 16, 70);
            pnlBanner.BackColor = theme;

            lblBanner.Location = new Point(20, 12);
            lblBanner.Size = new Size(220, 46);
            lblBanner.Text = "MAKİNE " + machineId;
            lblBanner.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
            lblBanner.ForeColor = Color.White;
            lblBanner.TextAlign = ContentAlignment.MiddleLeft;

            lblStatusPill.Location = new Point(250, 14);
            lblStatusPill.Size = new Size(360, 42);
            lblStatusPill.Text = "● BEKLİYOR";
            lblStatusPill.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lblStatusPill.ForeColor = Color.White;
            lblStatusPill.BackColor = Color.FromArgb(85, 85, 95);
            lblStatusPill.TextAlign = ContentAlignment.MiddleCenter;

            lblCountdown.Location = new Point(pnlBanner.Width - 230, 8);
            lblCountdown.Size = new Size(220, 54);
            lblCountdown.Text = "00:00";
            lblCountdown.Font = new Font("Consolas", 36F, FontStyle.Bold);
            lblCountdown.ForeColor = Color.White;
            lblCountdown.BackColor = Color.FromArgb(25, 25, 30);
            lblCountdown.TextAlign = ContentAlignment.MiddleCenter;
            lblCountdown.BorderStyle = BorderStyle.FixedSingle;

            pnlBanner.Controls.Add(lblBanner);
            pnlBanner.Controls.Add(lblStatusPill);
            pnlBanner.Controls.Add(lblCountdown);

            // AKTİF ADIM KONTROLLERİ (en altta)
            grpMachine.Location = new Point(8, 842);
            grpMachine.Size = new Size(COL_WIDTH - 16, 130);
            grpMachine.Text = "Aktif Adım Kontrolleri";
            grpMachine.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            grpMachine.BackColor = Color.White;

            lblStep.Location = new Point(15, 22);
            lblStep.Size = new Size(grpMachine.Width - 30, 24);
            lblStep.Text = "Adım: -  (boş)";
            lblStep.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblStep.ForeColor = Color.FromArgb(60, 60, 60);

            progress.Location = new Point(15, 50);
            progress.Size = new Size(grpMachine.Width - 30, 22);
            progress.Minimum = 0;
            progress.Maximum = 100;
            progress.Value = 0;

            pnlStatus.Location = new Point(0, 0);
            pnlStatus.Size = new Size(1, 1);
            pnlStatus.Visible = false;
            lblStatus.Location = new Point(0, 0);
            lblStatus.Size = new Size(1, 1);
            lblStatus.Text = "";
            lblStatus.Visible = false;

            int abtnY = 78;
            int abtnH = 44;
            int atotalBtnArea = grpMachine.Width - 30;
            int agap = 6;
            int abtnW = (atotalBtnArea - agap * 4) / 5;
            ConfigureBigButton(btnStart,    "▶ BAŞLAT",  Color.FromArgb(46, 160, 67), 15 + 0 * (abtnW + agap), abtnY, abtnW, abtnH);
            ConfigureBigButton(btnPause,    "❚❚ DURDUR", Color.FromArgb(230, 130, 50), 15 + 1 * (abtnW + agap), abtnY, abtnW, abtnH);
            ConfigureBigButton(btnResume,   "▶ DEVAM",   Color.FromArgb(46, 160, 67), 15 + 2 * (abtnW + agap), abtnY, abtnW, abtnH);
            ConfigureBigButton(btnExtend,   "+ EK SÜRE", Color.FromArgb(220, 180, 30), 15 + 3 * (abtnW + agap), abtnY, abtnW, abtnH);
            ConfigureBigButton(btnComplete, "✓ TAMAMLA", Color.FromArgb(60, 90, 180),  15 + 4 * (abtnW + agap), abtnY, abtnW, abtnH);

            grpMachine.Controls.Add(lblStep);
            grpMachine.Controls.Add(progress);
            grpMachine.Controls.Add(pnlStatus);
            grpMachine.Controls.Add(lblStatus);
            grpMachine.Controls.Add(btnStart);
            grpMachine.Controls.Add(btnPause);
            grpMachine.Controls.Add(btnResume);
            grpMachine.Controls.Add(btnExtend);
            grpMachine.Controls.Add(btnComplete);

            // İŞ EMRİ
            grpWO.Location = new Point(8, 84);
            grpWO.Size = new Size(COL_WIDTH - 16, 100);
            grpWO.Text = "İş Emri";
            grpWO.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            grpWO.BackColor = themeLight;

            var lblWoLabel = new Label
            {
                Text = "İş Emri:",
                Location = new Point(15, 26),
                AutoSize = true,
                Font = new Font("Segoe UI", 11F)
            };
            cmbWO.Location = new Point(95, 22);
            cmbWO.Size = new Size(560, 28);
            cmbWO.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbWO.Font = new Font("Segoe UI", 11F);

            btnLoadWO.Location = new Point(665, 18);
            btnLoadWO.Size = new Size(170, 36);
            btnLoadWO.Text = "YÜKLE";
            btnLoadWO.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            btnLoadWO.BackColor = theme;
            btnLoadWO.ForeColor = Color.White;
            btnLoadWO.FlatStyle = FlatStyle.Flat;
            btnLoadWO.FlatAppearance.BorderSize = 0;

            lblUrunAdi.Text = "Ürün: -";
            lblUrunAdi.Location = new Point(15, 64);
            lblUrunAdi.Size = new Size(COL_WIDTH - 230, 24);
            lblUrunAdi.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            lblUrunAdi.ForeColor = theme;

            lblUrunKodu.Text = "";
            lblUrunKodu.Location = new Point(15, 0);
            lblUrunKodu.Size = new Size(0, 0);
            lblUrunKodu.Visible = false;

            lblToplam.Text = "-";
            lblToplam.Location = new Point(COL_WIDTH - 210, 60);
            lblToplam.Size = new Size(190, 32);
            lblToplam.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblToplam.TextAlign = ContentAlignment.MiddleRight;
            lblToplam.ForeColor = theme;

            grpWO.Controls.Add(lblWoLabel);
            grpWO.Controls.Add(cmbWO);
            grpWO.Controls.Add(btnLoadWO);
            grpWO.Controls.Add(lblUrunAdi);
            grpWO.Controls.Add(lblUrunKodu);
            grpWO.Controls.Add(lblToplam);

            // HAMMADDELER
            grpMat.Location = new Point(8, 190);
            grpMat.Size = new Size(COL_WIDTH - 16, 280);
            grpMat.Text = "Hammaddeler  (kartlara tıklayın → Lot No girip onaylayın)";
            grpMat.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            grdMat.Visible = false;
            grdMat.Size = new Size(1, 1);
            grpMat.Controls.Add(grdMat);

            // 📋 TÜMÜ butonu — Hammaddelerin tamamını popup'ta açar
            var btnMatExpand = MakeExpandButton("📋 TÜMÜ", new Point(grpMat.Width - SCROLL_BTN_W - 100, 0), new Size(96, 22), theme);
            btnMatExpand.Click += (s, e) => OpenFullList(machineId, isSteps: false);
            grpMat.Controls.Add(btnMatExpand);

            // Liste paneli
            var flpMat = new FlowLayoutPanel
            {
                Location = new Point(8, 22),
                Size = new Size(grpMat.Width - 16 - SCROLL_BTN_W, grpMat.Height - 30),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(248, 248, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(4),
                Tag = "FlpMaterials_M" + machineId
            };
            grpMat.Controls.Add(flpMat);

            // ▲/▼ butonları
            int matBtnX = grpMat.Width - SCROLL_BTN_W + 4;
            int matInnerH = grpMat.Height - 30;
            int matBtnH = (matInnerH - 4) / 2;
            var btnMatUp = MakeScrollButton("▲", new Point(matBtnX, 22), new Size(SCROLL_BTN_W - 8, matBtnH));
            var btnMatDown = MakeScrollButton("▼", new Point(matBtnX, 22 + matBtnH + 4), new Size(SCROLL_BTN_W - 8, matBtnH));
            btnMatUp.Click   += (s, e) => ScrollFlow(flpMat, -100);
            btnMatDown.Click += (s, e) => ScrollFlow(flpMat,  100);
            grpMat.Controls.Add(btnMatUp);
            grpMat.Controls.Add(btnMatDown);

            // ADIMLAR
            grpSteps.Location = new Point(8, 476);
            grpSteps.Size = new Size(COL_WIDTH - 16, 360);
            grpSteps.Text = "Proses Adımları  (renkli kartlara tıklayın → işle)";
            grpSteps.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            grdSteps.Visible = false;
            grdSteps.Size = new Size(1, 1);
            grpSteps.Controls.Add(grdSteps);

            // 📋 TÜMÜ butonu
            var btnStepsExpand = MakeExpandButton("📋 TÜMÜ", new Point(grpSteps.Width - SCROLL_BTN_W - 100, 0), new Size(96, 22), theme);
            btnStepsExpand.Click += (s, e) => OpenFullList(machineId, isSteps: true);
            grpSteps.Controls.Add(btnStepsExpand);

            var flpSteps = new FlowLayoutPanel
            {
                Location = new Point(8, 22),
                Size = new Size(grpSteps.Width - 16 - SCROLL_BTN_W, grpSteps.Height - 30),
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(248, 248, 252),
                BorderStyle = BorderStyle.FixedSingle,
                Padding = new Padding(4),
                Tag = "FlpSteps_M" + machineId
            };
            grpSteps.Controls.Add(flpSteps);

            int stepsBtnX = grpSteps.Width - SCROLL_BTN_W + 4;
            int stepsInnerH = grpSteps.Height - 30;
            int stepsBtnH = (stepsInnerH - 4) / 2;
            var btnStepsUp = MakeScrollButton("▲", new Point(stepsBtnX, 22), new Size(SCROLL_BTN_W - 8, stepsBtnH));
            var btnStepsDown = MakeScrollButton("▼", new Point(stepsBtnX, 22 + stepsBtnH + 4), new Size(SCROLL_BTN_W - 8, stepsBtnH));
            btnStepsUp.Click   += (s, e) => ScrollFlow(flpSteps, -100);
            btnStepsDown.Click += (s, e) => ScrollFlow(flpSteps,  100);
            grpSteps.Controls.Add(btnStepsUp);
            grpSteps.Controls.Add(btnStepsDown);

            // Üretim Özeti paneli — Aktif Adım Kontrolleri'nin hemen üstüne
            var ozetPanel = new Controls.UcOzetPanel
            {
                Location = new Point(COL_WIDTH - 316, 842 - 286),
                Size = new Size(300, 280)
            };
            ozetPanel.DolumRequested += (s, e) =>
            {
                var wo = machineId == 1 ? _aktifIsEmriM1 : _aktifIsEmriM2;
                if (wo != null) OpenDolumDialog(wo);
            };

            if (machineId == 1) _ozetM1 = ozetPanel;
            else _ozetM2 = ozetPanel;

            // Tüm bileşenleri kolon paneline ekle
            parent.Controls.Add(pnlBanner);
            parent.Controls.Add(grpMachine);
            parent.Controls.Add(grpWO);
            parent.Controls.Add(grpMat);
            parent.Controls.Add(grpSteps);
            parent.Controls.Add(ozetPanel);
            ozetPanel.BringToFront();  // İş emri grubunun üzerinde görünsün
        }

        // ---------------------------------------------------------------
        // TAB 3 — Olay Kayıtları
        // ---------------------------------------------------------------
        private void BuildEventsTab()
        {
            this.GrpEventLog.Location = new Point(8, 8);
            this.GrpEventLog.Size = new Size(1840, 916);
            this.GrpEventLog.Text = "Üretim Olay Kayıtları";
            this.GrpEventLog.Font = new Font("Segoe UI", 11F, FontStyle.Bold);

            this.LblLogFile.Location = new Point(12, 28);
            this.LblLogFile.Size = new Size(1480, 22);
            this.LblLogFile.Text = "Log dosyası: -";
            this.LblLogFile.Font = new Font("Segoe UI", 9F, FontStyle.Italic);

            this.BtnRefreshEvents.Location = new Point(1510, 24);
            this.BtnRefreshEvents.Size = new Size(150, 32);
            this.BtnRefreshEvents.Text = "Yenile";
            this.BtnRefreshEvents.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.BtnRefreshEvents.Click += this.BtnRefreshEvents_Click;

            this.BtnOpenLogFolder.Location = new Point(1670, 24);
            this.BtnOpenLogFolder.Size = new Size(150, 32);
            this.BtnOpenLogFolder.Text = "Klasörü Aç";
            this.BtnOpenLogFolder.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            this.BtnOpenLogFolder.Click += this.BtnOpenLogFolder_Click;

            this.LstEvents.Location = new Point(12, 64);
            this.LstEvents.Size = new Size(1812, 840);
            this.LstEvents.Font = new Font("Consolas", 11F);
            this.LstEvents.ScrollAlwaysVisible = true;
            this.LstEvents.IntegralHeight = false;

            this.GrpEventLog.Controls.Add(this.LblLogFile);
            this.GrpEventLog.Controls.Add(this.BtnRefreshEvents);
            this.GrpEventLog.Controls.Add(this.BtnOpenLogFolder);
            this.GrpEventLog.Controls.Add(this.LstEvents);
            this.TabEvents.Controls.Add(this.GrpEventLog);
        }

        // ---------------------------------------------------------------
        // YARDIMCILAR
        // ---------------------------------------------------------------
        private static void ConfigureBigButton(Button b, string text, Color bg, int x, int y, int w, int h)
        {
            b.Location = new Point(x, y);
            b.Size = new Size(w, h);
            b.Text = text;
            b.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            b.BackColor = bg;
            b.ForeColor = Color.White;
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.UseCompatibleTextRendering = false;
        }

        private static Button MakeScrollButton(string text, Point loc, Size size)
        {
            var b = new Button
            {
                Location = loc,
                Size = size,
                Text = text,
                Font = new Font("Segoe UI Symbol", 22F, FontStyle.Bold),
                BackColor = Color.FromArgb(70, 80, 100),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                TabStop = false,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(95, 110, 140);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(45, 55, 75);
            return b;
        }

        private static Button MakeExpandButton(string text, Point loc, Size size, Color theme)
        {
            var b = new Button
            {
                Location = loc,
                Size = size,
                Text = text,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                BackColor = theme,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                TabStop = false,
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private static void ScrollFlow(FlowLayoutPanel flp, int delta)
        {
            if (flp == null) return;
            var vs = flp.VerticalScroll;
            if (!vs.Visible) return;
            int newValue = vs.Value + delta;
            if (newValue < vs.Minimum) newValue = vs.Minimum;
            if (newValue > vs.Maximum) newValue = vs.Maximum;
            vs.Value = newValue;
            vs.Value = newValue;   // çift set — WinForms quirk
            flp.PerformLayout();
        }
    }
}
