using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Controls
{
    /// <summary>
    /// Üretim Özeti paneli — her makine kolonunun altına veya yanına yerleştirilebilir.
    /// Hammadde durumu, lot bilgileri, fire/ilave özeti gösterir.
    /// Daraltılabilir (collapse/expand) yapıda.
    /// </summary>
    public class UcOzetPanel : UserControl
    {
        private Recipe _recipe;
        private Label _lblBaslik;
        private Panel _pnlIcerik;
        private Label _lblDurum;
        private Label _lblHammaddeler;
        private Label _lblFireIlave;
        private Button _btnDolum;
        private bool _collapsed;

        /// <summary>Dolum butonuna tıklandığında tetiklenir.</summary>
        public event EventHandler DolumRequested;

        public UcOzetPanel()
        {
            this.Size = new Size(300, 280);
            this.BackColor = Color.FromArgb(248, 248, 252);
            this.BorderStyle = BorderStyle.FixedSingle;

            // Başlık — tıklanınca daralt/genişlet
            _lblBaslik = new Label
            {
                Text = "▼ ÜRETİM ÖZETİ",
                Location = new Point(0, 0),
                Size = new Size(300, 30),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(60, 60, 70),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(8, 0, 0, 0),
                Cursor = Cursors.Hand
            };
            _lblBaslik.Click += (s, e) => ToggleCollapse();
            this.Controls.Add(_lblBaslik);

            // İçerik paneli
            _pnlIcerik = new Panel
            {
                Location = new Point(0, 30),
                Size = new Size(300, 250),
                BackColor = Color.White,
                AutoScroll = true
            };

            _lblDurum = new Label
            {
                Location = new Point(8, 4),
                Size = new Size(280, 22),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(46, 120, 200)
            };

            _lblHammaddeler = new Label
            {
                Location = new Point(8, 28),
                Size = new Size(280, 140),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(50, 50, 50),
                AutoSize = false
            };

            _lblFireIlave = new Label
            {
                Location = new Point(8, 172),
                Size = new Size(280, 20),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 80, 80)
            };

            _btnDolum = new Button
            {
                Text = "Dolum Özeti",
                Location = new Point(8, 198),
                Size = new Size(278, 36),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(30, 90, 160),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            _btnDolum.FlatAppearance.BorderSize = 0;
            _btnDolum.Click += (s, e) =>
            {
                if (DolumRequested != null) DolumRequested(this, EventArgs.Empty);
            };

            _pnlIcerik.Controls.Add(_lblDurum);
            _pnlIcerik.Controls.Add(_lblHammaddeler);
            _pnlIcerik.Controls.Add(_lblFireIlave);
            _pnlIcerik.Controls.Add(_btnDolum);

            this.Controls.Add(_pnlIcerik);

            this.Resize += (s, e) =>
            {
                _lblBaslik.Width = this.Width;
                _pnlIcerik.Width = this.Width;
                _lblDurum.Width = this.Width - 16;
                _lblHammaddeler.Width = this.Width - 16;
                _lblFireIlave.Width = this.Width - 16;
                _btnDolum.Width = this.Width - 16;
            };
        }

        /// <summary>
        /// Paneli günceller. Recipe null ise panel boş/gizli kalır.
        /// </summary>
        public void Guncelle(Recipe recipe)
        {
            _recipe = recipe;

            if (recipe == null)
            {
                _lblBaslik.Text = "▼ ÜRETİM ÖZETİ";
                _lblDurum.Text = "İş emri yüklenmedi";
                _lblHammaddeler.Text = "";
                _lblFireIlave.Text = "";
                _btnDolum.Enabled = false;
                return;
            }

            _lblBaslik.Text = "▼ " + recipe.UrunAdi;
            _btnDolum.Enabled = true;

            // Hammadde durumu
            int total = recipe.Hammaddeler.Count;
            int done = recipe.Hammaddeler.Count(h => h.Yuklendi);
            int partial = recipe.Hammaddeler.Count(h => !h.Yuklendi && h.Lotlar.Count > 0);

            if (done == total)
                _lblDurum.Text = string.Format("Tüm hammaddeler yüklendi ({0}/{0})", total);
            else
                _lblDurum.Text = string.Format("Hammadde: {0}/{1} tamamlandı", done, total);

            // Her hammadde satırı
            string hmText = "";
            foreach (var hm in recipe.Hammaddeler)
            {
                string icon = hm.Yuklendi ? "✓" : (hm.Lotlar.Count > 0 ? "◐" : "○");
                string lotInfo = "";
                if (hm.Lotlar.Count == 1)
                    lotInfo = " [" + hm.Lotlar[0].LotNo + "]";
                else if (hm.Lotlar.Count > 1)
                    lotInfo = string.Format(" [{0} lot]", hm.Lotlar.Count);

                hmText += string.Format("{0} {1}: {2}/{3} kg{4}\n",
                    icon, hm.Ad,
                    hm.YuklenenToplamKg.ToString("0.#"),
                    hm.MiktarKg.ToString("0.#"),
                    lotInfo);
            }
            _lblHammaddeler.Text = hmText;

            _lblFireIlave.Text = "Fire: 0 kg | İlave: 0 kg";
        }

        private void ToggleCollapse()
        {
            _collapsed = !_collapsed;
            _pnlIcerik.Visible = !_collapsed;
            this.Height = _collapsed ? 30 : 280;
            _lblBaslik.Text = (_collapsed ? "▶ " : "▼ ") +
                (_recipe != null ? _recipe.UrunAdi : "ÜRETİM ÖZETİ");
        }
    }
}
