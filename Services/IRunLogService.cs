using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Çalışma kayıtlarını saklayan servis.
    /// Prototip: dosya tabanlı (FileRunLogService).
    /// İleride: SQL/SQLite tabanlı bir implementasyon eklenebilir.
    /// </summary>
    public interface IRunLogService
    {
        /// <summary>Yeni bir RunLog kaydını saklar (append).</summary>
        void Kaydet(RunLog log);

        /// <summary>Genel bir olay/aksiyon log satırı yazar (UI olay tablosu için).</summary>
        void OlayYaz(string isEmriId, int? makinaId, string tip, string aciklama);

        /// <summary>Aktif log dosyasının yolunu döner.</summary>
        string AktifDosyaYolu { get; }

        /// <summary>Olay listesinden son N kaydı döner (UI tablosu için).</summary>
        string[] SonOlaylar(int n);
    }
}
