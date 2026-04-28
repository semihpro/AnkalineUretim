using System;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Bir hammaddeye ait tek bir lot kaydı.
    /// RawMaterial ile 1→N ilişki: aynı hammaddeden birden fazla lot kullanılabilir.
    /// Örn: Urun1 toplam 340 kg → Lot A24051 (200 kg) + Lot A24052 (140 kg)
    /// </summary>
    public class MaterialLot
    {
        public int Id { get; set; }
        public int RawMaterialId { get; set; }         // FK → RawMaterials tablosu
        public string BatchId { get; set; }            // FK → Batches (hangi batch için yüklendi)
        public string LotNo { get; set; }              // Lot etiketi
        public decimal MiktarKg { get; set; }           // Bu lottan kullanılan miktar
        public string YukleyenOperator { get; set; }    // Yükleyen kişi (opsiyonel)
        public DateTime YuklenmeTarihi { get; set; }    // Yüklenme zamanı

        public MaterialLot()
        {
            YuklenmeTarihi = DateTime.Now;
        }

        public MaterialLot Clone()
        {
            return new MaterialLot
            {
                Id = this.Id,
                RawMaterialId = this.RawMaterialId,
                BatchId = this.BatchId,
                LotNo = this.LotNo,
                MiktarKg = this.MiktarKg,
                YukleyenOperator = this.YukleyenOperator,
                YuklenmeTarihi = this.YuklenmeTarihi
            };
        }
    }
}
