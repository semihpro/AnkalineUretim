using System;
using System.Windows.Forms;

namespace WindowsFormsApp1.Tour
{
    /// <summary>
    /// Tek bir tur adımı.
    /// IntroJS'teki "step" kavramına benzer.
    /// </summary>
    public class TourStep
    {
        /// <summary>Vurgulanacak control. null ise sadece ortada açıklama gösterilir (welcome/end ekranları).</summary>
        public Control Target { get; set; }

        public string Title { get; set; }
        public string Description { get; set; }

        /// <summary>Açıklama balonunu hedefin neresine yerleştir.</summary>
        public CalloutPosition Position { get; set; } = CalloutPosition.Auto;

        /// <summary>
        /// Adım gösterilmeden önce çalışacak hazırlık aksiyonu.
        /// Ör: ilgili tab'a geç, scroll yap, vs.
        /// </summary>
        public Action BeforeShow { get; set; }
    }

    public enum CalloutPosition
    {
        Auto,        // En uygun konumu kendin seç
        Top,
        Bottom,
        Left,
        Right,
        Center       // Ekran ortasında — welcome/end için
    }
}
