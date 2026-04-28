using System;
using System.Collections.Generic;
using System.Linq;
using WindowsFormsApp1.Models;

namespace WindowsFormsApp1.Services
{
    /// <summary>
    /// Prototip aşamasında kullanılan in-memory reçete deposu.
    /// ANKA.01.01 / HD6800 (Poliüretan Sertleştirici) örnek reçetesini sağlar.
    /// </summary>
    public class SampleRecipeRepository : IRecipeRepository
    {
        private readonly List<Recipe> _recipes;

        public SampleRecipeRepository()
        {
            _recipes = new List<Recipe>
            {
                CreateAnka0101(),
                CreateAnka0102Sample()  // İkinci örnek (paralel makine senaryosu için)
            };
        }

        public IList<Recipe> Listele()
        {
            return _recipes;
        }

        public Recipe Getir(string id)
        {
            return _recipes.FirstOrDefault(r => r.Id == id);
        }

        // -----------------------------------------------------------------
        // ANKA.01.01 — Poliüretan Sertleştirici HD6800
        // Kullanıcının paylaştığı üretim formundan birebir alınmıştır.
        // -----------------------------------------------------------------
        private Recipe CreateAnka0101()
        {
            return new Recipe
            {
                Id            = "WO-2026-001",
                FormNo        = "ANKA.01.01",
                UrunAdi       = "POLİÜRETAN SERTLEŞTİRİCİ",
                UrunKodu      = "HD6800 (HD0613) (MARES PH.015)",
                UretimTarihi  = new DateTime(2026, 4, 27),
                UretimNo      = "2026-001",
                ToplamKg      = 1700.000m,
                ProsesNotu    = "PROSES: 1 ve 2 NOLU HAMMADDELER KAZANA ALINIR. KARIŞIM ALTINDA 3,4 VERİLİR. " +
                                "20 DK. DİSPERS SONRASI LAB. NUMUNESİ VERİLİR.",
                Hammaddeler   = new List<RawMaterial>
                {
                    new RawMaterial { SiraNo = 1, Yuzde = 20.000m,  Ad = "Urun1", MiktarKg = 340.000m },
                    new RawMaterial { SiraNo = 2, Yuzde = 39.800m,  Ad = "Urun2", MiktarKg = 676.600m },
                    new RawMaterial { SiraNo = 3, Yuzde = 30.000m,  Ad = "Urun3", MiktarKg = 510.000m },
                    new RawMaterial { SiraNo = 4, Yuzde = 10.000m,  Ad = "Urun4", MiktarKg = 170.000m },
                    new RawMaterial { SiraNo = 5, Yuzde = 0.200m,   Ad = "Urun5", MiktarKg = 3.400m   }
                },
                Adimlar       = new List<ProcessStep>
                {
                    new ProcessStep
                    {
                        AdimNo = 1,
                        Tip    = StepType.HammaddeEkleme,
                        Aciklama = "1 ve 2 nolu hammaddeleri kazana alın",
                        HammaddeSiraNolari = new List<int> { 1, 2 }
                    },
                    new ProcessStep
                    {
                        AdimNo = 2,
                        Tip    = StepType.Karistirma,
                        Aciklama = "20 DK. DİSPERS — Karışım altında 3,4",
                        MakinaId = 1,
                        HedefSureSn = 20 * 60,           // 20 dakika
                        HedefHiz = 3.4m
                    },
                    new ProcessStep
                    {
                        AdimNo = 3,
                        Tip    = StepType.LabNumune,
                        Aciklama = "Lab numunesi alın ve onay bekleyin"
                    },
                    new ProcessStep
                    {
                        AdimNo = 4,
                        Tip    = StepType.HammaddeEkleme,
                        Aciklama = "3, 4 ve 5 nolu hammaddeleri ekleyin",
                        HammaddeSiraNolari = new List<int> { 3, 4, 5 }
                    },
                    new ProcessStep
                    {
                        AdimNo = 5,
                        Tip    = StepType.Karistirma,
                        Aciklama = "Final karışım — 10 DK",
                        MakinaId = 1,
                        HedefSureSn = 10 * 60,
                        HedefHiz = 3.0m
                    }
                }
            };
        }

        // -----------------------------------------------------------------
        // İkinci örnek reçete (Makine 2 paralel test için)
        // -----------------------------------------------------------------
        private Recipe CreateAnka0102Sample()
        {
            return new Recipe
            {
                Id           = "WO-2026-002",
                FormNo       = "ANKA.01.02",
                UrunAdi      = "ASTAR BOYA",
                UrunKodu     = "AS400 (TST.001)",
                UretimTarihi = DateTime.Today,
                UretimNo     = "2026-002",
                ToplamKg     = 1000.000m,
                ProsesNotu   = "PROSES: Tüm hammaddeleri sırayla kazana alın, 30 dk dispers.",
                Hammaddeler  = new List<RawMaterial>
                {
                    new RawMaterial { SiraNo = 1, Yuzde = 50.000m, Ad = "Reçine A", MiktarKg = 500.000m },
                    new RawMaterial { SiraNo = 2, Yuzde = 30.000m, Ad = "Pigment",  MiktarKg = 300.000m },
                    new RawMaterial { SiraNo = 3, Yuzde = 20.000m, Ad = "Solvent",  MiktarKg = 200.000m }
                },
                Adimlar      = new List<ProcessStep>
                {
                    new ProcessStep { AdimNo = 1, Tip = StepType.HammaddeEkleme,
                                      Aciklama = "Tüm hammaddeleri kazana al",
                                      HammaddeSiraNolari = new List<int> { 1, 2, 3 } },
                    new ProcessStep { AdimNo = 2, Tip = StepType.Karistirma,
                                      Aciklama = "30 DK. DİSPERS",
                                      MakinaId = 2, HedefSureSn = 30 * 60, HedefHiz = 4.0m },
                    new ProcessStep { AdimNo = 3, Tip = StepType.LabNumune,
                                      Aciklama = "Lab numunesi alın" }
                }
            };
        }
    }
}
