using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Controls
{
    /// <summary>
    /// Bir proses adımını buton/kart olarak gösterir.
    /// Aksiyon yapılabilir adımlar (Bekliyor durumunda) RENKLİ ve TIKLANABİLİR,
    /// pasif durumdakiler (Çalışıyor / Tamamlandı / Ariza) GRİ ve sadece bilgi amaçlı.
    /// </summary>
    public class AdimKart : Panel
    {
        public ProcessStep Adim { get; private set; }
        public event EventHandler ActionRequested;

        private Label _lblNo;          // Adım numarası (sol)
        private Label _lblTip;         // Tip etiketi
        private Label _lblAciklama;    // Açıklama
        private Label _lblMakine;      // Mak/Süre
        private Label _lblStatus;      // Sağda büyük durum/aksiyon yazısı

        public AdimKart(ProcessStep adim)
        {
            Adim = adim;
            this.Size = new Size(0, 70);   // genişlik FlowLayoutPanel'den alır
            this.Margin = new Padding(4);
            this.Cursor = Cursors.Hand;

            // Adım numarası — sol kutusu büyük
            _lblNo = new Label
            {
                Text = adim.AdimNo.ToString(),
                Location = new Point(0, 0),
                Size = new Size(60, 70),
                Font = new Font("Segoe UI", 24F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(80, 80, 90)
            };

            // Tip + Açıklama (orta)
            _lblTip = new Label
            {
                Text = adim.Tip.ToString(),
                Location = new Point(72, 6),
                AutoSize = true,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.FromArgb(80, 80, 90)
            };
            _lblAciklama = new Label
            {
                Text = adim.Aciklama,
                Location = new Point(72, 26),
                Size = new Size(460, 24),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(40, 40, 40)
            };
            _lblMakine = new Label
            {
                Text = BuildSubText(),
                Location = new Point(72, 50),
                Size = new Size(460, 16),
                Font = new Font("Segoe UI", 9F),
                ForeColor = Color.FromArgb(100, 100, 100)
            };

            // Sağda büyük durum/aksiyon yazısı
            _lblStatus = new Label
            {
                Location = new Point(540, 0),
                Size = new Size(280, 70),
                Font = new Font("Segoe UI", 13F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White
            };

            this.Controls.Add(_lblNo);
            this.Controls.Add(_lblTip);
            this.Controls.Add(_lblAciklama);
            this.Controls.Add(_lblMakine);
            this.Controls.Add(_lblStatus);

            // Tıklamalar — kartın her yeri click yakalasın
            this.Click       += OnClick;
            _lblNo.Click     += OnClick;
            _lblTip.Click    += OnClick;
            _lblAciklama.Click += OnClick;
            _lblMakine.Click += OnClick;
            _lblStatus.Click += OnClick;

            this.Resize += (s, e) =>
            {
                // _lblStatus sağa yapışsın
                _lblStatus.Location = new Point(this.Width - 280, 0);
                _lblAciklama.Size  = new Size(this.Width - 80 - 290, 24);
                _lblMakine.Size    = new Size(this.Width - 80 - 290, 16);
            };

            UpdateAppearance();
        }

        private string BuildSubText()
        {
            string mak = Adim.MakinaId.HasValue ? "Makine: " + Adim.MakinaId : "";
            string sure = Adim.HedefSureSn > 0 ? "Süre: " + Adim.HedefSureDk.ToString("0.#") + " dk" : "";
            string hiz  = Adim.HedefHiz.HasValue ? "Hız: " + Adim.HedefHiz.Value.ToString("0.0") : "";
            return string.Join("    ", new[] { mak, sure, hiz });
        }

        private void OnClick(object sender, EventArgs e)
        {
            // Sadece tıklanabilir durumlardaysa aksiyon isteği gönder
            if (IsActionable() && ActionRequested != null) ActionRequested(this, EventArgs.Empty);
        }

        public bool IsActionable()
        {
            // Bekliyor → BAŞLAT/Onayla
            // Tamamlandi → Geri Al (operatör hata yaptıysa)
            // Çalışıyor / Durduruldu / EkSure / Ariza → tıklama yok
            switch (Adim.Durum)
            {
                case StepStatus.Bekliyor:
                case StepStatus.Tamamlandi:
                    return true;
                default:
                    return false;
            }
        }

        public void Refresh(ProcessStep adim)
        {
            Adim = adim;
            _lblAciklama.Text = adim.Aciklama;
            _lblMakine.Text = BuildSubText();
            UpdateAppearance();
        }

        private void UpdateAppearance()
        {
            // Renk + sağ etiket içeriği duruma göre
            Color noColor, statusBg, cardBg;
            string statusText;

            if (Adim.Durum == StepStatus.Bekliyor)
            {
                // Aksiyon yapılabilir — TİP'e göre renk
                switch (Adim.Tip)
                {
                    case StepType.Karistirma:
                        noColor   = Color.FromArgb(46, 160, 67);
                        statusBg  = Color.FromArgb(46, 160, 67);
                        statusText = "▶ BAŞLAT için tıklayın";
                        cardBg    = Color.FromArgb(232, 248, 233);
                        break;
                    case StepType.HammaddeEkleme:
                        noColor   = Color.FromArgb(60, 90, 180);
                        statusBg  = Color.FromArgb(60, 90, 180);
                        statusText = "Hammaddeler yüklendi → ✓";
                        cardBg    = Color.FromArgb(232, 240, 252);
                        break;
                    case StepType.LabNumune:
                        noColor   = Color.FromArgb(150, 80, 180);
                        statusBg  = Color.FromArgb(150, 80, 180);
                        statusText = "Lab onayını işaretle → ✓";
                        cardBg    = Color.FromArgb(245, 235, 252);
                        break;
                    case StepType.Bekleme:
                        noColor   = Color.FromArgb(120, 130, 140);
                        statusBg  = Color.FromArgb(120, 130, 140);
                        statusText = "Bekleme tamam → ✓";
                        cardBg    = Color.FromArgb(240, 242, 245);
                        break;
                    case StepType.ManuelOnay:
                        noColor   = Color.FromArgb(220, 130, 30);
                        statusBg  = Color.FromArgb(220, 130, 30);
                        statusText = "Manuel onayla → ✓";
                        cardBg    = Color.FromArgb(255, 240, 220);
                        break;
                    default:
                        noColor   = Color.FromArgb(80, 80, 90);
                        statusBg  = Color.FromArgb(80, 80, 90);
                        statusText = "İşle";
                        cardBg    = Color.White;
                        break;
                }
                this.Cursor = Cursors.Hand;
            }
            else if (Adim.Durum == StepStatus.Calisiyor)
            {
                noColor   = Color.FromArgb(46, 160, 67);
                statusBg  = Color.FromArgb(46, 160, 67);
                statusText = "● ÇALIŞIYOR";
                cardBg    = Color.FromArgb(232, 248, 233);
                this.Cursor = Cursors.Default;
            }
            else if (Adim.Durum == StepStatus.Durduruldu)
            {
                noColor   = Color.FromArgb(230, 130, 50);
                statusBg  = Color.FromArgb(230, 130, 50);
                statusText = "❚❚ Duruşta";
                cardBg    = Color.FromArgb(255, 240, 222);
                this.Cursor = Cursors.Default;
            }
            else if (Adim.Durum == StepStatus.EkSure)
            {
                noColor   = Color.FromArgb(220, 180, 30);
                statusBg  = Color.FromArgb(220, 180, 30);
                statusText = "+ EK SÜRE";
                cardBg    = Color.FromArgb(255, 250, 220);
                this.Cursor = Cursors.Default;
            }
            else if (Adim.Durum == StepStatus.Tamamlandi)
            {
                // Tamamlandı — gri ama tıklanabilir (geri al)
                noColor   = Color.FromArgb(120, 120, 130);
                statusBg  = Color.FromArgb(120, 120, 130);
                statusText = "✓ TAMAMLANDI  ↺ geri almak için tıkla";
                cardBg    = Color.FromArgb(240, 240, 244);
                this.Cursor = Cursors.Hand;
            }
            else // Ariza
            {
                noColor   = Color.FromArgb(200, 50, 50);
                statusBg  = Color.FromArgb(200, 50, 50);
                statusText = "⚠ ARIZA";
                cardBg    = Color.FromArgb(255, 232, 232);
                this.Cursor = Cursors.Default;
            }

            _lblNo.BackColor    = noColor;
            _lblStatus.BackColor = statusBg;
            _lblStatus.Text     = statusText;
            this.BackColor      = cardBg;

            // Tip metnini renkle
            _lblTip.ForeColor = noColor;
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
