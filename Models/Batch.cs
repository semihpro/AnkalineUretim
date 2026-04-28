using System;
using System.Collections.Generic;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Bir üretim partisi — Recipe (reçete) şablonundan türer.
    /// Bir iş emri (Recipe) birden fazla Batch'e bölünebilir:
    ///   Örn: 1700 kg toplam → Batch-1: 1000 kg (Makina 1) + Batch-2: 700 kg (Makina 2)
    /// Her batch bağımsız olarak ilerler, kendi adımları ve hammadde takibi vardır.
    /// </summary>
    public class Batch
    {
        public string Id { get; set; }                           // "B-2026-001-01"
        public string RecipeId { get; set; }                     // FK → Recipes
        public int MakinaId { get; set; }                        // Hangi makinada üretiliyor
        public decimal HedefKg { get; set; }                     // Bu batch'in hedef miktarı
        public decimal UretilenKg { get; set; }                  // Gerçek üretilen (dolumdan hesaplanır)
        public BatchDurum Durum { get; set; } = BatchDurum.Hazirlaniyor;

        public string Operator { get; set; }                     // Başlatan operatör
        public DateTime OlusturmaTarihi { get; set; }
        public DateTime? BaslamaTarihi { get; set; }
        public DateTime? BitisTarihi { get; set; }

        public int PartNo { get; set; } = 1;                    // Part numarası: 1, 2, 3...
        public string ParentBatchId { get; set; }                // Ana batch'in ID'si (Part 1 = null)

        public string Notlar { get; set; }

        // --- Navigasyon (runtime — DB'den eager-load edilir) ---
        public List<BatchStep> Adimlar { get; set; } = new List<BatchStep>();

        /// <summary>
        /// Recipe'nin hammadde listesinden kopyalanır. Lot takibi MaterialLots.BatchId ile yapılır.
        /// DB'de ayrı bir batch-hammadde tablosu yoktur — Recipe'nin hammaddeleri referans alınır.
        /// </summary>
        public List<RawMaterial> Hammaddeler { get; set; } = new List<RawMaterial>();

        public List<FillingEntry> Dolumlar { get; set; } = new List<FillingEntry>();

        public Batch()
        {
            OlusturmaTarihi = DateTime.Now;
        }

        /// <summary>Aktif adım numarası (ilk tamamlanmamış adım).</summary>
        public int AktifAdimNo
        {
            get
            {
                foreach (var adim in Adimlar)
                {
                    if (adim.Durum != StepStatus.Tamamlandi)
                        return adim.AdimNo;
                }
                return Adimlar.Count > 0 ? Adimlar[Adimlar.Count - 1].AdimNo : 0;
            }
        }

        /// <summary>Kalan üretilmemiş miktar.</summary>
        public decimal KalanKg
        {
            get { return HedefKg - UretilenKg; }
        }

        /// <summary>Part bilgisi gösterimi.</summary>
        public string PartBilgi
        {
            get { return PartNo > 1 ? " (Part " + PartNo + ")" : ""; }
        }

        /// <summary>Tüm adımlar tamamlandı mı?</summary>
        public bool TumAdimlarTamamlandi
        {
            get
            {
                foreach (var adim in Adimlar)
                {
                    if (adim.Durum != StepStatus.Tamamlandi)
                        return false;
                }
                return Adimlar.Count > 0;
            }
        }
    }

    /// <summary>
    /// Batch yaşam döngüsü durumları.
    /// </summary>
    public enum BatchDurum
    {
        Hazirlaniyor,      // Oluşturuldu, henüz başlamadı
        Uretimde,          // Aktif olarak üretiliyor
        Beklemede,         // Lab sonucu, malzeme, arıza vb. bekleniyor
        Tamamlandi,        // Başarıyla tamamlandı
        Iptal              // İptal edildi
    }
}
