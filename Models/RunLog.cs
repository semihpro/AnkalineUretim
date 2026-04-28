using System;
using System.Collections.Generic;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Bir adımın tek bir koşumunun tüm kaydı.
    /// Üretim sonu raporu, OEE hesabı, lot izlenebilirliği için kullanılır.
    /// </summary>
    public class RunLog
    {
        public string IsEmriId { get; set; }
        public string FormNo { get; set; }
        public string UrunKodu { get; set; }

        public int AdimNo { get; set; }
        public string AdimAciklama { get; set; }
        public int MakinaId { get; set; }

        public DateTime BaslamaZamani { get; set; }
        public DateTime? BitisZamani { get; set; }

        public int PlanlananSn { get; set; }                          // Reçetede tanımlı süre
        public int GercekCalismaSn { get; set; }                      // Gerçek motor çalıştığı süre (toplam)
        public int ToplamDurusSn { get; set; }                        // Pause sürelerinin toplamı
        public int ToplamEkSureSn { get; set; }                       // Lab kıvam vs.

        public List<StopRecord> Duruslar { get; set; } = new List<StopRecord>();
        public List<ExtendedTimeRecord> EkSureler { get; set; } = new List<ExtendedTimeRecord>();

        public string Operator { get; set; }
        public RunResult Sonuc { get; set; } = RunResult.DevamEdiyor;
        public string Notlar { get; set; }

        public override string ToString()
        {
            string bitis = BitisZamani.HasValue ? BitisZamani.Value.ToString("HH:mm:ss") : "...";
            return string.Format("[{0}] M{1} Adım {2} ({3}) {4}-{5} | Plan:{6}sn Gerçek:{7}sn Duruş:{8}sn EkSüre:{9}sn",
                IsEmriId, MakinaId, AdimNo, Sonuc,
                BaslamaZamani.ToString("HH:mm:ss"), bitis,
                PlanlananSn, GercekCalismaSn, ToplamDurusSn, ToplamEkSureSn);
        }
    }

    /// <summary>
    /// Bir duruş kaydı (manuel veya güvenlik).
    /// </summary>
    public class StopRecord
    {
        public DateTime Baslangic { get; set; }
        public DateTime? Bitis { get; set; }
        public StopReason Sebep { get; set; }
        public string Aciklama { get; set; }                          // Serbest metin

        public int SureSn
        {
            get { return Bitis.HasValue ? (int)(Bitis.Value - Baslangic).TotalSeconds : 0; }
        }
    }

    public enum StopReason
    {
        Manuel,                // Operatör elle durdurdu
        KapakAcik,             // X-input güvenlik (kapak sensörü)
        AcilStop,              // Acil stop tetiklendi
        MotorTermik,           // Motor aşırı yük
        Ariza,                 // Y-fault
        Diger
    }

    /// <summary>
    /// Ek süre kaydı (örn. Lab "5 dk daha karıştır" dedi).
    /// </summary>
    public class ExtendedTimeRecord
    {
        public DateTime Zaman { get; set; }
        public int EklenenSn { get; set; }
        public string Sebep { get; set; }                              // "Lab: kıvam yetersiz"
    }

    public enum RunResult
    {
        DevamEdiyor,
        BasariylaTamamlandi,
        AriziKapatildi,
        OperatorIptal,
        ManuelTamamlandi       // Makine çalıştı ama bilgisayar izlemedi — operatör açıklama ile bitirdi
    }
}
