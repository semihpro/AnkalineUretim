using System;
using System.Drawing;
using System.Windows.Forms;
using WindowsFormsApp1.Models;
using WindowsFormsApp1.Services;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Manuel duruş için sebep + açıklama alan basit diyalog.
    /// </summary>
    public class FrmDurusReason : Form
    {
        private ComboBox _cmbSebep;
        private TextBox  _txtAciklama;
        private Button   _btnOk;
        private Button   _btnCancel;

        public StopReason SelectedReason { get; private set; }
        public string Aciklama { get; private set; }

        public FrmDurusReason()
        {
            this.Text = "Duruş Sebebi";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
            this.ClientSize = new Size(420, 220);
            this.Font = new Font("Segoe UI", 9F);

            var lblSebep = new Label { Text = "Sebep:", Location = new Point(15, 18), AutoSize = true };
            _cmbSebep = new ComboBox
            {
                Location = new Point(85, 15),
                Size = new Size(310, 23),
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            _cmbSebep.Items.AddRange(Enum.GetNames(typeof(StopReason)));
            _cmbSebep.SelectedIndex = 0;

            var lblAciklama = new Label { Text = "Açıklama:", Location = new Point(15, 50), AutoSize = true };
            _txtAciklama = new TextBox
            {
                Location = new Point(85, 50),
                Size = new Size(310, 80),
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Segoe UI", 9F)
            };

            _btnOk = new Button
            {
                Text = "Tamam",
                Location = new Point(195, 165),
                Size = new Size(95, 32),
                DialogResult = DialogResult.OK,
                BackColor = Color.LightSalmon,
                Font = new Font("Segoe UI", 9F, FontStyle.Bold)
            };
            _btnOk.Click += (s, e) =>
            {
                SelectedReason = (StopReason)Enum.Parse(typeof(StopReason), _cmbSebep.SelectedItem.ToString());
                Aciklama = _txtAciklama.Text.Trim();
            };

            _btnCancel = new Button
            {
                Text = "İptal",
                Location = new Point(295, 165),
                Size = new Size(95, 32),
                DialogResult = DialogResult.Cancel
            };

            this.AcceptButton = _btnOk;
            this.CancelButton = _btnCancel;

            this.Controls.AddRange(new Control[]
            {
                lblSebep, _cmbSebep,
                lblAciklama, _txtAciklama,
                _btnOk, _btnCancel
            });

            // Ses ile açıklama girişi
            SpeechHelper.MikrofonEkle(_txtAciklama, true);
        }
    }
}
