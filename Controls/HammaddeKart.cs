using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Controls
{
    /// <summary>
    /// Hammadde satırı — Proses Adımları gibi geniş liste satırı.
    /// Sol: Sıra No (büyük renkli kutu) | Orta: Ad + Miktar + Lot | Sağ: Durum + tıkla ipucu
    /// Yüklendi durumda yeşil tonlu, bekliyor durumda beyaz/turuncu.
    /// </summary>
    public class HammaddeKart : Panel
    {
        public RawMaterial Material { get; private set; }
        public event EventHandler CardClicked;

        private readonly Label _lblNo;
        private readonly Label _lblAd;
        private readonly Label _lblMiktar;
        private readonly Label _lblLotNo;
        private readonly Label _lblDurum;
        private readonly Color _themeColor;

        public HammaddeKart(RawMaterial material, Color themeColor)
        {
            Material = material;
            _themeColor = themeColor;
            this.Size = new Size(0, 70);   // genişlik FlowLayoutPanel'den alır
            this.Margin = new Padding(4);
            this.Cursor = Cursors.Hand;

            // Sol: Sıra No (60 wide × 70 tall, büyük)
            _lblNo = new Label
            {
                Text = material.SiraNo.ToString(),
                Location = new Point(0, 0),
                Size = new Size(60, 70),
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White
            };

            // Orta üst: Ad
            _lblAd = new Label
            {
                Text = material.Ad,
                Location = new Point(72, 8),
                Size = new Size(280, 28),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40),
                BackColor = Color.Transparent
            };

            // Orta alt: Miktar
            _lblMiktar = new Label
            {
                Text = material.MiktarKg.ToString("0.000") + " kg",
                Location = new Point(72, 38),
                Size = new Size(160, 22),
                Font = new Font("Consolas", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 60),
                BackColor = Color.Transparent
            };

            // Orta sağ: Lot No
            _lblLotNo = new Label
            {
                Text = "Lot: -",
                Location = new Point(240, 38),
                Size = new Size(220, 22),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(80, 80, 80),
                BackColor = Color.Transparent
            };

            // Sağ: Durum (geniş — Adım kartındaki gibi)
            _lblDurum = new Label
            {
                Text = "● BEKLİYOR",
                Location = new Point(540, 0),
                Size = new Size(280, 70),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White
            };

            this.Controls.Add(_lblNo);
            this.Controls.Add(_lblAd);
            this.Controls.Add(_lblMiktar);
            this.Controls.Add(_lblLotNo);
            this.Controls.Add(_lblDurum);

            // Tıklama — kartın her yeri click yakalasın
            this.Click       += OnClick;
            _lblNo.Click     += OnClick;
            _lblAd.Click     += OnClick;
            _lblMiktar.Click += OnClick;
            _lblLotNo.Click  += OnClick;
            _lblDurum.Click  += OnClick;

            this.Resize += (s, e) =>
            {
                // _lblDurum sağa yapışsın
                _lblDurum.Location = new Point(this.Width - 280, 0);
                _lblAd.Size = new Size(this.Width - 80 - 290, 28);
                // Lot No genişliği güncellensin
                int lotMaxWidth = this.Width - 240 - 290;
                if (lotMaxWidth < 100) lotMaxWidth = 100;
                _lblLotNo.Size = new Size(lotMaxWidth, 22);
            };

            UpdateAppearance();
        }

        private void OnClick(object sender, EventArgs e)
        {
            if (CardClicked != null) CardClicked(this, EventArgs.Empty);
        }

        public void Refresh(RawMaterial m)
        {
            Material = m;
            _lblAd.Text = m.Ad;
            _lblMiktar.Text = m.MiktarKg.ToString("0.000") + " kg";
            UpdateAppearance();
        }

        private void UpdateAppearance()
        {
            if (Material.Yuklendi)
            {
                _lblNo.BackColor = Color.FromArgb(46, 160, 67);
                _lblDurum.Text = string.Format("✓ {0}/{1} kg ({2} lot)",
                    Material.YuklenenToplamKg.ToString("0.#"), Material.MiktarKg.ToString("0.#"),
                    Material.Lotlar.Count);
                _lblDurum.BackColor = Color.FromArgb(46, 160, 67);
                this.BackColor = Color.FromArgb(232, 248, 233);
            }
            else if (Material.Lotlar.Count > 0)
            {
                // Kısmi yükleme — sarı
                _lblNo.BackColor = Color.FromArgb(200, 160, 40);
                _lblDurum.Text = string.Format("◐ {0}/{1} kg ({2} lot)",
                    Material.YuklenenToplamKg.ToString("0.#"), Material.MiktarKg.ToString("0.#"),
                    Material.Lotlar.Count);
                _lblDurum.BackColor = Color.FromArgb(200, 160, 40);
                this.BackColor = Color.FromArgb(255, 248, 225);
            }
            else
            {
                _lblNo.BackColor = _themeColor;
                _lblDurum.Text = "● BEKLİYOR — tıklayın";
                _lblDurum.BackColor = Color.FromArgb(110, 120, 135);
                this.BackColor = Color.White;
            }

            // Lot bilgisi satırı
            if (Material.Lotlar.Count == 0)
                _lblLotNo.Text = "Lot: -";
            else if (Material.Lotlar.Count == 1)
                _lblLotNo.Text = "Lot: " + Material.Lotlar[0].LotNo;
            else
                _lblLotNo.Text = string.Format("{0} lot: {1}...",
                    Material.Lotlar.Count, Material.Lotlar[0].LotNo);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (var pen = new Pen(Color.FromArgb(180, 180, 190), 1))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }
        }
    }
}
