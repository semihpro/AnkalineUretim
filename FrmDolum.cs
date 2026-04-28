using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Dolum Özeti ekranı — Excel'deki DOLUM ÖZETİ tablosuna karşılık gelir.
    /// Ambalaj tipi seçimi, adet girişi, fire/ilave hesabı.
    /// Üretim tamamlandığında bu dialog açılır.
    /// </summary>
    public class FrmDolum : Form
    {
        public List<FillingEntry> Dolumlar { get; private set; } = new List<FillingEntry>();
        public bool Onaylandi { get; private set; }

        private readonly Recipe _recipe;
        private DataGridView _grid;
        private Label _lblGenelToplam;
        private Label _lblFire;
        private Label _lblFireYuzde;
        private ComboBox _cmbAmbalaj;
        private TextBox _txtAdet;
        private TextBox _txtBirimKg;
        private Button _btnEkle;
        private Button _btnSil;
        private Button _btnOnayla;

        // Öntanımlı ambalaj tipleri ve birim ağırlıkları
        private static readonly Dictionary<string, decimal> AmbalajTipleri = new Dictionary<string, decimal>
        {
            { "Varil 200L",  200m },
            { "Varil 100L",  100m },
            { "IBC 1000L",  1000m },
            { "Bidon 25L",    25m },
            { "Bidon 10L",    10m },
            { "Bidon 5L",      5m },
            { "Özel",          0m }
        };

        public FrmDolum(Recipe recipe)
        {
            _recipe = recipe;
            this.Text = "Dolum Özeti — " + recipe.UrunAdi;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(700, 580);
            this.Font = new Font("Segoe UI", 11F);
            this.BackColor = Color.White;

            BuildUI();
            HesaplaToplamlar();
        }

        private void BuildUI()
        {
            // ============ HEADER ============
            var header = new Panel
            {
                Location = new Point(0, 0),
                Size = new Size(700, 70),
                BackColor = Color.FromArgb(30, 90, 160)
            };
            var lblTitle = new Label
            {
                Text = "DOLUM ÖZETİ",
                Location = new Point(20, 6),
                Size = new Size(300, 32),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White
            };
            var lblHedef = new Label
            {
                Text = "Hedef: " + _recipe.ToplamKg.ToString("0.000") + " kg",
                Location = new Point(20, 40),
                Size = new Size(660, 24),
                Font = new Font("Segoe UI", 12F),
                ForeColor = Color.FromArgb(200, 220, 255)
            };
            header.Controls.Add(lblTitle);
            header.Controls.Add(lblHedef);
            this.Controls.Add(header);

            // ============ GİRİŞ ALANI ============
            var lblAmbalaj = new Label
            {
                Text = "Ambalaj:",
                Location = new Point(20, 84),
                Size = new Size(80, 24),
                Font = new Font("Segoe UI", 10F)
            };
            _cmbAmbalaj = new ComboBox
            {
                Location = new Point(100, 80),
                Size = new Size(180, 30),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 11F)
            };
            foreach (var tip in AmbalajTipleri.Keys)
                _cmbAmbalaj.Items.Add(tip);
            _cmbAmbalaj.SelectedIndex = 0;
            _cmbAmbalaj.SelectedIndexChanged += CmbAmbalaj_Changed;

            var lblAdet = new Label
            {
                Text = "Adet:",
                Location = new Point(295, 84),
                Size = new Size(50, 24),
                Font = new Font("Segoe UI", 10F)
            };
            _txtAdet = new TextBox
            {
                Location = new Point(345, 80),
                Size = new Size(60, 30),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Text = "1",
                TextAlign = HorizontalAlignment.Center
            };

            var lblBirim = new Label
            {
                Text = "kg/adet:",
                Location = new Point(420, 84),
                Size = new Size(70, 24),
                Font = new Font("Segoe UI", 10F)
            };
            _txtBirimKg = new TextBox
            {
                Location = new Point(490, 80),
                Size = new Size(80, 30),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Text = "200",
                TextAlign = HorizontalAlignment.Center
            };

            _btnEkle = new Button
            {
                Text = "+ Ekle",
                Location = new Point(585, 76),
                Size = new Size(95, 38),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            _btnEkle.FlatAppearance.BorderSize = 0;
            _btnEkle.Click += BtnEkle_Click;

            this.Controls.Add(lblAmbalaj);
            this.Controls.Add(_cmbAmbalaj);
            this.Controls.Add(lblAdet);
            this.Controls.Add(_txtAdet);
            this.Controls.Add(lblBirim);
            this.Controls.Add(_txtBirimKg);
            this.Controls.Add(_btnEkle);

            // ============ DOLUM TABLOSU ============
            _grid = new DataGridView
            {
                Location = new Point(20, 126),
                Size = new Size(660, 220),
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 11F),
                ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
                {
                    BackColor = Color.FromArgb(240, 240, 245),
                    Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                    Alignment = DataGridViewContentAlignment.MiddleCenter
                }
            };

            _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Ambalaj Tipi", FillWeight = 35 });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Adet", FillWeight = 15,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Birim (kg)", FillWeight = 20,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight, Format = "0.000" }
            });
            _grid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Toplam (kg)", FillWeight = 30,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleRight, Format = "0.000" }
            });

            this.Controls.Add(_grid);

            // Sil butonu
            _btnSil = new Button
            {
                Text = "Seçili Satırı Sil",
                Location = new Point(20, 354),
                Size = new Size(160, 38),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(200, 50, 50),
                FlatStyle = FlatStyle.Flat
            };
            _btnSil.FlatAppearance.BorderSize = 0;
            _btnSil.Click += BtnSil_Click;
            this.Controls.Add(_btnSil);

            // ============ TOPLAM / FİRE ALANI ============
            var pnlToplam = new Panel
            {
                Location = new Point(20, 404),
                Size = new Size(660, 90),
                BackColor = Color.FromArgb(245, 245, 250),
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblGenelToplam = new Label
            {
                Location = new Point(10, 8),
                Size = new Size(640, 28),
                Font = new Font("Consolas", 14F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 30, 30)
            };

            _lblFire = new Label
            {
                Location = new Point(10, 38),
                Size = new Size(400, 22),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            _lblFireYuzde = new Label
            {
                Location = new Point(410, 38),
                Size = new Size(240, 22),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };

            pnlToplam.Controls.Add(_lblGenelToplam);
            pnlToplam.Controls.Add(_lblFire);
            pnlToplam.Controls.Add(_lblFireYuzde);
            this.Controls.Add(pnlToplam);

            // ============ ALT BUTONLAR ============
            var btnIptal = new Button
            {
                Text = "İptal",
                Location = new Point(20, 510),
                Size = new Size(200, 54),
                Font = new Font("Segoe UI", 11F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(230, 230, 235),
                DialogResult = DialogResult.Cancel
            };
            btnIptal.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 185);

            _btnOnayla = new Button
            {
                Text = "DOLUMU ONAYLA",
                Location = new Point(240, 510),
                Size = new Size(440, 54),
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(46, 160, 67),
                FlatStyle = FlatStyle.Flat
            };
            _btnOnayla.FlatAppearance.BorderSize = 0;
            _btnOnayla.Click += BtnOnayla_Click;

            this.Controls.Add(btnIptal);
            this.Controls.Add(_btnOnayla);

            this.CancelButton = btnIptal;
        }

        private void CmbAmbalaj_Changed(object sender, EventArgs e)
        {
            string selected = _cmbAmbalaj.SelectedItem?.ToString();
            if (selected != null && AmbalajTipleri.ContainsKey(selected))
            {
                decimal birim = AmbalajTipleri[selected];
                if (birim > 0)
                    _txtBirimKg.Text = birim.ToString("0");
                _txtBirimKg.Enabled = (birim == 0); // "Özel" seçiliyse serbest giriş
            }
        }

        private void BtnEkle_Click(object sender, EventArgs e)
        {
            string tip = _cmbAmbalaj.SelectedItem?.ToString();
            if (string.IsNullOrEmpty(tip))
            {
                MessageBox.Show("Ambalaj tipi seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int adet;
            if (!int.TryParse(_txtAdet.Text.Trim(), out adet) || adet <= 0)
            {
                MessageBox.Show("Geçerli bir adet girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string birimStr = _txtBirimKg.Text.Trim().Replace(',', '.');
            decimal birimKg;
            if (!decimal.TryParse(birimStr, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out birimKg) || birimKg <= 0)
            {
                MessageBox.Show("Geçerli bir birim kg girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var entry = new FillingEntry
            {
                RecipeId = _recipe.Id,
                AmbalajTipi = tip,
                Adet = adet,
                BirimKg = birimKg,
                ToplamKg = adet * birimKg,
                DolumTarihi = DateTime.Now
            };

            Dolumlar.Add(entry);
            RefreshGrid();
            HesaplaToplamlar();
        }

        private void BtnSil_Click(object sender, EventArgs e)
        {
            if (_grid.SelectedRows.Count == 0) return;
            int idx = _grid.SelectedRows[0].Index;
            if (idx >= 0 && idx < Dolumlar.Count)
            {
                Dolumlar.RemoveAt(idx);
                RefreshGrid();
                HesaplaToplamlar();
            }
        }

        private void BtnOnayla_Click(object sender, EventArgs e)
        {
            if (Dolumlar.Count == 0)
            {
                MessageBox.Show("En az bir dolum satırı ekleyin.", "Uyarı",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            decimal toplam = Dolumlar.Sum(d => d.ToplamKg);
            decimal hedef = _recipe.ToplamKg;
            decimal toleransKg = hedef * 0.005m; // %0.5 tolerans

            if (Math.Abs(toplam - hedef) > toleransKg)
            {
                var result = MessageBox.Show(
                    string.Format("Dolum toplamı ({0} kg) hedeften ({1} kg) farklı.\n" +
                        "Fark: {2} kg\nTolerans: ±{3} kg (%0.5)\n\nYine de onaylansın mı?",
                        toplam.ToString("0.000"), hedef.ToString("0.000"),
                        (toplam - hedef).ToString("0.000"), toleransKg.ToString("0.000")),
                    "Tolerans Aşımı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result != DialogResult.Yes) return;
            }

            Onaylandi = true;
            this.DialogResult = DialogResult.OK;
            this.Close();
        }

        private void RefreshGrid()
        {
            _grid.Rows.Clear();
            foreach (var d in Dolumlar)
            {
                _grid.Rows.Add(d.AmbalajTipi, d.Adet, d.BirimKg, d.ToplamKg);
            }
        }

        private void HesaplaToplamlar()
        {
            decimal toplam = Dolumlar.Sum(d => d.ToplamKg);
            decimal hedef = _recipe.ToplamKg;
            decimal fire = hedef - toplam;
            decimal fireYuzde = hedef > 0 ? (fire / hedef) * 100 : 0;

            _lblGenelToplam.Text = string.Format("GENEL TOPLAM: {0} kg / {1} kg",
                toplam.ToString("0.000"), hedef.ToString("0.000"));

            if (fire > 0)
            {
                _lblFire.Text = "Fire: " + fire.ToString("0.000") + " kg";
                _lblFire.ForeColor = Color.FromArgb(200, 50, 50);
                _lblFireYuzde.Text = "Fire %: " + fireYuzde.ToString("0.000");
                _lblFireYuzde.ForeColor = Color.FromArgb(200, 50, 50);
            }
            else if (fire < 0)
            {
                _lblFire.Text = "İlave: " + Math.Abs(fire).ToString("0.000") + " kg";
                _lblFire.ForeColor = Color.FromArgb(46, 120, 200);
                _lblFireYuzde.Text = "İlave %: " + Math.Abs(fireYuzde).ToString("0.000");
                _lblFireYuzde.ForeColor = Color.FromArgb(46, 120, 200);
            }
            else
            {
                _lblFire.Text = "Fire: 0 kg";
                _lblFire.ForeColor = Color.FromArgb(46, 160, 67);
                _lblFireYuzde.Text = "%0";
                _lblFireYuzde.ForeColor = Color.FromArgb(46, 160, 67);
            }

            // Toplam hedefle eşleşiyorsa yeşil, değilse turuncu
            if (Math.Abs(toplam - hedef) <= hedef * 0.005m && toplam > 0)
                _lblGenelToplam.ForeColor = Color.FromArgb(20, 130, 40);
            else
                _lblGenelToplam.ForeColor = Color.FromArgb(180, 100, 20);
        }
    }
}
