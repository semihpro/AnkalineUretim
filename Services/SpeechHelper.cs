using System;
using System.Drawing;
using System.Globalization;
using System.Speech.Recognition;
using System.Windows.Forms;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// TextBox yanına mikrofon butonu ekleyerek ses ile veri girişi sağlar.
    /// System.Speech.Recognition kullanır — Windows'un yerleşik konuşma tanıma motoru.
    ///
    /// Kullanım:
    ///   SpeechHelper.MikrofonEkle(txtLotNo);          // TextBox'un sağına 🎤 butonu koyar
    ///   SpeechHelper.MikrofonEkle(txtNotlar, true);   // Mevcut metne ekler (append)
    /// </summary>
    public static class SpeechHelper
    {
        private static SpeechRecognitionEngine _engine;
        private static TextBox _aktifTextBox;
        private static Button _aktifBtn;
        private static bool _appendMode;
        private static bool _dinliyor;

        /// <summary>
        /// Verilen TextBox'un sağına 🎤 mikrofon butonu ekler.
        /// Butona basınca dinlemeye başlar, tekrar basınca veya konuşma bitince durur.
        /// </summary>
        /// <param name="txt">Hedef TextBox</param>
        /// <param name="append">true: mevcut metne ekle, false: üzerine yaz</param>
        /// <param name="parent">Butonun ekleneceği container (null ise TextBox'un parent'ı)</param>
        public static Button MikrofonEkle(TextBox txt, bool append = false, Control parent = null)
        {
            var container = parent ?? txt.Parent;
            if (container == null) return null;

            int btnSize = txt.Height;
            var btn = new Button
            {
                Text = "\U0001F3A4",   // 🎤
                Size = new Size(btnSize + 8, btnSize),
                Location = new Point(txt.Right + 4, txt.Top),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 10F),
                BackColor = Color.FromArgb(240, 240, 245),
                Cursor = Cursors.Hand,
                Tag = "mic_idle"
            };
            btn.FlatAppearance.BorderColor = Color.FromArgb(180, 180, 185);
            btn.FlatAppearance.BorderSize = 1;

            var toolTip = new ToolTip();
            toolTip.SetToolTip(btn, "Ses ile giriş — basın ve konuşun");

            btn.Click += (s, e) =>
            {
                if (_dinliyor && _aktifBtn == btn)
                {
                    DinlemeyiDurdur();
                }
                else
                {
                    DinlemeyeBasla(txt, btn, append);
                }
            };

            container.Controls.Add(btn);
            btn.BringToFront();

            return btn;
        }

        private static void DinlemeyeBasla(TextBox txt, Button btn, bool append)
        {
            // Önceki dinleme varsa durdur
            if (_dinliyor) DinlemeyiDurdur();

            try
            {
                _engine = new SpeechRecognitionEngine(new CultureInfo("tr-TR"));
            }
            catch
            {
                try
                {
                    // Türkçe yoksa sistemin varsayılan dilini kullan
                    _engine = new SpeechRecognitionEngine(CultureInfo.CurrentCulture);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Konuşma tanıma başlatılamadı.\n\n" +
                        "Windows Ayarları → Zaman ve Dil → Konuşma bölümünden\n" +
                        "dil paketini yüklemeniz gerekebilir.\n\n" + ex.Message,
                        "Ses Tanıma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
            }

            _aktifTextBox = txt;
            _aktifBtn = btn;
            _appendMode = append;
            _dinliyor = true;

            // Serbest dikte modu
            _engine.LoadGrammar(new DictationGrammar());

            _engine.SpeechRecognized += Engine_SpeechRecognized;
            _engine.SpeechRecognitionRejected += Engine_SpeechRejected;
            _engine.RecognizeCompleted += Engine_RecognizeCompleted;

            _engine.SetInputToDefaultAudioDevice();

            // UI geri bildirimi — buton kırmızıya döner
            btn.BackColor = Color.FromArgb(220, 50, 50);
            btn.ForeColor = Color.White;
            btn.Tag = "mic_active";

            // Asenkron dinleme başlat (tek seferlik)
            _engine.RecognizeAsync(RecognizeMode.Multiple);
        }

        private static void DinlemeyiDurdur()
        {
            if (_engine != null)
            {
                try { _engine.RecognizeAsyncCancel(); } catch { }
                try { _engine.Dispose(); } catch { }
                _engine = null;
            }

            if (_aktifBtn != null)
            {
                _aktifBtn.BackColor = Color.FromArgb(240, 240, 245);
                _aktifBtn.ForeColor = Color.Black;
                _aktifBtn.Tag = "mic_idle";
            }

            _dinliyor = false;
            _aktifTextBox = null;
            _aktifBtn = null;
        }

        private static void Engine_SpeechRecognized(object sender, SpeechRecognizedEventArgs e)
        {
            if (_aktifTextBox == null || e.Result == null) return;
            if (e.Result.Confidence < 0.3f) return; // Çok düşük güven → yoksay

            string metin = e.Result.Text;
            if (string.IsNullOrEmpty(metin)) return;

            if (_aktifTextBox.InvokeRequired)
            {
                _aktifTextBox.Invoke(new Action(() => MetniYaz(metin)));
            }
            else
            {
                MetniYaz(metin);
            }
        }

        private static void MetniYaz(string metin)
        {
            if (_aktifTextBox == null) return;

            // Placeholder temizle
            if (_aktifTextBox.ForeColor == Color.Gray)
            {
                _aktifTextBox.Text = "";
                _aktifTextBox.ForeColor = Color.Black;
            }

            if (_appendMode && !string.IsNullOrEmpty(_aktifTextBox.Text))
            {
                _aktifTextBox.Text += " " + metin;
            }
            else
            {
                _aktifTextBox.Text = metin;
            }

            _aktifTextBox.SelectionStart = _aktifTextBox.Text.Length;
        }

        private static void Engine_SpeechRejected(object sender, SpeechRecognitionRejectedEventArgs e)
        {
            // Anlaşılmadı — sessiz geç
        }

        private static void Engine_RecognizeCompleted(object sender, RecognizeCompletedEventArgs e)
        {
            // Otomatik durdurma durumunda UI'ı resetle
            if (_dinliyor && _aktifBtn != null)
            {
                if (_aktifBtn.InvokeRequired)
                    _aktifBtn.Invoke(new Action(() => DinlemeyiDurdur()));
                else
                    DinlemeyiDurdur();
            }
        }

        /// <summary>
        /// Uygulama kapanırken çağrılmalı.
        /// </summary>
        public static void Dispose()
        {
            DinlemeyiDurdur();
        }
    }
}
