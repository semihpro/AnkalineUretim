using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace WindowsFormsApp1.Tour
{
    /// <summary>
    /// Ana formun üstüne yarı şeffaf siyah örtü çeker; vurgulanan kontrolün etrafında
    /// "spotlight" deliği bırakır. Tıklamalar delik dışında bizim formumuzu hit eder
    /// (Region.Exclude ile hedef bölge formdan çıkarılır → tıklamalar alttaki forma geçer).
    /// </summary>
    public class TourOverlay : Form
    {
        private Rectangle _holeRect;        // Form-yerel koordinat
        private bool _hasHole;

        public TourOverlay(Form owner)
        {
            this.Owner = owner;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.BackColor = Color.Black;
            this.Opacity = 0.55;
            this.DoubleBuffered = true;
            this.TopMost = true;

            // Owner formla aynı bounds
            UpdateBoundsFrom(owner);
            owner.LocationChanged += (s, e) => UpdateBoundsFrom(owner);
            owner.SizeChanged     += (s, e) => UpdateBoundsFrom(owner);
        }

        private void UpdateBoundsFrom(Form f)
        {
            this.Bounds = f.Bounds;          // ekran koordinatı
            ApplyRegion();
        }

        /// <summary>Hedef control etrafında spotlight deliği açar.</summary>
        public void ShowHoleAround(Control target, int padding = 6)
        {
            if (target == null) { ClearHole(); return; }
            // Hedefi ekran koordinatından bizim form-yerel koordinatımıza çevir
            Rectangle screen = target.RectangleToScreen(target.ClientRectangle);
            screen.Inflate(padding, padding);
            _holeRect = this.RectangleToClient(screen);
            _hasHole = true;
            ApplyRegion();
            Invalidate();
        }

        public void ClearHole()
        {
            _hasHole = false;
            ApplyRegion();
            Invalidate();
        }

        private void ApplyRegion()
        {
            if (this.Width <= 0 || this.Height <= 0) return;
            var path = new GraphicsPath();
            path.AddRectangle(this.ClientRectangle);
            if (_hasHole)
            {
                // Yuvarlatılmış köşe için 8 px radius
                path.AddPath(MakeRoundedRect(_holeRect, 8), true);
            }
            // EvenOdd: dış dikdörtgen "doğru", iç delik "ters" → sadece dış alan görünür
            this.Region = new Region(path) { };
            // Region için pathFillMode default
            using (var r = new Region(path))
            {
                r.Xor(new Region(_holeRect));    // backup; bazı sürümlerde alternate path gerekiyor
            }
            // Aslında: yukarıdaki AddPath ikinci argüman 'true' tek başına yeterli ama bazı GDI+
            // kombinasyonlarında EvenOdd modu lazım — basitleştirelim:
            var pathSimple = new GraphicsPath(FillMode.Alternate);
            pathSimple.AddRectangle(this.ClientRectangle);
            if (_hasHole) pathSimple.AddPath(MakeRoundedRect(_holeRect, 8), true);
            this.Region = new Region(pathSimple);
        }

        private static GraphicsPath MakeRoundedRect(Rectangle rect, int r)
        {
            var path = new GraphicsPath();
            int d = r * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Karartma: form bg color + opacity
            base.OnPaintBackground(e);
        }

        // Klavye ile dışarı odaklanmasın
        protected override bool ShowWithoutActivation { get { return true; } }

        public Rectangle HoleRectClient { get { return _holeRect; } }
        public bool HasHole { get { return _hasHole; } }
    }
}
