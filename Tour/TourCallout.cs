using System;
using System.Drawing;
using System.Windows.Forms;

namespace WindowsFormsApp1.Tour
{
    /// <summary>
    /// Tur sırasında gösterilen açıklama balonu. Beyaz arka planlı küçük bir form;
    /// başlık + açıklama + Önceki / Sonraki / Geç butonları + adım sayacı içerir.
    /// </summary>
    public class TourCallout : Form
    {
        private readonly Label _lblTitle;
        private readonly Label _lblDescription;
        private readonly Label _lblStepCounter;
        private readonly Button _btnPrev;
        private readonly Button _btnNext;
        private readonly Button _btnSkip;

        public event EventHandler PrevClicked;
        public event EventHandler NextClicked;
        public event EventHandler SkipClicked;

        public TourCallout()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.BackColor = Color.White;
            this.TopMost = true;
            this.Size = new Size(420, 220);
            this.Padding = new Padding(0);

            _lblTitle = new Label
            {
                Location = new Point(18, 16),
                Size = new Size(384, 28),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 80, 160),
                Text = ""
            };

            _lblDescription = new Label
            {
                Location = new Point(18, 50),
                Size = new Size(384, 110),
                Font = new Font("Segoe UI", 10F),
                ForeColor = Color.FromArgb(40, 40, 40),
                Text = ""
            };

            _lblStepCounter = new Label
            {
                Location = new Point(18, 178),
                Size = new Size(80, 24),
                Font = new Font("Segoe UI", 9F, FontStyle.Italic),
                ForeColor = Color.Gray,
                Text = "1 / 1"
            };

            _btnSkip = new Button
            {
                Text = "Geç",
                Location = new Point(110, 175),
                Size = new Size(70, 30),
                Font = new Font("Segoe UI", 9F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.WhiteSmoke
            };
            _btnSkip.FlatAppearance.BorderColor = Color.LightGray;
            _btnSkip.Click += (s, e) => { if (SkipClicked != null) SkipClicked(this, e); };

            _btnPrev = new Button
            {
                Text = "← Önceki",
                Location = new Point(220, 175),
                Size = new Size(85, 30),
                Font = new Font("Segoe UI", 9F),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.WhiteSmoke
            };
            _btnPrev.FlatAppearance.BorderColor = Color.LightGray;
            _btnPrev.Click += (s, e) => { if (PrevClicked != null) PrevClicked(this, e); };

            _btnNext = new Button
            {
                Text = "Sonraki →",
                Location = new Point(310, 175),
                Size = new Size(95, 30),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(30, 80, 160),
                ForeColor = Color.White
            };
            _btnNext.FlatAppearance.BorderColor = Color.FromArgb(30, 80, 160);
            _btnNext.Click += (s, e) => { if (NextClicked != null) NextClicked(this, e); };

            this.Controls.Add(_lblTitle);
            this.Controls.Add(_lblDescription);
            this.Controls.Add(_lblStepCounter);
            this.Controls.Add(_btnSkip);
            this.Controls.Add(_btnPrev);
            this.Controls.Add(_btnNext);
        }

        protected override bool ShowWithoutActivation { get { return false; } }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            // Hafif çerçeve
            using (var pen = new Pen(Color.FromArgb(30, 80, 160), 2))
            {
                e.Graphics.DrawRectangle(pen, 0, 0, this.Width - 1, this.Height - 1);
            }
            // Üst aksan şerit
            using (var brush = new SolidBrush(Color.FromArgb(30, 80, 160)))
            {
                e.Graphics.FillRectangle(brush, 0, 0, this.Width, 6);
            }
        }

        public void SetContent(string title, string description, int currentStep, int totalSteps,
                               bool canPrev, bool isLastStep)
        {
            _lblTitle.Text = title;
            _lblDescription.Text = description;
            _lblStepCounter.Text = string.Format("{0} / {1}", currentStep, totalSteps);
            _btnPrev.Enabled = canPrev;
            _btnPrev.ForeColor = canPrev ? Color.Black : Color.LightGray;
            _btnNext.Text = isLastStep ? "Bitir ✓" : "Sonraki →";
            _btnSkip.Visible = !isLastStep;
        }

        /// <summary>Bu callout'u verilen ekran-koordinatındaki hedef dikdörtgenin yanında konumlar.</summary>
        public void PlaceNear(Rectangle targetScreenRect, CalloutPosition pref, Rectangle screenBounds)
        {
            int margin = 14;
            int w = this.Width, h = this.Height;
            Point loc;

            if (pref == CalloutPosition.Center)
            {
                loc = new Point(
                    screenBounds.X + (screenBounds.Width - w) / 2,
                    screenBounds.Y + (screenBounds.Height - h) / 2);
                this.Location = loc;
                return;
            }

            // Auto: en uygun konumu seç
            if (pref == CalloutPosition.Auto)
            {
                if (targetScreenRect.Bottom + margin + h <= screenBounds.Bottom)
                    pref = CalloutPosition.Bottom;
                else if (targetScreenRect.Top - margin - h >= screenBounds.Top)
                    pref = CalloutPosition.Top;
                else if (targetScreenRect.Right + margin + w <= screenBounds.Right)
                    pref = CalloutPosition.Right;
                else
                    pref = CalloutPosition.Left;
            }

            switch (pref)
            {
                case CalloutPosition.Bottom:
                    loc = new Point(targetScreenRect.X + targetScreenRect.Width / 2 - w / 2,
                                    targetScreenRect.Bottom + margin);
                    break;
                case CalloutPosition.Top:
                    loc = new Point(targetScreenRect.X + targetScreenRect.Width / 2 - w / 2,
                                    targetScreenRect.Top - margin - h);
                    break;
                case CalloutPosition.Right:
                    loc = new Point(targetScreenRect.Right + margin,
                                    targetScreenRect.Y + targetScreenRect.Height / 2 - h / 2);
                    break;
                default: // Left
                    loc = new Point(targetScreenRect.X - margin - w,
                                    targetScreenRect.Y + targetScreenRect.Height / 2 - h / 2);
                    break;
            }

            // Ekran sınırlarını aşmasın
            if (loc.X < screenBounds.X + 4) loc.X = screenBounds.X + 4;
            if (loc.Y < screenBounds.Y + 4) loc.Y = screenBounds.Y + 4;
            if (loc.X + w > screenBounds.Right - 4) loc.X = screenBounds.Right - w - 4;
            if (loc.Y + h > screenBounds.Bottom - 4) loc.Y = screenBounds.Bottom - h - 4;

            this.Location = loc;
        }
    }
}
