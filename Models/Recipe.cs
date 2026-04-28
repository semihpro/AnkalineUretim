using System;
using System.Collections.Generic;
using System.Linq;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Bir iş emri / üretim reçetesi.
    /// Form ANKA.01.01 örneğinde olduğu gibi: ürün bilgisi + hammadde listesi + proses adımları.
    /// </summary>
    public class Recipe
    {
        public string Id { get; set; }                       // Örn: "WO-2026-001"
        public string FormNo { get; set; }                   // Örn: "ANKA.01.01"
        public string UrunAdi { get; set; }                  // Örn: "POLİÜRETAN SERTLEŞTİRİCİ"
        public string UrunKodu { get; set; }                 // Örn: "HD6800 (HD0613) (MARES PH.015)"
        public DateTime UretimTarihi { get; set; }
        public string UretimNo { get; set; }                 // Üretim ID/parti no
        public decimal ToplamKg { get; set; }                // Hesaplanan veya girilen toplam

        public List<RawMaterial> Hammaddeler { get; set; } = new List<RawMaterial>();
        public List<ProcessStep> Adimlar { get; set; } = new List<ProcessStep>();

        public string ProsesNotu { get; set; }               // "PROSES: 1 ve 2 NOLU HAMMADDELER..."
        public string Notlar { get; set; }

        /// <summary>
        /// Reçeteyi derinlemesine kopyalar. Aynı reçeteyi iki makineye yüklerken
        /// kullanılır — her makinenin kendi adım durumları olsun diye.
        /// </summary>
        public Recipe Clone()
        {
            return new Recipe
            {
                Id = this.Id,
                FormNo = this.FormNo,
                UrunAdi = this.UrunAdi,
                UrunKodu = this.UrunKodu,
                UretimTarihi = this.UretimTarihi,
                UretimNo = this.UretimNo,
                ToplamKg = this.ToplamKg,
                ProsesNotu = this.ProsesNotu,
                Notlar = this.Notlar,
                Hammaddeler = this.Hammaddeler.Select(h => h.Clone()).ToList(),
                Adimlar = this.Adimlar.Select(a => a.Clone()).ToList()
            };
        }
    }

    /// <summary>
    /// Hammadde satırı.
    /// </summary>
    public class RawMaterial
    {
        public int Id { get; set; }                          // DB primary key
        public int SiraNo { get; set; }
        public decimal Yuzde { get; set; }                   // %
        public string Ad { get; set; }                       // "Urun1", "Urun2", ...
        public decimal MiktarKg { get; set; }                // Hedef miktar (toplam)
        public decimal Ilave { get; set; }                   // İlave miktarı (varsa)

        // --- Çoklu Lot Desteği ---
        /// <summary>
        /// Bu hammaddeye ait lot kayıtları. Bir hammadde birden fazla lottan gelebilir.
        /// </summary>
        public List<MaterialLot> Lotlar { get; set; } = new List<MaterialLot>();

        /// <summary>Geriye uyumluluk: ilk lotun numarası veya boş.</summary>
        public string LotNo
        {
            get { return Lotlar.Count > 0 ? Lotlar[0].LotNo : null; }
        }

        /// <summary>Tüm lotların toplam yüklenen miktarı.</summary>
        public decimal YuklenenToplamKg
        {
            get
            {
                decimal toplam = 0;
                foreach (var lot in Lotlar) toplam += lot.MiktarKg;
                return toplam;
            }
        }

        /// <summary>Kalan yüklenecek miktar.</summary>
        public decimal KalanKg
        {
            get { return MiktarKg - YuklenenToplamKg; }
        }

        /// <summary>Tüm hedef miktar yüklendi mi?</summary>
        public bool Yuklendi
        {
            get { return YuklenenToplamKg >= MiktarKg; }
        }

        public RawMaterial Clone()
        {
            var clone = new RawMaterial
            {
                Id = this.Id,
                SiraNo = this.SiraNo,
                Yuzde = this.Yuzde,
                Ad = this.Ad,
                MiktarKg = this.MiktarKg,
                Ilave = this.Ilave,
                Lotlar = new List<MaterialLot>()
            };
            foreach (var lot in this.Lotlar)
                clone.Lotlar.Add(lot.Clone());
            return clone;
        }
    }

    /// <summary>
    /// Bir proses adımı (ör. "20 dk dispers", "Hammadde ekle", "Lab numune al").
    /// </summary>
    public class ProcessStep
    {
        public int AdimNo { get; set; }
        public StepType Tip { get; set; }
        public string Aciklama { get; set; }                 // "20 DK. DİSPERS"

        // Mixing/Karıştırma adımları için:
        public int? MakinaId { get; set; }                   // 1 veya 2 (null = makine bağımsız)
        public int HedefSureSn { get; set; }                 // saniye cinsinden hedef süre
        public decimal? HedefHiz { get; set; }               // 3.4 → karıştırıcı hız (opsiyonel)

        // Hammadde ekleme adımları için:
        public List<int> HammaddeSiraNolari { get; set; } = new List<int>();

        public StepStatus Durum { get; set; } = StepStatus.Bekliyor;

        // Yardımcı: dakika olarak hedef süre
        public double HedefSureDk
        {
            get { return HedefSureSn / 60.0; }
            set { HedefSureSn = (int)Math.Round(value * 60); }
        }

        public ProcessStep Clone()
        {
            return new ProcessStep
            {
                AdimNo = this.AdimNo,
                Tip = this.Tip,
                Aciklama = this.Aciklama,
                MakinaId = this.MakinaId,
                HedefSureSn = this.HedefSureSn,
                HedefHiz = this.HedefHiz,
                HammaddeSiraNolari = new List<int>(this.HammaddeSiraNolari),
                Durum = StepStatus.Bekliyor   // Klon yeni başlangıç durumunda
            };
        }
    }

    public enum StepType
    {
        HammaddeEkleme,    // Operatör elle hammaddeyi kazana koyar
        Karistirma,        // Makine N süresince çalışır
        LabNumune,         // Lab numunesi al + onay bekle
        Bekleme,           // Sabit bekleme süresi
        ManuelOnay         // Operatör onayı
    }

    public enum StepStatus
    {
        Bekliyor,
        Calisiyor,
        Durduruldu,        // Manuel veya güvenlik duruşu (geri sayım PAUSE)
        Ariza,             // Y_fault tetiklendi
        EkSure,            // Lab kıvam kontrolü için ek süre veriliyor
        Tamamlandi
    }
}
