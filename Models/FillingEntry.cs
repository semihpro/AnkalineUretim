using System;

namespace WindowsFormsApp1.Models
{
    /// <summary>
    /// Dolum satırı — Excel'deki DOLUM ÖZETİ tablosuna karşılık gelir.
    /// Bir iş emri (Recipe) birden fazla ambalaj tipinde dolum yapabilir.
    /// Örn: 5x Varil 200L (1000 kg) + 3x Varil 100L (300 kg) + 1x IBC (400 kg) = 1700 kg
    /// </summary>
    public class FillingEntry
    {
        public int Id { get; set; }
        public string RecipeId { get; set; }           // FK → Recipes tablosu
        public string AmbalajTipi { get; set; }        // "Varil 200L", "IBC", "Bidon 25L" vb.
        public int Adet { get; set; }
        public decimal BirimKg { get; set; }           // Ambalaj başına net ağırlık
        public decimal ToplamKg { get; set; }          // Adet * BirimKg
        public DateTime DolumTarihi { get; set; }

        public FillingEntry()
        {
            DolumTarihi = DateTime.Now;
        }

        public FillingEntry Clone()
        {
            return new FillingEntry
            {
                Id = this.Id,
                RecipeId = this.RecipeId,
                AmbalajTipi = this.AmbalajTipi,
                Adet = this.Adet,
                BirimKg = this.BirimKg,
                ToplamKg = this.ToplamKg,
                DolumTarihi = this.DolumTarihi
            };
        }
    }
}
