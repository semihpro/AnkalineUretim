using Modbus.Device;
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;
using WindowsFormsApp1.Tour;

namespace WindowsFormsApp1
{
    public partial class FrmMain : Form
    {
        // ============================================================
        // PLC İLETİŞİMİ
        // ============================================================
        private ModbusIpMaster Master;
        private TcpClient tcpClient;

        // Modbus parametreleri AppSettings'ten okunur — saha mühendisi PLC'deki gerçek
        // wiring'e göre Settings dialog'undan değiştirebilir.
        private static ushort ANALOG_START_ADDRESS { get { return AppSettings.AnalogStartAddress; } }
        private static ushort ANALOG_COUNT         { get { return AppSettings.AnalogCount; } }
        private static ushort DIGITAL_IN_START     { get { return AppSettings.DigitalInStart; } }
        private static ushort DIGITAL_IN_COUNT     { get { return AppSettings.DigitalInCount; } }
        private static ushort DIGITAL_OUT_START    { get { return AppSettings.DigitalOutStart; } }
        private static ushort DIGITAL_OUT_COUNT    { get { return AppSettings.DigitalOutCount; } }
        private static byte   SLAVE_ID             { get { return AppSettings.SlaveId; } }

        private static ushort COIL_M1 { get { return AppSettings.M1RunCoil; } }
        private static ushort COIL_M2 { get { return AppSettings.M2RunCoil; } }

        // ============================================================
        // ÜRETİM YÖNETİMİ — HER MAKİNE BAĞIMSIZ
        // ============================================================
        private readonly IRecipeRepository _recipeRepo;
        private readonly FileRunLogService _runLogSvc;
        private ProcessManager _pmM1;
        private ProcessManager _pmM2;

        // İki ayrı iş emri — Makine 1 ve Makine 2 için
        private Recipe _aktifIsEmriM1;
        private Recipe _aktifIsEmriM2;

        // Fiziksel motor durumu — TmrRead tarafından her tick güncellenir.
        // ProcessManager'da aktif adım yoksa bile bu bilgi UI'ya yansıtılır
        // (recovery senaryosu: kullanıcı "devam etsin" dediğinde makine
        //  fiziksel olarak çalışmaya devam eder ama PM state'i boştur).
        private bool _m1PhysicallyRunning;
        private bool _m2PhysicallyRunning;

        // Üretim Özeti panelleri (her makine kolonu için)
        private UcOzetPanel _ozetM1;
        private UcOzetPanel _ozetM2;

        // Wizard referansı — açıksa tekrar açılmasın
        private FrmUretimWizard _wizardAcik;

        public FrmMain()
        {
            // PLC ayarlarını yükle (varsa kayıtlı dosyadan)
            AppSettings.Load();

            InitializeComponent();
            BuildLayout();    // Karmaşık tab/banner/panel inşası — FrmMain.Layout.cs

            _recipeRepo = new SqliteRecipeRepository();
            _runLogSvc  = new FileRunLogService();
            _pmM1 = new ProcessManager(machineId: 1, yRunCoil: COIL_M1, logSvc: _runLogSvc);
            _pmM2 = new ProcessManager(machineId: 2, yRunCoil: COIL_M2, logSvc: _runLogSvc);

            _pmM1.StateChanged += (s, e) => {
                UpdateMachineUI(_pmM1, isM1: true);
                if (_aktifIsEmriM1 != null) FillStepCards(_aktifIsEmriM1, true);
            };
            _pmM1.Tick         += (s, e) => UpdateCountdownUI(_pmM1, LblM1Countdown, PrgM1);
            _pmM2.StateChanged += (s, e) => {
                UpdateMachineUI(_pmM2, isM1: false);
                if (_aktifIsEmriM2 != null) FillStepCards(_aktifIsEmriM2, false);
            };
            _pmM2.Tick         += (s, e) => UpdateCountdownUI(_pmM2, LblM2Countdown, PrgM2);
        }

        // ============================================================
        // FORM LOAD
        // ============================================================
        private void FrmMain_Load(object sender, EventArgs e)
        {
            // TAM EKRAN — Windows taskbar dahil ekranı kapla
            this.Bounds = Screen.PrimaryScreen.Bounds;
            this.TopMost = false;   // başka pencereleri engellemesin

            // AppSettings'ten default değerleri yükle
            TxtIP.Text      = AppSettings.DefaultIp;
            TxtPort.Text    = AppSettings.DefaultPort.ToString();
            TxtRefresh.Text = AppSettings.DefaultRefreshMs.ToString();

            // Her iki ComboBox'a da iş emri listesini doldur
            var list = _recipeRepo.Listele();
            foreach (var r in list)
            {
                CmbWO1.Items.Add(new ComboItem(r));
                CmbWO2.Items.Add(new ComboItem(r));
            }
            if (CmbWO1.Items.Count > 0) CmbWO1.SelectedIndex = 0;
            if (CmbWO2.Items.Count > 1) CmbWO2.SelectedIndex = 1; else if (CmbWO2.Items.Count > 0) CmbWO2.SelectedIndex = 0;

            BuildGridColumns(GrdMaterials1, isMaterials: true);
            BuildGridColumns(GrdSteps1, isMaterials: false);
            BuildGridColumns(GrdMaterials2, isMaterials: true);
            BuildGridColumns(GrdSteps2, isMaterials: false);

            UpdateMachineUI(_pmM1, isM1: true);
            UpdateMachineUI(_pmM2, isM1: false);

            LblLogFile.Text = "Log dosyası: " + _runLogSvc.AktifDosyaYolu;

            BeginInvoke((Action)TryAutoStartTour);
        }

        // ============================================================
        // TUR
        // ============================================================
        private TourManager _tour;
        private string TourFlagFile
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "RunLogs", "tour_completed.flag"); }
        }
        private void TryAutoStartTour()
        {
            _tour = new TourManager(this, AppTours.BuildFirstTimeTour(this)) { CompletionFlagFile = TourFlagFile };
            if (_tour.ShouldAutoStart()) _tour.Start();
        }
        private void BtnTour_Click(object sender, EventArgs e)
        {
            if (_tour != null && _tour.IsRunning) return;
            _tour = new TourManager(this, AppTours.BuildFirstTimeTour(this)) { CompletionFlagFile = TourFlagFile };
            _tour.Start();
        }

        private void BtnSettings_Click(object sender, EventArgs e)
        {
            if (Master != null)
            {
                MessageBox.Show("Ayarları değiştirmek için önce 'Bağlantıyı Kes' butonuna basın.",
                    "Bağlı Olduğunuz İçin Düzenlenemiyor", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new FrmSettings())
            {
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    // Default değerleri varsa kullanıcı IP/Port alanlarını boşsa doldur
                    if (string.IsNullOrWhiteSpace(TxtIP.Text)) TxtIP.Text = AppSettings.DefaultIp;
                    if (string.IsNullOrWhiteSpace(TxtPort.Text)) TxtPort.Text = AppSettings.DefaultPort.ToString();
                    if (string.IsNullOrWhiteSpace(TxtRefresh.Text)) TxtRefresh.Text = AppSettings.DefaultRefreshMs.ToString();

                    _runLogSvc.OlayYaz("-", null, "AYAR_DEGISTI",
                        "Ayarlar kaydedildi. M1 Coil=" + AppSettings.M1RunCoil +
                        ", M2 Coil=" + AppSettings.M2RunCoil + ", Slave=" + AppSettings.SlaveId);

                    MessageBox.Show(
                        "Ayarlar kaydedildi.\n\nYeni adresler bir sonraki bağlantıda devreye girecek.",
                        "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        // ============================================================
        // BAĞLANTI
        // ============================================================
        private void BtnConnect_Click(object sender, EventArgs e)
        {
            if (BtnConnect.Text == "Bağlan")
            {
                try
                {
                    tcpClient = new TcpClient();
                    tcpClient.Connect(TxtIP.Text, Convert.ToInt32(TxtPort.Text));
                    Master = ModbusIpMaster.CreateIp(tcpClient);

                    // Settings'ten en güncel coil adreslerini al
                    _pmM1.YRunCoil = COIL_M1;
                    _pmM2.YRunCoil = COIL_M2;
                    _pmM1.SetMaster(Master);
                    _pmM2.SetMaster(Master);

                    BtnConnect.Text = "Bağlantıyı Kes";
                    BtnConnect.BackColor = Color.FromArgb(190, 50, 50);
                    LblStatus.Text = "● Bağlı";
                    LblStatus.ForeColor = Color.Green;
                    _runLogSvc.OlayYaz("-", null, "BAGLAN", "PLC bağlantısı kuruldu: " + TxtIP.Text + ":" + TxtPort.Text);

                    // RECOVERY: Bağlantı sonrası coil'leri oku — uygulama önce kapanmışsa
                    //          ve makine fiziksel olarak hala çalışıyorsa operatörü uyar.
                    CheckRunningMachinesOnConnect();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Bağlantı hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else { Disconnect(); }
        }

        /// <summary>
        /// Bağlantı kurulduğunda PLC'deki Y çıkışlarını okur. Eğer Y0 veya Y2 ON ise
        /// bu, uygulama önceden kapanmışken makine hala çalışıyor demektir.
        /// Operatöre uyarır ve durdurma seçeneği sunar.
        /// </summary>
        private void CheckRunningMachinesOnConnect()
        {
            try
            {
                var coils = Master.ReadCoils(SLAVE_ID, DIGITAL_OUT_START, DIGITAL_OUT_COUNT);
                bool m1Run = coils.Length > 0 && coils[0];
                bool m2Run = coils.Length > 2 && coils[2];

                if (!m1Run && !m2Run) return;   // her şey normal, sessizce devam

                var sb = new System.Text.StringBuilder();
                sb.AppendLine("⚠ DİKKAT — Makine fiziksel olarak çalışıyor görünüyor!");
                sb.AppendLine();
                sb.AppendLine("Uygulama önceden kapanmış olabilir veya başka bir bilgisayardan başlatılmış olabilir.");
                sb.AppendLine("PLC çıkışları:");
                if (m1Run) sb.AppendLine("  • Makine 1 (Y0) → AÇIK");
                if (m2Run) sb.AppendLine("  • Makine 2 (Y2) → AÇIK");
                sb.AppendLine();
                sb.AppendLine("Ne yapmak istersiniz?");
                sb.AppendLine();
                sb.AppendLine("EVET = Makineleri DURDUR (güvenli seçim)");
                sb.AppendLine("HAYIR = Makinelerin çalışmasına izin ver (sadece izle)");

                var ans = MessageBox.Show(sb.ToString(),
                    "Çalışan Makine Tespit Edildi",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (ans == DialogResult.Yes)
                {
                    if (m1Run) Master.WriteSingleCoil(SLAVE_ID, COIL_M1, false);
                    if (m2Run) Master.WriteSingleCoil(SLAVE_ID, COIL_M2, false);
                    _m1PhysicallyRunning = false;
                    _m2PhysicallyRunning = false;
                    _runLogSvc.OlayYaz("-", null, "RECOVERY_STOP",
                        (m1Run ? "M1 " : "") + (m2Run ? "M2 " : "") + "→ güvenlik için durduruldu");
                    MessageBox.Show("Makineler güvenle durduruldu.", "Bilgi",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    // Operatör "çalışmaya devam et" dedi → UI'yı motorun fiziksel
                    // durumuna göre güncelle (sarı uyarı + MANUEL ÇALIŞIYOR pill)
                    _m1PhysicallyRunning = m1Run;
                    _m2PhysicallyRunning = m2Run;
                    UpdateMachineUI(_pmM1, isM1: true);
                    UpdateMachineUI(_pmM2, isM1: false);
                    _runLogSvc.OlayYaz("-", null, "RECOVERY_KEEP",
                        "Operatör çalışmaya devam etmeyi seçti " +
                        (m1Run ? "[M1 ON]" : "") + (m2Run ? "[M2 ON]" : ""));
                }

                // Periyodik okumayı otomatik başlat — UI canlı senkron olsun
                if (!TmrRead.Enabled)
                {
                    int interval; if (!int.TryParse(TxtRefresh.Text, out interval)) interval = 500;
                    TmrRead.Interval = Math.Max(100, interval);
                    TmrRead.Enabled = true;
                    BtnRead.Text = "Okumayı Durdur";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Recovery kontrolü sırasında hata: " + ex.Message,
                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void Disconnect()
        {
            TmrRead.Enabled = false;
            BtnRead.Text = "Okumayı Başlat";

            if (Master != null) { Master.Dispose(); Master = null; }
            if (tcpClient != null) { tcpClient.Close(); tcpClient = null; }

            BtnConnect.Text = "Bağlan";
            BtnConnect.BackColor = Color.FromArgb(46, 160, 67);
            LblStatus.Text = "● Bağlı Değil";
            LblStatus.ForeColor = Color.Red;
            _runLogSvc.OlayYaz("-", null, "BAGLANTI_KES", "PLC bağlantısı kapatıldı");
        }

        private void BtnRead_Click(object sender, EventArgs e)
        {
            if (Master == null) { MessageBox.Show("Önce PLC'ye bağlanın.", "Uyarı"); return; }
            if (BtnRead.Text == "Okumayı Başlat")
            {
                BtnRead.Text = "Okumayı Durdur";
                int interval; if (!int.TryParse(TxtRefresh.Text, out interval)) interval = 500;
                TmrRead.Interval = Math.Max(100, interval);
                TmrRead.Enabled = true;
            }
            else { BtnRead.Text = "Okumayı Başlat"; TmrRead.Enabled = false; }
        }

        private void TmrRead_Tick(object sender, EventArgs e)
        {
            try
            {
                var analogValues = Master.ReadHoldingRegisters(SLAVE_ID, ANALOG_START_ADDRESS, ANALOG_COUNT);
                LblAnalog1.Text = ConvertAnalogValue(analogValues[0]);
                LblAnalog2.Text = ConvertAnalogValue(analogValues[1]);
                LblAnalog3.Text = ConvertAnalogValue(analogValues[2]);
                LblAnalog4.Text = ConvertAnalogValue(analogValues[3]);

                var inputs = Master.ReadInputs(SLAVE_ID, DIGITAL_IN_START, DIGITAL_IN_COUNT);
                var lblXValues = new[] { LblX0, LblX1, LblX2, LblX3, LblX4, LblX5, LblX6, LblX7 };
                var pnlXIndic  = new[] { PnlX0, PnlX1, PnlX2, PnlX3, PnlX4, PnlX5, PnlX6, PnlX7 };
                for (int i = 0; i < inputs.Length && i < 8; i++)
                {
                    lblXValues[i].Text = inputs[i] ? "1" : "0";
                    pnlXIndic[i].BackColor = inputs[i] ? Color.Lime : Color.FromArgb(64, 64, 64);
                }

                var outputs = Master.ReadCoils(SLAVE_ID, DIGITAL_OUT_START, DIGITAL_OUT_COUNT);

                // Y0 / Y2 → motor çalışıyor mu? (fiziksel)
                bool newM1Run = outputs.Length > 0 && outputs[0];
                bool newM2Run = outputs.Length > 2 && outputs[2];

                // Durum değişti mi? Değiştiyse UI'yı güncelle.
                if (newM1Run != _m1PhysicallyRunning)
                {
                    _m1PhysicallyRunning = newM1Run;
                    UpdateMachineUI(_pmM1, isM1: true);
                }
                if (newM2Run != _m2PhysicallyRunning)
                {
                    _m2PhysicallyRunning = newM2Run;
                    UpdateMachineUI(_pmM2, isM1: false);
                }

                // Y1 / Y3 → fault sinyali
                if (outputs.Length >= 2 && outputs[1] && _pmM1.AktifAdim != null && _pmM1.Durum != StepStatus.Ariza)
                    _pmM1.Ariziye_Geldi("Y1 fault sinyali tetiklendi");
                if (outputs.Length >= 4 && outputs[3] && _pmM2.AktifAdim != null && _pmM2.Durum != StepStatus.Ariza)
                    _pmM2.Ariziye_Geldi("Y3 fault sinyali tetiklendi");
            }
            catch (Exception ex)
            {
                TmrRead.Enabled = false;
                Disconnect();
                MessageBox.Show("Okuma hatası: " + ex.Message + "\nBağlantı kesildi.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string ConvertAnalogValue(ushort rawValue)
        {
            decimal val = Convert.ToDecimal(rawValue);
            return (val / 10).ToString("0.0");
        }

        // ============================================================
        // İŞ EMRİ YÜKLEME — HER MAKİNE İÇİN AYRI
        // ============================================================
        private void BtnLoadWO1_Click(object sender, EventArgs e) { LoadWorkOrder(isM1: true); }
        private void BtnLoadWO2_Click(object sender, EventArgs e) { LoadWorkOrder(isM1: false); }

        private void LoadWorkOrder(bool isM1)
        {
            var combo = isM1 ? CmbWO1 : CmbWO2;
            var item = combo.SelectedItem as ComboItem;
            if (item == null) return;

            // ⚠ Çalışıyorken yeniden yüklemeyi engelle
            var pm = isM1 ? _pmM1 : _pmM2;
            if (pm.AktifAdim != null && pm.Durum != StepStatus.Tamamlandi)
            {
                MessageBox.Show("Makine " + (isM1 ? 1 : 2) + " bir adımda meşgul. Önce o adımı tamamlayın.",
                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // İlgili makineye bağlı reçete kopyası — adım durumları bağımsız
            var recipe = item.Recipe;

            // Reçeteyi DERİN KOPYALA — iki makineye aynı şablon yüklenirse
            // adım durumları çakışmasın diye her makine kendi instance'ı kullanır.
            var clone = recipe.Clone();

            if (isM1)
            {
                _aktifIsEmriM1 = clone;
                LblUrunAdi1.Text  = "Ürün: " + clone.UrunAdi;
                LblUrunKodu1.Text = "Kod: " + clone.UrunKodu + "    |    Form: " + clone.FormNo;
                LblToplam1.Text   = clone.ToplamKg.ToString("0.000") + " kg";
                FillMaterialCards(clone, isM1: true);
                FillStepCards(clone, isM1: true);
            }
            else
            {
                _aktifIsEmriM2 = clone;
                LblUrunAdi2.Text  = "Ürün: " + clone.UrunAdi;
                LblUrunKodu2.Text = "Kod: " + clone.UrunKodu + "    |    Form: " + clone.FormNo;
                LblToplam2.Text   = clone.ToplamKg.ToString("0.000") + " kg";
                FillMaterialCards(clone, isM1: false);
                FillStepCards(clone, isM1: false);
            }

            // UI durum yenile → butonlar uygun hale gelsin
            UpdateMachineUI(isM1 ? _pmM1 : _pmM2, isM1);

            // Özet panelini güncelle
            var ozetPanel = isM1 ? _ozetM1 : _ozetM2;
            if (ozetPanel != null) ozetPanel.Guncelle(clone);

            _runLogSvc.OlayYaz(clone.Id, isM1 ? 1 : 2, "IS_EMRI_YUKLE",
                clone.UrunAdi + " (" + clone.UrunKodu + ") yüklendi");

            // Üretim Wizard — makine seçimini kendi içinde yapar
            // (bu satır gereksiz oldu ama LoadWorkOrder'ın mevcut akışını bozmamak için bırakıldı)
        }

        // ============================================================
        // GRID YARDIMCI METODLARI
        // ============================================================
        private void BuildGridColumns(DataGridView grid, bool isMaterials)
        {
            grid.Columns.Clear();
            if (isMaterials)
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "S", DataPropertyName = "SiraNo", FillWeight = 6 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "%", DataPropertyName = "Yuzde", FillWeight = 10 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Hammadde", DataPropertyName = "Ad", FillWeight = 22 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Lot No", DataPropertyName = "LotNo", FillWeight = 22 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "kg", DataPropertyName = "MiktarKg", FillWeight = 18 });
                grid.Columns.Add(new DataGridViewCheckBoxColumn { HeaderText = "Yüklendi", DataPropertyName = "Yuklendi", FillWeight = 22 });
            }
            else
            {
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Adım", DataPropertyName = "AdimNo", FillWeight = 8 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tip", DataPropertyName = "Tip", FillWeight = 18 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Açıklama", DataPropertyName = "Aciklama", FillWeight = 36 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mak.", DataPropertyName = "MakinaId", FillWeight = 8 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "dk", DataPropertyName = "HedefSureDk", FillWeight = 10 });
                grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Durum", DataPropertyName = "Durum", FillWeight = 20 });
            }
        }

        private void FillGrid(DataGridView grid, System.Collections.IList data)
        {
            var bs = new BindingSource(); bs.DataSource = data;
            grid.AutoGenerateColumns = false;
            grid.DataSource = bs;
        }

        /// <summary>
        /// Hammadde kartlarını ilgili FlowLayoutPanel'e doldurur.
        /// </summary>
        private void FillMaterialCards(Recipe wo, bool isM1)
        {
            var flp = FindFlow(isM1 ? GrpMat1 : GrpMat2, "FlpMaterials_M" + (isM1 ? 1 : 2));
            if (flp == null) return;

            flp.SuspendLayout();
            flp.Controls.Clear();

            // Liste satırı genişliği (Adımlar paneli ile aynı mantık)
            int width = flp.ClientSize.Width - flp.Padding.Horizontal -
                (flp.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0) - 8;

            Color theme = isM1 ? Color.FromArgb(30, 90, 160) : Color.FromArgb(220, 110, 35);
            foreach (var m in wo.Hammaddeler)
            {
                var kart = new HammaddeKart(m, theme) { Width = width };
                kart.CardClicked += (s, ev) => OpenMaterialDialog(kart, theme);
                flp.Controls.Add(kart);
            }
            flp.ResumeLayout();

            UpdateMatHeader(wo, isM1);
        }

        /// <summary>
        /// Hammadde grup başlığını "Hammaddeler [X/Y yüklendi]" formatında günceller.
        /// </summary>
        private void UpdateMatHeader(Recipe wo, bool isM1)
        {
            var grp = isM1 ? GrpMat1 : GrpMat2;
            int total = wo.Hammaddeler.Count;
            int done  = wo.Hammaddeler.Count(h => h.Yuklendi);
            grp.Text = string.Format("Hammaddeler   [{0}/{1} yüklendi]   (kartlara tıklayın → Lot No girin)", done, total);
        }

        /// <summary>
        /// Adımlar grup başlığını "Proses Adımları [X/Y tamamlandı]" formatında günceller.
        /// </summary>
        private void UpdateStepHeader(Recipe wo, bool isM1)
        {
            var grp = isM1 ? GrpSteps1 : GrpSteps2;
            int total = wo.Adimlar.Count;
            int done  = wo.Adimlar.Count(s => s.Durum == Models.StepStatus.Tamamlandi);
            grp.Text = string.Format("Proses Adımları   [{0}/{1} tamamlandı]   (renkli kartlara tıklayın)", done, total);
        }

        private void OpenMaterialDialog(HammaddeKart kart, Color theme)
        {
            using (var dlg = new FrmHammaddeYukle(kart.Material, theme))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Updated)
                {
                    kart.Refresh(dlg.Material);
                    // Hangi makineye ait olduğunu bul → header güncelle
                    bool isM1 = (_aktifIsEmriM1 != null && _aktifIsEmriM1.Hammaddeler.Contains(dlg.Material));
                    bool isM2 = (_aktifIsEmriM2 != null && _aktifIsEmriM2.Hammaddeler.Contains(dlg.Material));
                    if (isM1) UpdateMatHeader(_aktifIsEmriM1, true);
                    if (isM2) UpdateMatHeader(_aktifIsEmriM2, false);

                    string isemriId = isM1 ? _aktifIsEmriM1.Id
                                     : (isM2 ? _aktifIsEmriM2.Id : "-");
                    _runLogSvc.OlayYaz(isemriId, null, "HAMMADDE",
                        string.Format("Hammadde {0} ({1}) Lot:{2} Yüklendi:{3}",
                            dlg.Material.SiraNo, dlg.Material.Ad,
                            dlg.Material.LotNo ?? "-", dlg.Material.Yuklendi));

                    // Özet paneli güncelle
                    if (isM1 && _ozetM1 != null) _ozetM1.Guncelle(_aktifIsEmriM1);
                    if (isM2 && _ozetM2 != null) _ozetM2.Guncelle(_aktifIsEmriM2);
                }
            }
        }

        /// <summary>
        /// Dolum Özeti dialog'unu açar. Üretim tamamlandığında veya
        /// özet panelindeki "Dolum Özeti" butonundan çağrılır.
        /// </summary>
        private void OpenDolumDialog(Recipe wo)
        {
            using (var dlg = new FrmDolum(wo))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Onaylandi)
                {
                    _runLogSvc.OlayYaz(wo.Id, null, "DOLUM",
                        string.Format("Dolum onaylandı — {0} satır, toplam {1} kg",
                            dlg.Dolumlar.Count,
                            dlg.Dolumlar.Sum(d => d.ToplamKg).ToString("0.000")));
                }
            }
        }

        /// <summary>
        /// Adım kartlarını ilgili FlowLayoutPanel'e doldurur. Buton görünümlü kartlar.
        /// </summary>
        private void FillStepCards(Recipe wo, bool isM1)
        {
            var flp = FindFlow(isM1 ? GrpSteps1 : GrpSteps2, "FlpSteps_M" + (isM1 ? 1 : 2));
            if (flp == null) return;

            flp.SuspendLayout();
            flp.Controls.Clear();
            int width = flp.ClientSize.Width - flp.Padding.Horizontal -
                (flp.VerticalScroll.Visible ? SystemInformation.VerticalScrollBarWidth : 0) - 8;

            foreach (var step in wo.Adimlar)
            {
                var kart = new AdimKart(step) { Width = width };
                var capturedStep = step;
                kart.ActionRequested += (s, ev) => HandleStepAction(capturedStep, kart, isM1);
                flp.Controls.Add(kart);
            }
            flp.ResumeLayout();

            UpdateStepHeader(wo, isM1);
        }

        /// <summary>Adım kartına tıklanınca tipine göre uygun aksiyonu çalıştırır.</summary>
        private void HandleStepAction(ProcessStep step, AdimKart kart, bool isM1)
        {
            var pm = isM1 ? _pmM1 : _pmM2;
            var wo = isM1 ? _aktifIsEmriM1 : _aktifIsEmriM2;
            if (wo == null) return;

            // 1. Tamamlandı durumu → GERİ AL onayı
            if (step.Durum == StepStatus.Tamamlandi)
            {
                if (step.Tip == StepType.Karistirma)
                {
                    MessageBox.Show(
                        "Karıştırma adımı geri alınamaz — kayıt zaten yazıldı.\n\n" +
                        "Bu adımı yeniden çalıştırmak için iş emrini yeniden yükleyin.",
                        "Geri Alınamaz", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var ans = MessageBox.Show(
                    "Adım " + step.AdimNo + " (" + step.Tip + ") tamamlandı durumundan\n" +
                    "Bekliyor durumuna alınacak.\n\nDevam edilsin mi?",
                    "Geri Alma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;

                step.Durum = StepStatus.Bekliyor;
                _runLogSvc.OlayYaz(wo.Id, isM1 ? 1 : 2, "ADIM_GERI_AL",
                    "Adım " + step.AdimNo + " (" + step.Tip + ") tekrar Bekliyor'a alındı");
                kart.Refresh(step);
                UpdateStepHeader(wo, isM1);
                return;
            }

            // 2. Bekliyor → tipine göre aksiyon
            if (step.Durum != StepStatus.Bekliyor) return;

            switch (step.Tip)
            {
                case StepType.Karistirma:
                    // Karıştırma → ProcessManager üzerinden başlat
                    StartStepFromCard(pm, isM1 ? 1 : 2, wo, step, isM1);
                    break;

                case StepType.HammaddeEkleme:
                    {
                        // Hangi hammaddeler bu adıma ait — özet göster
                        string mList = "";
                        if (step.HammaddeSiraNolari != null && step.HammaddeSiraNolari.Count > 0)
                        {
                            foreach (var sn in step.HammaddeSiraNolari)
                            {
                                var m = wo.Hammaddeler.Find(h => h.SiraNo == sn);
                                if (m != null) mList += "  • " + m.SiraNo + ") " + m.Ad +
                                    " — " + m.MiktarKg.ToString("0.000") + " kg" +
                                    (m.Yuklendi ? "  ✓" : "  ●") + Environment.NewLine;
                            }
                        }
                        var ans = MessageBox.Show(
                            "Adım " + step.AdimNo + ": " + step.Aciklama + "\n\n" +
                            "Bu adıma ait hammaddeler:\n" + mList + "\n" +
                            "Tüm hammaddeleri yüklediniz mi? (Adım tamamlandı işaretlenecek)",
                            "Hammadde Ekleme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (ans != DialogResult.Yes) return;

                        step.Durum = StepStatus.Tamamlandi;
                        _runLogSvc.OlayYaz(wo.Id, isM1 ? 1 : 2, "HAMMADDE_EKLE",
                            "Adım " + step.AdimNo + " — Hammadde ekleme tamamlandı");
                        kart.Refresh(step);
                        UpdateStepHeader(wo, isM1);
                    }
                    break;

                case StepType.LabNumune:
                    {
                        var ans = MessageBox.Show(
                            "Adım " + step.AdimNo + ": " + step.Aciklama + "\n\n" +
                            "Lab numunesi alındı ve onayı geldi mi?\n" +
                            "(Adım tamamlandı işaretlenecek)",
                            "Lab Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (ans != DialogResult.Yes) return;

                        step.Durum = StepStatus.Tamamlandi;
                        _runLogSvc.OlayYaz(wo.Id, isM1 ? 1 : 2, "LAB_ONAY",
                            "Adım " + step.AdimNo + " — Lab numunesi onaylandı");
                        kart.Refresh(step);
                        UpdateStepHeader(wo, isM1);
                    }
                    break;

                case StepType.Bekleme:
                case StepType.ManuelOnay:
                    {
                        var ans = MessageBox.Show(
                            "Adım " + step.AdimNo + ": " + step.Aciklama + "\n\n" +
                            "Bu adımı tamamlandı olarak işaretle?",
                            "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (ans != DialogResult.Yes) return;

                        step.Durum = StepStatus.Tamamlandi;
                        _runLogSvc.OlayYaz(wo.Id, isM1 ? 1 : 2, "MANUEL_TAMAM",
                            "Adım " + step.AdimNo + " (" + step.Tip + ") tamamlandı");
                        kart.Refresh(step);
                        UpdateStepHeader(wo, isM1);
                    }
                    break;
            }
        }

        /// <summary>Adım kartından gelen Karıştırma başlatma — StartStepFor benzer ama önceden seçilmiş step ile.</summary>
        private void StartStepFromCard(ProcessManager pm, int makinaId, Recipe wo, ProcessStep step, bool isM1)
        {
            if (Master == null)
            {
                MessageBox.Show(
                    "PLC'ye bağlı değilsiniz!\n\n'Bağlantı && Sensörler' sekmesinden Bağlan deyin.",
                    "Bağlantı Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (pm.AktifAdim != null && pm.Durum != StepStatus.Tamamlandi)
            {
                MessageBox.Show(
                    "Makine " + makinaId + " şu anda meşgul (" + pm.Durum + ").\n\n" +
                    "Önce mevcut adımı tamamlayın.",
                    "Makine Meşgul", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            var ans = MessageBox.Show(
                "Adım " + step.AdimNo + ": " + step.Aciklama + "\n\n" +
                "Süre: " + step.HedefSureDk.ToString("0.#") + " dk\n" +
                "Makine: " + makinaId + "\n\n" +
                "Bu adımı şimdi başlatmak istediğinize emin misiniz?",
                "Adım Başlatma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes) return;

            step.MakinaId = makinaId;
            try
            {
                pm.StartStep(wo, step, Environment.UserName);
                FillStepCards(wo, isM1);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Başlatma hatası: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        /// <summary>FlowLayoutPanel'i Tag ile bul.</summary>
        private FlowLayoutPanel FindFlow(Control parent, string tag)
        {
            foreach (Control c in parent.Controls)
            {
                if (c is FlowLayoutPanel && c.Tag != null && c.Tag.ToString() == tag)
                    return (FlowLayoutPanel)c;
            }
            return null;
        }

        // ============================================================
        // MAKİNE BUTONLARI — HER MAKİNE BAĞIMSIZ
        // ============================================================
        private void BtnM1Start_Click(object sender, EventArgs e)    { StartFirstAvailable(_pmM1, 1, _aktifIsEmriM1, isM1: true); }
        private void BtnM1Pause_Click(object sender, EventArgs e)    { HandlePauseClick(_pmM1, isM1: true); }
        private void BtnM1Resume_Click(object sender, EventArgs e)   { if (!CanInteract(_pmM1, "Devam")) return; _pmM1.DevamEt(); }
        private void BtnM1Extend_Click(object sender, EventArgs e)   { if (!CanInteract(_pmM1, "Ek Süre")) return; EkSureDialog(_pmM1, _aktifIsEmriM1, isM1: true); }
        private void BtnM1Complete_Click(object sender, EventArgs e) { if (!CanInteract(_pmM1, "Tamamla")) return; TamamlaConfirm(_pmM1, isM1: true); }

        private void BtnM2Start_Click(object sender, EventArgs e)    { StartFirstAvailable(_pmM2, 2, _aktifIsEmriM2, isM1: false); }
        private void BtnM2Pause_Click(object sender, EventArgs e)    { HandlePauseClick(_pmM2, isM1: false); }
        private void BtnM2Resume_Click(object sender, EventArgs e)   { if (!CanInteract(_pmM2, "Devam")) return; _pmM2.DevamEt(); }
        private void BtnM2Extend_Click(object sender, EventArgs e)   { if (!CanInteract(_pmM2, "Ek Süre")) return; EkSureDialog(_pmM2, _aktifIsEmriM2, isM1: false); }
        private void BtnM2Complete_Click(object sender, EventArgs e) { if (!CanInteract(_pmM2, "Tamamla")) return; TamamlaConfirm(_pmM2, isM1: false); }

        /// <summary>
        /// DURDUR butonu — iki senaryoyu da yönetir:
        ///   1. Aktif adım var → ManuelDurdur (pause + sebep diyalog)
        ///   2. Aktif adım yok ama motor manuel çalışıyor → motoru durdur (Y kapat)
        /// </summary>
        private void HandlePauseClick(ProcessManager pm, bool isM1)
        {
            if (Master == null) { CanInteract(pm, "Durdur"); return; }

            bool physRun = isM1 ? _m1PhysicallyRunning : _m2PhysicallyRunning;

            if (pm.AktifAdim == null && physRun)
            {
                // MANUEL DURDURMA — uygulama state'i yok, sadece motoru kapat
                var ans = MessageBox.Show(
                    "Makine " + pm.MakinaId + " uygulamanın bilgisi dışında çalışıyor (manuel/kurtarma modu).\n\n" +
                    "Motoru durdurmak istediğinizden emin misiniz?",
                    "Manuel Motor Durdurma", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ans != DialogResult.Yes) return;

                try
                {
                    Master.WriteSingleCoil(SLAVE_ID, pm.YRunCoil, false);
                    _runLogSvc.OlayYaz("-", pm.MakinaId, "MANUEL_DURDUR",
                        "Operatör manuel modda motoru durdurdu (Y" + (pm.MakinaId == 1 ? "0" : "2") + " OFF)");
                    // Bir sonraki TmrRead tick'inde _mXPhysicallyRunning false olur ve UI yenilenir
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Durdurma hatası: " + ex.Message, "Hata");
                }
                return;
            }

            // Normal pause — aktif adım var
            if (!CanInteract(pm, "Durdur")) return;
            ManuelDurdurDialog(pm);
        }

        /// <summary>
        /// Pause/Resume/Extend/Complete butonları için ortak kontrol.
        /// Eğer aktif adım yoksa veya PLC bağlı değilse net mesaj gösterir.
        /// </summary>
        private bool CanInteract(ProcessManager pm, string aksiyonAdi)
        {
            if (Master == null)
            {
                MessageBox.Show("PLC'ye bağlı değilsiniz.\n\n'Bağlantı && Sensörler' sekmesinden Bağlan deyin.",
                    "Bağlantı Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (pm.AktifAdim == null)
            {
                MessageBox.Show(
                    "Makine " + pm.MakinaId + " için aktif bir adım yok.\n\n" +
                    "Önce 'BAŞLAT' ile bir adım başlatın, sonra '" + aksiyonAdi + "' butonu kullanılabilir.",
                    "Aktif Adım Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            return true;
        }

        /// <summary>
        /// BAŞLAT butonu (Aktif Adım panelinde) → İlk uygun Karistirma adımını başlatır.
        /// Operatör belirli bir adımı seçmek isterse Adımlar listesinden ilgili kartı tıklar.
        /// </summary>
        private void StartFirstAvailable(ProcessManager pm, int makinaId, Recipe wo, bool isM1)
        {
            // 1. PLC bağlantı kontrolü
            if (Master == null)
            {
                MessageBox.Show(
                    "PLC'ye bağlı değilsiniz!\n\n" +
                    "Lütfen önce 'Bağlantı && Sensörler' sekmesinden\n" +
                    "Bağlan butonuna basın.",
                    "Bağlantı Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 2. İş emri kontrolü
            if (wo == null)
            {
                MessageBox.Show(
                    "Makine " + makinaId + " için iş emri yüklenmemiş!\n\n" +
                    "1) Üst kısımdan reçete seçin\n" +
                    "2) 'YÜKLE' butonuna basın\n" +
                    "3) Sonra tekrar 'BAŞLAT' deyin.",
                    "İş Emri Yok", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // 3. Zaten meşgul mü?
            if (pm.AktifAdim != null && pm.Durum != StepStatus.Tamamlandi)
            {
                MessageBox.Show(
                    "Makine " + makinaId + " şu anda meşgul (" + pm.Durum + ").\n\n" +
                    "Önce mevcut adımı tamamlayın veya durdurun.",
                    "Makine Meşgul", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // İlk Bekliyor Karistirma adımını otomatik seç
            var step = wo.Adimlar.FirstOrDefault(s =>
                s.Tip == StepType.Karistirma &&
                (!s.MakinaId.HasValue || s.MakinaId == makinaId) &&
                s.Durum == StepStatus.Bekliyor);

            if (step == null)
            {
                MessageBox.Show(
                    "Başlatılacak Karistirma adımı bulunamadı.\n\n" +
                    "• Bu reçetede Makine " + makinaId + " için bekleyen Karistirma yok\n" +
                    "• Belirli bir adım için Adımlar listesindeki kartına tıklayın",
                    "Adım Bulunamadı", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            // Onay diyalogu
            var ans = MessageBox.Show(
                "Adım " + step.AdimNo + ": " + step.Aciklama + "\n\n" +
                "Süre: " + step.HedefSureDk.ToString("0.#") + " dk\n" +
                "Makine: " + makinaId + "\n\nBaşlatılsın mı?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans != DialogResult.Yes) return;

            step.MakinaId = makinaId;
            try
            {
                pm.StartStep(wo, step, Environment.UserName);
                FillStepCards(wo, isM1);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Başlatma hatası: " + ex.Message, "Hata",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ManuelDurdurDialog(ProcessManager pm)
        {
            using (var dlg = new FrmDurusReason())
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    try { pm.ManuelDurdur(dlg.SelectedReason, dlg.Aciklama); }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Hata"); }
        }

        private void EkSureDialog(ProcessManager pm, Recipe wo, bool isM1)
        {
            using (var dlg = new FrmEkSure())
                if (dlg.ShowDialog(this) == DialogResult.OK)
                    try { pm.EkSureEkle(dlg.SaniyeEklenecek, dlg.Sebep); if (wo != null) FillStepCards(wo, isM1); }
                    catch (Exception ex) { MessageBox.Show(ex.Message, "Hata"); }
        }

        private void TamamlaConfirm(ProcessManager pm, bool isM1)
        {
            if (pm.AktifAdim == null) return;
            var ans = MessageBox.Show(
                "Makine " + pm.MakinaId + " — Adım " + pm.AktifAdim.AdimNo + " tamamlanacak.\n\nDevam edilsin mi?",
                "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (ans == DialogResult.Yes)
            {
                var wo = isM1 ? _aktifIsEmriM1 : _aktifIsEmriM2;
                pm.Tamamla(RunResult.BasariylaTamamlandi, "Operatör onayı");
                if (wo != null) FillStepCards(wo, isM1);
            }
        }

        // ============================================================
        // MAKİNE UI GÜNCELLEME — HANGİ MAKİNE NE DURUMDA, BÜYÜK GÖSTERGE
        // ============================================================
        private void UpdateMachineUI(ProcessManager pm, bool isM1)
        {
            Label lblStep        = isM1 ? LblM1Step      : LblM2Step;
            Label lblCountdown   = isM1 ? LblM1Countdown : LblM2Countdown;
            ProgressBar progress = isM1 ? PrgM1          : PrgM2;
            Label lblStatus      = isM1 ? LblM1Status    : LblM2Status;
            Panel pnlStatus      = isM1 ? PnlM1Status    : PnlM2Status;
            Label lblPill        = isM1 ? LblM1StatusPill: LblM2StatusPill;
            Panel colPanel       = isM1 ? PnlColM1       : PnlColM2;
            Color colTheme       = isM1 ? Color.FromArgb(30, 90, 160) : Color.FromArgb(220, 110, 35);

            Button bStart    = isM1 ? BtnM1Start    : BtnM2Start;
            Button bPause    = isM1 ? BtnM1Pause    : BtnM2Pause;
            Button bResume   = isM1 ? BtnM1Resume   : BtnM2Resume;
            Button bExtend   = isM1 ? BtnM1Extend   : BtnM2Extend;
            Button bComplete = isM1 ? BtnM1Complete : BtnM2Complete;

            if (pm.AktifAdim == null)
            {
                // Aktif adım yok ama fiziksel motor durumu nedir?
                bool physRun = isM1 ? _m1PhysicallyRunning : _m2PhysicallyRunning;

                if (physRun)
                {
                    // RECOVERY DURUMU: Motor PLC'de çalışıyor ama uygulamanın aktif adımı yok.
                    lblStep.Text = "⚠ Adım: Manuel/Kurtarma — uygulamanın aktif adımı yok";
                    lblStep.ForeColor = Color.FromArgb(180, 100, 20);
                    lblCountdown.Text = "ÇALIŞIYOR";
                    lblCountdown.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
                    lblCountdown.BackColor = Color.FromArgb(0, 80, 0);
                    progress.Value = 100;
                    lblStatus.Text = "MOTOR AÇIK (manuel)";
                    lblStatus.ForeColor = Color.FromArgb(20, 130, 40);
                    pnlStatus.BackColor = Color.Lime;
                    SetStatusPill(lblPill, "⚠ MANUEL ÇALIŞIYOR", Color.FromArgb(46, 160, 67));
                    colPanel.BackColor = Color.FromArgb(255, 245, 200); // sarı uyarı tonu

                    // Manuel duruma müdahale: sadece "Acil Durdur" anlamında BAŞLAT'ı yeniden adlandır
                    // veya Tamamla'ya benzer bir Durdur tuşu sun.
                    // Pratik: Tamamla butonu = "Motoru Durdur" (Y'yi kapat) işlevi görür.
                    StylizeButton(bStart,    enabled: false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    enabled: true,  Color.FromArgb(230, 130, 50));   // ❚❚ DURDUR motoru kapatır
                    StylizeButton(bResume,   enabled: false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   enabled: false, Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, enabled: false, Color.FromArgb(60, 90, 180));
                    return;
                }

                // Normal boşta durumu
                lblStep.Text = "Adım: -  (boş)";
                lblStep.ForeColor = Color.FromArgb(60, 60, 60);
                lblCountdown.Text = "00:00";
                lblCountdown.Font = new Font("Consolas", 36F, FontStyle.Bold);
                lblCountdown.BackColor = Color.FromArgb(25, 25, 30);
                progress.Value = 0;
                lblStatus.Text = "BEKLİYOR";
                lblStatus.ForeColor = Color.FromArgb(60, 60, 60);
                pnlStatus.BackColor = Color.FromArgb(64, 64, 64);
                SetStatusPill(lblPill, "● BEKLİYOR", Color.FromArgb(85, 85, 95));
                colPanel.BackColor = isM1 ? Color.FromArgb(220, 230, 245) : Color.FromArgb(250, 235, 215);

                StylizeButton(bStart,    enabled: true,  Color.FromArgb(46, 160, 67));
                StylizeButton(bPause,    enabled: false, Color.FromArgb(230, 130, 50));
                StylizeButton(bResume,   enabled: false, Color.FromArgb(46, 160, 67));
                StylizeButton(bExtend,   enabled: false, Color.FromArgb(220, 180, 30));
                StylizeButton(bComplete, enabled: false, Color.FromArgb(60, 90, 180));
                return;
            }

            var st = pm.Durum;
            var adim = pm.AktifAdim;
            lblStep.Text = string.Format("Adım {0}: {1}    [Plan: {2} dk, Hız: {3}]",
                adim.AdimNo, adim.Aciklama, adim.HedefSureDk.ToString("0.#"),
                adim.HedefHiz.HasValue ? adim.HedefHiz.Value.ToString("0.0") : "-");

            switch (st)
            {
                case StepStatus.Calisiyor:
                    lblStatus.Text = "ÇALIŞIYOR"; lblStatus.ForeColor = Color.FromArgb(20, 130, 40);
                    pnlStatus.BackColor = Color.Lime;
                    lblCountdown.BackColor = Color.FromArgb(0, 60, 0);
                    SetStatusPill(lblPill, "● ÇALIŞIYOR", Color.FromArgb(46, 160, 67));
                    colPanel.BackColor = Color.FromArgb(210, 245, 215);
                    StylizeButton(bStart,    false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    true,  Color.FromArgb(230, 130, 50));
                    StylizeButton(bResume,   false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   true,  Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, true,  Color.FromArgb(60, 90, 180));
                    break;
                case StepStatus.Durduruldu:
                    lblStatus.Text = "DURDURULDU (Pause)"; lblStatus.ForeColor = Color.FromArgb(180, 100, 20);
                    pnlStatus.BackColor = Color.Orange;
                    lblCountdown.BackColor = Color.FromArgb(80, 50, 0);
                    SetStatusPill(lblPill, "❚❚ DURDURULDU", Color.FromArgb(230, 130, 50));
                    colPanel.BackColor = Color.FromArgb(255, 235, 200);
                    StylizeButton(bStart,    false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    false, Color.FromArgb(230, 130, 50));
                    StylizeButton(bResume,   true,  Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   true,  Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, true,  Color.FromArgb(60, 90, 180));
                    break;
                case StepStatus.Tamamlandi:
                    lblStatus.Text = "SÜRE DOLDU — Lab onayı bekleniyor"; lblStatus.ForeColor = Color.FromArgb(40, 80, 180);
                    pnlStatus.BackColor = Color.DodgerBlue;
                    lblCountdown.BackColor = Color.FromArgb(0, 30, 60);
                    SetStatusPill(lblPill, "✓ SÜRE DOLDU", Color.FromArgb(60, 90, 180));
                    colPanel.BackColor = Color.FromArgb(220, 230, 250);
                    StylizeButton(bStart,    false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    false, Color.FromArgb(230, 130, 50));
                    StylizeButton(bResume,   false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   true,  Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, true,  Color.FromArgb(60, 90, 180));
                    break;
                case StepStatus.EkSure:
                    lblStatus.Text = "EK SÜRE ÇALIŞIYOR"; lblStatus.ForeColor = Color.FromArgb(180, 140, 0);
                    pnlStatus.BackColor = Color.Gold;
                    lblCountdown.BackColor = Color.FromArgb(80, 70, 0);
                    SetStatusPill(lblPill, "+ EK SÜRE", Color.FromArgb(220, 180, 30));
                    colPanel.BackColor = Color.FromArgb(255, 248, 200);
                    StylizeButton(bStart,    false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    true,  Color.FromArgb(230, 130, 50));
                    StylizeButton(bResume,   false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   true,  Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, true,  Color.FromArgb(60, 90, 180));
                    break;
                case StepStatus.Ariza:
                    lblStatus.Text = "ARIZA"; lblStatus.ForeColor = Color.Red;
                    pnlStatus.BackColor = Color.Red;
                    lblCountdown.BackColor = Color.FromArgb(80, 0, 0);
                    SetStatusPill(lblPill, "⚠ ARIZA", Color.FromArgb(200, 40, 40));
                    colPanel.BackColor = Color.FromArgb(255, 210, 210);
                    StylizeButton(bStart,    false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bPause,    false, Color.FromArgb(230, 130, 50));
                    StylizeButton(bResume,   false, Color.FromArgb(46, 160, 67));
                    StylizeButton(bExtend,   false, Color.FromArgb(220, 180, 30));
                    StylizeButton(bComplete, true,  Color.FromArgb(60, 90, 180));
                    break;
                default:
                    lblStatus.Text = st.ToString();
                    break;
            }

            UpdateCountdownUI(pm, lblCountdown, progress);
        }

        private static void SetStatusPill(Label pill, string text, Color bg)
        {
            pill.Text = text;
            pill.BackColor = bg;
        }

        /// <summary>
        /// Buton görselini durumuna göre ayarlar.
        /// FlatStyle.Flat butonlar disabled iken kendi başlarına gri görünmediği için
        /// burada renkleri açıkça belirliyoruz.
        /// </summary>
        private static void StylizeButton(Button b, bool enabled, Color enabledColor)
        {
            b.Enabled = enabled;
            if (enabled)
            {
                b.BackColor = enabledColor;
                b.ForeColor = Color.White;
                b.FlatAppearance.BorderSize = 0;
            }
            else
            {
                b.BackColor = Color.FromArgb(200, 200, 205);
                b.ForeColor = Color.FromArgb(130, 130, 130);
                b.FlatAppearance.BorderSize = 1;
                b.FlatAppearance.BorderColor = Color.FromArgb(170, 170, 175);
            }
        }

        private void UpdateCountdownUI(ProcessManager pm, Label lblCountdown, ProgressBar progress)
        {
            if (pm.AktifAdim == null) { lblCountdown.Text = "00:00"; progress.Value = 0; return; }
            int kalan = pm.KalanSn;
            int dk = kalan / 60, sn = kalan % 60;
            lblCountdown.Text = string.Format("{0:00}:{1:00}", dk, sn);

            int plan = pm.AktifAdim.HedefSureSn > 0 ? pm.AktifAdim.HedefSureSn : 1;
            int gecen = Math.Max(0, plan - kalan);
            int yuzde = Math.Min(100, Math.Max(0, gecen * 100 / plan));
            progress.Value = yuzde;
        }

        // ============================================================
        // OLAY KAYITLARI
        // ============================================================
        private void BtnRefreshEvents_Click(object sender, EventArgs e)
        {
            LstEvents.Items.Clear();
            var lines = _runLogSvc.SonOlaylar(500);
            foreach (var l in lines.Reverse()) LstEvents.Items.Add(l);
            LblLogFile.Text = "Log dosyası: " + _runLogSvc.AktifDosyaYolu;
        }

        private void BtnOpenLogFolder_Click(object sender, EventArgs e)
        {
            string dir = Path.GetDirectoryName(_runLogSvc.AktifDosyaYolu);
            if (Directory.Exists(dir)) Process.Start("explorer.exe", dir);
        }

        // ============================================================
        // TAM EKRAN — Kapatma kısayolu (Ctrl+Q veya Alt+F4)
        // ============================================================
        private void FrmMain_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Q)
            {
                if (MessageBox.Show("Uygulamayı kapatmak istediğinize emin misiniz?",
                    "Çıkış", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    this.Close();
                }
            }
        }

        // ============================================================
        // TÜMÜNÜ GÖSTER — popup ile tüm hammadde / adım listesi
        // ============================================================
        private void OpenFullList(int machineId, bool isSteps)
        {
            var wo = machineId == 1 ? _aktifIsEmriM1 : _aktifIsEmriM2;
            if (wo == null)
            {
                MessageBox.Show(
                    "Makine " + machineId + " için iş emri yüklenmemiş.",
                    "İş Emri Yok", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (var dlg = new FrmFullList(machineId, wo, isSteps,
                onMaterialChanged: kart => RefreshMaterialKart(kart, machineId == 1),
                onStepChanged:     kart => RefreshStepKart(kart, machineId == 1)))
            {
                dlg.ShowDialog(this);
                // Popup kapatılınca ana ekrandaki listeleri tekrar yükle
                if (machineId == 1)
                {
                    FillMaterialCards(wo, true);
                    FillStepCards(wo, true);
                }
                else
                {
                    FillMaterialCards(wo, false);
                    FillStepCards(wo, false);
                }
            }
        }

        // Popup'tan çağrılan callback'ler — ana ekrandaki ilgili kart yenilenir
        private void RefreshMaterialKart(WindowsFormsApp1.Controls.HammaddeKart kart, bool isM1) { /* refresh below */ }
        private void RefreshStepKart(WindowsFormsApp1.Controls.AdimKart kart, bool isM1) { /* refresh below */ }

        // ============================================================
        // FORM KAPANIRKEN
        // ============================================================
        private void FrmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Yanlışlıkla kapatmayı engelle — onay iste
            if (e.CloseReason == CloseReason.UserClosing)
            {
                var result = MessageBox.Show(
                    "Uygulamayı kapatmak istediğinize emin misiniz?\n\nÇalışan üretim varsa veriler kaybolabilir.",
                    "Kapatma Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (result != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            TmrRead.Enabled = false;
            try { _pmM1.Dispose(); } catch { }
            try { _pmM2.Dispose(); } catch { }
            if (Master != null) { Master.Dispose(); Master = null; }
            if (tcpClient != null) { tcpClient.Close(); tcpClient = null; }
        }

        // ============================================================
        // ÜRETİM SEKMESİ → WIZARD OTOMATİK AÇ
        // ============================================================
        private void TabsMain_SelectedIndexChanged(object sender, EventArgs e)
        {
            // ÜRETİM sekmesi seçildiyse wizard'ı aç
            if (TabsMain.SelectedTab == TabProduction)
            {
                // Zaten açık ve yaşıyorsa tekrar açma
                if (_wizardAcik != null && !_wizardAcik.IsDisposed)
                {
                    _wizardAcik.BringToFront();
                    _wizardAcik.Focus();
                }
                else
                {
                    _wizardAcik = new FrmUretimWizard(_recipeRepo, _runLogSvc);
                    _wizardAcik.FormClosed += (s2, e2) =>
                    {
                        _wizardAcik = null;
                        // Wizard kapandığında Bağlantı sekmesine dön
                        if (!this.IsDisposed && TabsMain.SelectedTab == TabProduction)
                            TabsMain.SelectedTab = TabConnection;
                    };
                    _wizardAcik.Show();
                }

                // Bağlantı sekmesine geri dön (ÜRETİM sekmesi boş kalmasın)
                TabsMain.SelectedTab = TabConnection;
            }
        }

        protected override void WndProc(ref Message m)
        {
            // SC_MINIMIZE (0xF020) — aşağı atma komutunu engelle
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;

            if (m.Msg == WM_SYSCOMMAND && (m.WParam.ToInt32() & 0xFFF0) == SC_MINIMIZE)
                return; // minimize'ı yut, hiçbir şey yapma

            base.WndProc(ref m);
        }

        // ============================================================
        // ACCESSOR'LAR — Tour için
        // ============================================================
        public TabControl    GetTabControl()       { return TabsMain; }
        public GroupBox      GetGrpConnect()       { return GrpConnect; }
        public Button        GetBtnConnect()       { return BtnConnect; }
        public Panel         GetPnlBannerM1()      { return PnlBannerM1; }
        public Panel         GetPnlBannerM2()      { return PnlBannerM2; }
        public ComboBox      GetCmbWO1()           { return CmbWO1; }
        public ComboBox      GetCmbWO2()           { return CmbWO2; }
        public Button        GetBtnLoadWO1()       { return BtnLoadWO1; }
        public Button        GetBtnLoadWO2()       { return BtnLoadWO2; }
        public DataGridView  GetGrdMaterials1()    { return GrdMaterials1; }
        public DataGridView  GetGrdSteps1()        { return GrdSteps1; }
        public DataGridView  GetGrdMaterials2()    { return GrdMaterials2; }
        public DataGridView  GetGrdSteps2()        { return GrdSteps2; }
        public GroupBox      GetGrpMachine1()      { return GrpMachine1; }
        public GroupBox      GetGrpMachine2()      { return GrpMachine2; }
        public Button        GetBtnM1Start()       { return BtnM1Start; }
        public Button        GetBtnM1Pause()       { return BtnM1Pause; }
        public Button        GetBtnM1Extend()      { return BtnM1Extend; }
        public Button        GetBtnM1Complete()    { return BtnM1Complete; }
        public Button        GetBtnM2Start()       { return BtnM2Start; }
        public Button        GetBtnM2Pause()       { return BtnM2Pause; }
        public Button        GetBtnM2Extend()      { return BtnM2Extend; }
        public Button        GetBtnM2Complete()    { return BtnM2Complete; }
        public Label         GetLblM1Countdown()   { return LblM1Countdown; }
        public Label         GetLblM1StatusPill()  { return LblM1StatusPill; }
        public Label         GetLblM2Countdown()   { return LblM2Countdown; }
        public Label         GetLblM2StatusPill()  { return LblM2StatusPill; }

        public void SwitchToTab(int index)
        {
            if (index >= 0 && index < TabsMain.TabPages.Count) TabsMain.SelectedIndex = index;
        }

        // ============================================================
        // ComboBox item wrapper
        // ============================================================
        private class ComboItem
        {
            public Recipe Recipe { get; private set; }
            public ComboItem(Recipe r) { Recipe = r; }
            public override string ToString()
            {
                return string.Format("{0}  —  {1}  ({2})  |  {3:0.000} kg",
                    Recipe.Id, Recipe.UrunAdi, Recipe.UrunKodu, Recipe.ToplamKg);
            }
        }
    }
}
