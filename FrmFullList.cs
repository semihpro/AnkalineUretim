using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Controls;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1
{
    /// <summary>
    /// "Tümünü Göster" popup — Hammadde veya Adım listesini büyük scroll'lu pencerede gösterir.
    /// M1 popup → ekranın sol yarısı, M2 popup → sağ yarısı.
    /// İçindeki kartlar tıklanabilir; değişiklikler ana forma yansır.
    /// </summary>
    public class FrmFullList : Form
    {
        private readonly int _machineId;
        private readonly Recipe _wo;
        private readonly bool _isSteps;
        private readonly Action<HammaddeKart> _onMaterialChanged;
        private readonly Action<AdimKart> _onStepChanged;

        private FlowLayoutPanel _flp;
        private Color _theme;

        public FrmFullList(int machineId, Recipe wo, bool isSteps,
                            Action<HammaddeKart> onMaterialChanged,
                            Action<AdimKart> onStepChanged)
        {
            _machineId = machineId;
            _wo = wo;
            _isSteps = isSteps;
            _onMaterialChanged = onMaterialChanged;
            _onStepChanged = onStepChanged;
            _theme = machineId == 1 ? Color.FromArgb(30, 90, 160) : Color.FromArgb(220, 110, 35);

            BuildUI();
            FillContent();
        }

        private void BuildUI()
        {
            // Ekranın yarısını kapla — M1 sol, M2 sağ
            var screen = Screen.PrimaryScreen.WorkingArea;
            int w = screen.Width / 2 - 40;
            int h = screen.Height - 80;
            int x = _machineId == 1 ? screen.Left + 20 : screen.Left + screen.Width / 2 + 20;
            int y = screen.Top + 40;

            this.Text = "Makine " + _machineId + " — " + (_isSteps ? "Tüm Proses Adımları" : "Tüm Hammaddeler");
            this.FormBorderStyle = FormBorderStyle.SizableToolWindow;
            this.StartPosition = FormStartPosition.Manual;
            this.Bounds = new Rectangle(x, y, w, h);
            this.MinimumSize = new Size(700, 500);
            this.Font = new Font("Segoe UI", 11F);
            this.BackColor = Color.White;
            this.ShowInTaskbar = false;

            // HEADER (renkli şerit)
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = 70,
                BackColor = _theme
            };
            var lblTitle = new Label
            {
                Text = "MAKİNE " + _machineId + " — " + (_isSteps ? "Tüm Proses Adımları" : "Tüm Hammaddeler"),
                Location = new Point(20, 14),
                Size = new Size(w - 200, 44),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleLeft
            };
            var btnClose = new Button
            {
                Text = "✕ KAPAT",
                Location = new Point(w - 160, 18),
                Size = new Size(140, 36),
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                BackColor = Color.FromArgb(200, 50, 50),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
                DialogResult = DialogResult.OK
            };
            btnClose.FlatAppearance.BorderSize = 0;
            header.Controls.Add(lblTitle);
            header.Controls.Add(btnClose);
            this.Controls.Add(header);

            // FlowLayoutPanel — scrollable
            _flp = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                BackColor = Color.FromArgb(248, 248, 252),
                Padding = new Padding(8)
            };
            this.Controls.Add(_flp);
            _flp.BringToFront();
            // Header'ı üste getir (Dock sırası)
            header.BringToFront();

            this.AcceptButton = btnClose;
            this.CancelButton = btnClose;
        }

        private void FillContent()
        {
            _flp.SuspendLayout();
            _flp.Controls.Clear();

            int targetWidth = _flp.ClientSize.Width - _flp.Padding.Horizontal -
                SystemInformation.VerticalScrollBarWidth - 8;

            if (_isSteps)
            {
                foreach (var step in _wo.Adimlar)
                {
                    var kart = new AdimKart(step) { Width = targetWidth };
                    var captured = step;
                    kart.ActionRequested += (s, e) => HandleStepClick(captured, kart);
                    _flp.Controls.Add(kart);
                }
            }
            else
            {
                foreach (var m in _wo.Hammaddeler)
                {
                    var kart = new HammaddeKart(m, _theme) { Width = targetWidth };
                    kart.CardClicked += (s, e) => HandleMaterialClick(kart);
                    _flp.Controls.Add(kart);
                }
            }

            _flp.ResumeLayout();
        }

        private void HandleMaterialClick(HammaddeKart kart)
        {
            using (var dlg = new FrmHammaddeYukle(kart.Material, _theme))
            {
                if (dlg.ShowDialog(this) == DialogResult.OK && dlg.Updated)
                {
                    kart.Refresh(dlg.Material);
                    if (_onMaterialChanged != null) _onMaterialChanged(kart);
                }
            }
        }

        private void HandleStepClick(ProcessStep step, AdimKart kart)
        {
            // Adım popup'ta tıklanırsa: ana formdaki HandleStepAction logic'ine yönlendirmek lazım.
            // Bu popup salt görüntüleyici — değişiklik için ana formda işlemi bekle.
            MessageBox.Show(
                "Adım işlemleri ana ekrandaki kartlar üzerinden yapılır.\n\n" +
                "Bu popup sadece tüm adımları görüntülemenizi sağlar.\n" +
                "Lütfen popup'u kapatıp ana ekrandaki ilgili adıma tıklayın.",
                "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }
}
