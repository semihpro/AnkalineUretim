using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace WindowsFormsApp1.Tour
{
    /// <summary>
    /// IntroJS tarzı adım adım rehber. Bir Form'a ve TourStep listesine bağlanır,
    /// Start() çağrıldığında karartma + spotlight + callout sistemini açar.
    /// </summary>
    public class TourManager
    {
        private readonly Form _ownerForm;
        private readonly List<TourStep> _steps;
        private TourOverlay _overlay;
        private TourCallout _callout;
        private int _index;
        private bool _running;

        /// <summary>Tur başarıyla bitirildiğinde işaretlenecek dosya (ilk açılış kontrolü için).</summary>
        public string CompletionFlagFile { get; set; }

        public TourManager(Form ownerForm, List<TourStep> steps)
        {
            _ownerForm = ownerForm;
            _steps = steps ?? new List<TourStep>();
        }

        public bool IsRunning { get { return _running; } }

        /// <summary>
        /// İlk açılışta otomatik başlatma kontrolü:
        /// CompletionFlagFile yoksa true döner.
        /// </summary>
        public bool ShouldAutoStart()
        {
            if (string.IsNullOrEmpty(CompletionFlagFile)) return false;
            return !File.Exists(CompletionFlagFile);
        }

        public void Start()
        {
            if (_running || _steps.Count == 0) return;
            _running = true;
            _index = 0;

            _overlay = new TourOverlay(_ownerForm);
            _callout = new TourCallout();
            _callout.PrevClicked += (s, e) => GoTo(_index - 1);
            _callout.NextClicked += (s, e) =>
            {
                if (_index >= _steps.Count - 1) Stop(completed: true);
                else GoTo(_index + 1);
            };
            _callout.SkipClicked += (s, e) => Stop(completed: false);

            _overlay.Show(_ownerForm);
            _callout.Show(_ownerForm);

            ShowCurrentStep();
        }

        public void Stop(bool completed)
        {
            if (!_running) return;
            _running = false;

            if (_overlay != null) { _overlay.Close(); _overlay.Dispose(); _overlay = null; }
            if (_callout != null) { _callout.Close(); _callout.Dispose(); _callout = null; }

            if (completed && !string.IsNullOrEmpty(CompletionFlagFile))
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(CompletionFlagFile));
                    File.WriteAllText(CompletionFlagFile,
                        "Completed at " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                }
                catch { /* yutuyoruz */ }
            }
        }

        private void GoTo(int newIndex)
        {
            if (newIndex < 0 || newIndex >= _steps.Count) return;
            _index = newIndex;
            ShowCurrentStep();
        }

        private void ShowCurrentStep()
        {
            var step = _steps[_index];

            // Adım hazırlığı (örn. tab değiştir)
            if (step.BeforeShow != null)
            {
                try { step.BeforeShow(); }
                catch { /* hazırlık hatası tur akışını bozmasın */ }
            }
            // Tab değişikliği gibi UI işlemleri sonrası layout güncellenmesi için
            _ownerForm.Refresh();
            Application.DoEvents();

            // Hedef varsa overlay deliği aç
            Rectangle targetScreen = Rectangle.Empty;
            if (step.Target != null && step.Target.IsHandleCreated && step.Target.Visible)
            {
                _overlay.ShowHoleAround(step.Target);
                targetScreen = step.Target.RectangleToScreen(step.Target.ClientRectangle);
            }
            else
            {
                _overlay.ClearHole();
            }

            // Callout içeriği
            _callout.SetContent(
                title: step.Title,
                description: step.Description,
                currentStep: _index + 1,
                totalSteps: _steps.Count,
                canPrev: _index > 0,
                isLastStep: _index == _steps.Count - 1);

            // Callout konumlandır
            var pref = step.Position;
            if (step.Target == null) pref = CalloutPosition.Center;
            _callout.PlaceNear(targetScreen, pref, _ownerForm.Bounds);

            // Z-order: overlay altta, callout üstte
            _overlay.BringToFront();
            _callout.BringToFront();
        }
    }
}
