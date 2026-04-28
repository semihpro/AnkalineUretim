using System;
using System.Collections.Generic;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Bir batch'e ait çalışma zamanı adım kaydı.
    /// ProcessStep (reçete şablonu) ile BatchStep (runtime) ayrımı:
    ///   - ProcessStep: "20 dk dispers yap" (şablon)
    ///   - BatchStep:   "20 dk dispers — kalan 847 sn, 2 duruş yaşandı, lab ek süre verdi" (gerçek)
    ///
    /// KalanSureSn her değişiklikte DB'ye yazılır → elektrik kesintisi sonrası kaldığı yerden devam.
    /// </summary>
    public class BatchStep
    {
        public int Id { get; set; }                              // DB PK
        public string BatchId { get; set; }                      // FK → Batches
        public int AdimNo { get; set; }                          // Sıra numarası

        // --- Reçeteden kopyalanan bilgiler ---
        public StepType Tip { get; set; }
        public string Aciklama { get; set; }
        public int HedefSureSn { get; set; }                     // Orijinal hedef süre
        public decimal? HedefHiz { get; set; }
        public string HammaddeSiraNolari { get; set; }           // Virgülle ayrılmış: "1,2,3"

        // --- Runtime durum ---
        public StepStatus Durum { get; set; } = StepStatus.Bekliyor;
        public int KalanSureSn { get; set; }                     // Persisted! Her saniye güncellenir
        public int GercekCalismaSn { get; set; }                 // Toplam motor çalışma süresi
        public int ToplamDurusSn { get; set; }                   // Toplam duruş süresi
        public int ToplamEkSureSn { get; set; }                  // Toplam eklenen ek süre

        public DateTime? BaslamaZamani { get; set; }
        public DateTime? BitisZamani { get; set; }

        public bool KismiOnay { get; set; }                      // Hammadde eksik ama operatör onayladı
        public string Kaynak { get; set; } = "Recete";           // "Recete" | "LabRed" | "Manuel"

        public string Operator { get; set; }                     // Bu adımı çalıştıran operatör
        public string Notlar { get; set; }

        // --- Alt kayıtlar (in-memory, ayrı tablo) ---
        public List<StopRecord> Duruslar { get; set; } = new List<StopRecord>();
        public List<ExtendedTimeRecord> EkSureler { get; set; } = new List<ExtendedTimeRecord>();

        /// <summary>
        /// ProcessStep şablonundan BatchStep oluşturur.
        /// </summary>
        public static BatchStep FromProcessStep(ProcessStep ps, string batchId)
        {
            return new BatchStep
            {
                BatchId = batchId,
                AdimNo = ps.AdimNo,
                Tip = ps.Tip,
                Aciklama = ps.Aciklama,
                HedefSureSn = ps.HedefSureSn,
                HedefHiz = ps.HedefHiz,
                HammaddeSiraNolari = ps.HammaddeSiraNolari != null && ps.HammaddeSiraNolari.Count > 0
                    ? string.Join(",", ps.HammaddeSiraNolari)
                    : null,
                KalanSureSn = ps.HedefSureSn,          // Başlangıçta kalan = hedef
                Durum = StepStatus.Bekliyor,
                Kaynak = "Recete"
            };
        }

        /// <summary>
        /// HammaddeSiraNolari string'ini int listesine çevirir.
        /// </summary>
        public List<int> GetHammaddeSiraNoListesi()
        {
            var liste = new List<int>();
            if (string.IsNullOrEmpty(HammaddeSiraNolari)) return liste;

            foreach (var s in HammaddeSiraNolari.Split(','))
            {
                int no;
                if (int.TryParse(s.Trim(), out no))
                    liste.Add(no);
            }
            return liste;
        }

        /// <summary>Süre gerektiren adım mı? (Karıştırma, Bekleme)</summary>
        public bool SureliAdim
        {
            get { return Tip == StepType.Karistirma || Tip == StepType.Bekleme; }
        }

        /// <summary>İlerleme yüzdesi (süreli adımlar için).</summary>
        public int IlerlemeYuzde
        {
            get
            {
                if (!SureliAdim || HedefSureSn <= 0) return 0;
                int gecen = HedefSureSn - KalanSureSn + ToplamEkSureSn;
                int toplamHedef = HedefSureSn + ToplamEkSureSn;
                if (toplamHedef <= 0) return 0;
                int yuzde = (int)((gecen * 100.0) / toplamHedef);
                return Math.Min(100, Math.Max(0, yuzde));
            }
        }
    }
}
