using System;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Lab numune sonucu.
    /// Bir BatchStep (LabNumune tipli) birden fazla sonuç alabilir:
    ///   İlk numune → Red → Ek karıştırma → İkinci numune → Onay
    /// Red durumunda yeni BatchStep eklenir (Kaynak = "LabRed").
    /// </summary>
    public class LabResult
    {
        public int Id { get; set; }
        public int BatchStepId { get; set; }                     // FK → BatchSteps (LabNumune adımı)
        public string BatchId { get; set; }                      // FK → Batches (kolay sorgu için)
        public int NumuneNo { get; set; }                        // 1, 2, 3... (kaçıncı numune)

        public LabSonuc Sonuc { get; set; } = LabSonuc.Bekliyor;
        public string TestAdi { get; set; }                      // "Kıvam", "Viskozite", "pH" vb.
        public string StandartDeger { get; set; }                // Beklenen aralık
        public string OlculenDeger { get; set; }                 // Gerçek ölçüm
        public string Birim { get; set; }                        // "cP", "pH", vs.

        public string Notlar { get; set; }
        public string Operator { get; set; }                     // Numuneyi alan/değerlendiren
        public DateTime NumuneZamani { get; set; }               // Numune alma zamanı
        public DateTime? SonucZamani { get; set; }               // Sonuç gelme zamanı

        public LabResult()
        {
            NumuneZamani = DateTime.Now;
        }
    }

    public enum LabSonuc
    {
        Bekliyor,          // Numune alındı, sonuç bekleniyor
        Onaylandi,         // Uygun — üretime devam
        Red,               // Uygunsuz — ek işlem gerekebilir
        KosulluOnay        // Koşullu kabul (not düşülmeli)
    }
}
