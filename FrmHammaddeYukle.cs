using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Hammadde karta tıklandığında açılan çoklu lot yönetim ekranı.
    /// Her hammaddeye birden fazla lot eklenebilir.
    /// Toplam yüklenen miktar = hedef miktar olduğunda "TAMAM" durumuna geçer.
    /// </summary>
    public class FrmHammaddeYukle : Form
    {
        public RawMaterial Material { get; private set; }
        public bool Updated { get; private set; }

        private DataGridView _gridLots;
        private Label _lblStatusBig;
        private Label _lblYuklenen;
        private Label _lblKalan;
        private Button _btnLotEkle;
        private Button _btnLotSil;
        private Button _btnConfirm;
        private Button _btnCancel;
        private readonly Color _themeColor;

        public FrmHammaddeYukle(RawMaterial material, Color themeColor)
        {
            Material = material;
            _themeColor = themeColor;

            this.Text = "Hammadde " + material.SiraNo + " — " + material.Ad;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(620, 560);
            this.Font = new Font("Segoe UI", 11F);
            this.BackColor = Color.White;

            BuildUI();
            RefreshStatus();
        }

        private void BuildUI()
        {
            // ============ HEADER ============
            var header = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(620, 80),
                BackColor = _themeColor
            };
            var lblTitle = new Label
            {
                Text = "Hammadde " + Material.SiraNo + ": " + Material.Ad,
                Location = new Point(20, 6),
                Size = new Size(580, 36),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var lblHedef = new Label
            {
                Text = "Hedef: " + Material.MiktarKg.ToString("0.000") + " kg   |   %" + Material.Yuzde.ToString("0.000"),
                Location = new Point(20, 46),
                Size = new Size(580, 28),
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(220, 255, 220),
                TextAlign = ContentAlignment.MiddleLeft
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblHedef);
            this.Controls.Add(header);

            // ============ DURUM BANNER ============
            _lblStatusBig = new Label
            {
                Location = new Point(20, 92),
                Size = new Size(580, 46),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                BorderStyle = BorderStyle.FixedSingle
            };
            this.Controls.Add(_lblStatusBig);

            // ============ YÜKLENEN / KALAN ============
            _lblYuklenen = new Label
            {
                Location = new Point(20, 148),
                Size = new Size(280, 28),
                Font = new Font("Consolas", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40)
            };
            _lblKalan = new Label
            {
                Location = new Point(320, 148),
                Size = new Size(280, 28),
                Font = new Font("Consolas", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(180, 100, 20),
                TextAlign = ContentAlignment.MiddleRight
            };
            this.Controls.Add(_lblYuklenen);
            this.Controls.Add(_lblKalan);

            // ============ LOT TABLOSU ============
            var lblLotBaslik = new Label
            {
                Text = "Lot Kayıtları:",
                Location = new Point(20, 184),
                Size = new Size(400, 22),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };
            this.Controls.Add(lblLotBaslik);

            _gridLots = new DataGridView
            {
                Location = new Point(20, 210),
                Size = new Size(580, 180),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 10F),
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.FromArgb(240, 240, 245),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            };

            _gridLots.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Lot No",
                Name = "ColLotNo",
                FillWeight = 40
            });
            _gridLots.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Miktar (kg)",
                Name = "ColMiktar",
                FillWeight = 30,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleRight,
                    Format = "0.000"
                }
            });
            _gridLots.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Tarih",
                Name = "ColTarih",
                FillWeight = 30,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            });

            this.Controls.Add(_gridLots);

            // ============ BUTONLAR: Lot Ekle / Lot Sil ============
            _btnLotEkle = new Button
            {
                Text = "+ Yeni Lot Ekle",
                Location = new Point(20, 400),
                Size = new Size(180, 44),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 120, 200),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _btnLotEkle.FlatAppearance.BorderSize = 0;
            _btnLotEkle.Click += BtnLotEkle_Click;

            _btnLotSil = new Button
            {
                Text = "Seçili Lotu Sil",
                Location = new Point(210, 400),
                Size = new Size(160, 44),
                Font = new Font("Segoe UI", 11F),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(200, 50, 50),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _btnLotSil.FlatAppearance.BorderSize = 0;
            _btnLotSil.Click += BtnLotSil_Click;

            this.Controls.Add(_btnLotEkle);
            this.Controls.Add(_btnLotSil);

            // ============ ALT BUTONLAR ============
            _btnCancel = new Button
            {
                Text = "Kapat",
                Location = new Point(20, 490),
                Size = new Size(200, 54),
                Font = new Font("Segoe UI", 11F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(230, 230, 235),
                DialogResult = DialogResult.Cancel
            };
            _btnCancel.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 185);

            _btnConfirm = new Button
            {
                Text = "✓ KAYDET VE KAPAT",
                Location = new Point(240, 490),
                Size = new Size(360, 54),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat,
                DialogResult = DialogResult.OK
            };
            _btnConfirm.FlatAppearance.BorderSize = 0;
            _btnConfirm.Click += (s, e) => { Updated = true; };

            this.Controls.Add(_btnCancel);
            this.Controls.Add(_btnConfirm);

            this.AcceptButton = _btnConfirm;
            this.CancelButton = _btnCancel;

            RefreshGrid();
        }

        // ─────────────────────────────────────────────────────────
        // Lot Ekle
        // ─────────────────────────────────────────────────────────
        private void BtnLotEkle_Click(object sender, EventArgs e)
        {
            decimal kalan = Material.KalanKg;
            if (kalan <= 0)
            {
                MessageBox.Show(
                    "Hedef miktar zaten tamamlanmış.\nYeni lot eklemek için önce mevcut lotlardan birini silin.",
                    "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using (var popup = new FrmLotEkle(Material.Ad, kalan))
            {
                if (popup.ShowDialog(this) == DialogResult.OK)
                {
                    Material.Lotlar.Add(new MaterialLot
                    {
                        LotNo = popup.LotNo,
                        MiktarKg = popup.MiktarKg,
                        YukleyenOperator = OperatorManager.AktifOperator,
                        YuklenmeTarihi = DateTime.Now
                    });

                    // Lot girişinde fotoğraf çek
                    try { CameraService.FotoCek("LOT_GIRIS", Material.Ad + "_" + popup.LotNo); }
                    catch { }
                    RefreshGrid();
                    RefreshStatus();
                }
            }
        }

        // ─────────────────────────────────────────────────────────
        // Lot Sil
        // ─────────────────────────────────────────────────────────
        private void BtnLotSil_Click(object sender, EventArgs e)
        {
            if (_gridLots.SelectedRows.Count == 0)
            {
                MessageBox.Show("Silmek istediğiniz lotu tablodan seçin.", "Bilgi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            int idx = _gridLots.SelectedRows[0].Index;
            if (idx < 0 || idx >= Material.Lotlar.Count) return;

            var lot = Material.Lotlar[idx];
            var result = MessageBox.Show(
                string.Format("Lot {0} ({1} kg) silinsin mi?", lot.LotNo, lot.MiktarKg.ToString("0.000")),
                "Lot Silme", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Material.Lotlar.RemoveAt(idx);
                RefreshGrid();
                RefreshStatus();
            }
        }

        // ─────────────────────────────────────────────────────────
        // Grid & Status
        // ─────────────────────────────────────────────────────────
        private void RefreshGrid()
        {
            _gridLots.Rows.Clear();
            foreach (var lot in Material.Lotlar)
            {
                _gridLots.Rows.Add(
                    lot.LotNo,
                    lot.MiktarKg,
                    lot.YuklenmeTarihi.ToString("dd.MM.yyyy HH:mm")
                );
            }
        }

        private void RefreshStatus()
        {
            decimal yuklenen = Material.YuklenenToplamKg;
            decimal hedef = Material.MiktarKg;
            decimal kalan = Material.KalanKg;

            _lblYuklenen.Text = "Yüklenen: " + yuklenen.ToString("0.000") + " kg";
            _lblKalan.Text = "Kalan: " + kalan.ToString("0.000") + " kg";

            if (Material.Yuklendi)
            {
                _lblStatusBig.Text = string.Format("✓ TAMAMLANDI — {0} lot ile {1} kg yüklendi",
                    Material.Lotlar.Count, yuklenen.ToString("0.000"));
                _lblStatusBig.BackColor = Color.FromArgb(220, 245, 220);
                _lblStatusBig.ForeColor = Color.FromArgb(20, 130, 40);
                _lblKalan.ForeColor = Color.FromArgb(20, 130, 40);
                _btnLotEkle.Enabled = false;
            }
            else
            {
                _lblStatusBig.Text = string.Format("● BEKLİYOR — {0} / {1} kg",
                    yuklenen.ToString("0.000"), hedef.ToString("0.000"));
                _lblStatusBig.BackColor = Color.FromArgb(255, 240, 220);
                _lblStatusBig.ForeColor = Color.FromArgb(180, 100, 20);
                _lblKalan.ForeColor = Color.FromArgb(180, 100, 20);
                _btnLotEkle.Enabled = true;
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════
    // Lot Ekleme Popup (mini form)
    // ═══════════════════════════════════════════════════════════════
    /// <summary>
    /// Yeni lot eklemek için açılan küçük popup.
    /// Kalan miktarı gösterir, miktar sınırını uygular.
    /// </summary>
    internal class FrmLotEkle : Form
    {
        public string LotNo { get; private set; }
        public decimal MiktarKg { get; private set; }

        private TextBox _txtLotNo;
        private TextBox _txtMiktar;
        private Label _lblKalan;
        private readonly decimal _kalanKg;

        public FrmLotEkle(string hammaddeAd, decimal kalanKg)
        {
            _kalanKg = kalanKg;

            this.Text = "Yeni Lot Ekle — " + hammaddeAd;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(400, 280);
            this.Font = new Font("Segoe UI", 11F);
            this.BackColor = Color.White;

            // Kalan miktar bilgisi
            _lblKalan = new Label
            {
                Text = "Kalan miktar: " + kalanKg.ToString("0.000") + " kg",
                Location = new Point(20, 20),
                Size = new Size(360, 30),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 120, 200)
            };
            this.Controls.Add(_lblKalan);

            // Lot No
            var lblLotNo = new Label
            {
                Text = "Lot No:",
                Location = new Point(20, 64),
                Size = new Size(360, 22),
                Font = new Font("Segoe UI", 10F)
            };
            _txtLotNo = new TextBox
            {
                Location = new Point(20, 88),
                Size = new Size(360, 36),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold)
            };
            this.Controls.Add(lblLotNo);
            this.Controls.Add(_txtLotNo);

            // Miktar
            var lblMiktar = new Label
            {
                Text = "Miktar (kg):",
                Location = new Point(20, 134),
                Size = new Size(360, 22),
                Font = new Font("Segoe UI", 10F)
            };
            _txtMiktar = new TextBox
            {
                Location = new Point(20, 158),
                Size = new Size(360, 36),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                Text = kalanKg.ToString("0.000")  // Varsayılan: kalan tüm miktar
            };
            this.Controls.Add(lblMiktar);
            this.Controls.Add(_txtMiktar);

            // Butonlar
            var btnIptal = new Button
            {
                Text = "İptal",
                Location = new Point(20, 214),
                Size = new Size(160, 48),
                Font = new Font("Segoe UI", 11F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(230, 230, 235),
                DialogResult = DialogResult.Cancel
            };
            btnIptal.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 185);

            var btnEkle = new Button
            {
                Text = "EKLE",
                Location = new Point(200, 214),
                Size = new Size(180, 48),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            btnEkle.FlatAppearance.BorderSize = 0;
            btnEkle.Click += BtnEkle_Click;

            this.Controls.Add(btnIptal);
            this.Controls.Add(btnEkle);

            this.AcceptButton = btnEkle;
            this.CancelButton = btnIptal;

            // Ses ile giriş butonları
            SpeechHelper.MikrofonEkle(_txtLotNo);

            // Lot zorunlu değilse placeholder göster
            if (!AppSettings.LotGirisiZorunlu)
            {
                _txtLotNo.ForeColor = Color.Gray;
                _txtLotNo.Text = "(Opsiyonel — boş bırakılabilir)";
                _txtLotNo.GotFocus += (s2, e2) =>
                {
                    if (_txtLotNo.ForeColor == Color.Gray)
                    {
                        _txtLotNo.Text = "";
                        _txtLotNo.ForeColor = Color.Black;
                    }
                };
                _txtLotNo.LostFocus += (s2, e2) =>
                {
                    if (string.IsNullOrWhiteSpace(_txtLotNo.Text))
                    {
                        _txtLotNo.ForeColor = Color.Gray;
                        _txtLotNo.Text = "(Opsiyonel — boş bırakılabilir)";
                    }
                };
            }

            _txtLotNo.Focus();
        }

        private void BtnEkle_Click(object sender, EventArgs e)
        {
            // Validasyon
            string lotNo = _txtLotNo.ForeColor == Color.Gray ? "" : _txtLotNo.Text.Trim();
            if (string.IsNullOrEmpty(lotNo))
            {
                if (AppSettings.LotGirisiZorunlu)
                {
                    MessageBox.Show("Lot No boş olamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                // Zorunlu değilse otomatik lot numarası oluştur
                lotNo = "OTO_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            }

            // Miktar parse — hem virgül hem nokta destekle
            string miktarStr = _txtMiktar.Text.Trim().Replace(',', '.');
            decimal miktar;
            if (!decimal.TryParse(miktarStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out miktar) || miktar <= 0)
            {
                MessageBox.Show("Geçerli bir miktar girin (0'dan büyük).", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (miktar > _kalanKg)
            {
                MessageBox.Show(
                    string.Format("Girilen miktar ({0} kg) kalan miktardan ({1} kg) büyük olamaz.",
                        miktar.ToString("0.000"), _kalanKg.ToString("0.000")),
                    "Fazla Miktar", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            LotNo = lotNo;
            MiktarKg = miktar;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }
    }
}
