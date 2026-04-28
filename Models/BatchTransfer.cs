using System;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Makine transfer kaydı.
    /// Bir batch arıza, kapasite vb. sebeplerle başka makinaya aktarıldığında oluşur.
    /// Geçmiş takibi ve OEE raporlaması için kullanılır.
    /// </summary>
    public class BatchTransfer
    {
        public int Id { get; set; }
        public string BatchId { get; set; }                      // FK → Batches
        public int EskiMakinaId { get; set; }
        public int YeniMakinaId { get; set; }

        public TransferSebep Sebep { get; set; }
        public string Aciklama { get; set; }                     // Serbest metin açıklama

        public string Operator { get; set; }                     // Transfer yapan operatör
        public DateTime TransferZamani { get; set; }

        // Transfer anındaki adım durumu (izlenebilirlik)
        public int TransferAnindakiAdimNo { get; set; }
        public int KalanSureSn { get; set; }                     // Transfer anında kalan süre

        public BatchTransfer()
        {
            TransferZamani = DateTime.Now;
        }
    }

    public enum TransferSebep
    {
        MakinaAriza,           // Makine arızalandı
        KapasiteYetersiz,      // Makine kapasitesi yetmiyor
        BakimPlani,            // Planlı bakım araya girdi
        OncelikDegisikligi,    // Başka iş emri öncelik aldı
        OperatorKarari,        // Operatör kendi kararıyla
        Diger
    }
}
