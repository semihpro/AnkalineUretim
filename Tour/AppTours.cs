using System.Collections.Generic;

namespace WindowsFormsApp1.Tour
{
    /// <summary>
    /// Uygulamaya özgü tur tanımları. Yeni başlayanlar için temel tur — iki kolon yapısı üzerinde.
    /// </summary>
    public static class AppTours
    {
        public static List<TourStep> BuildFirstTimeTour(FrmMain f)
        {
            return new List<TourStep>
            {
                // 0
                new TourStep
                {
                    Target = null,
                    Position = CalloutPosition.Center,
                    Title = "ModbusTCP — Tanıtım Turu",
                    Description =
                        "Hoş geldin! Bu kısa tur uygulamayı ilk kez kullanan operatörler içindir.\r\n\r\n" +
                        "ÖNEMLİ: Bu uygulama İKİ MAKİNAYI bağımsız yönetebilir.\r\n" +
                        "• Sol kolon = MAKİNE 1 (Mavi tema)\r\n" +
                        "• Sağ kolon = MAKİNE 2 (Turuncu tema)\r\n\r\n" +
                        "Her makinenin kendi iş emri, kendi hammaddeleri, kendi adımları var. " +
                        "Aynı anda iki farklı reçete üretilebilir."
                },
                // 1 — Sekmeler
                new TourStep
                {
                    Target = f.GetTabControl(),
                    Position = CalloutPosition.Bottom,
                    Title = "Üç Sekme",
                    Description =
                        "• Bağlantı & Sensörler — PLC bağlantısı, anlık sensör değerleri\r\n" +
                        "• ÜRETİM — İki makine kontrolü (en çok kullanacağın yer)\r\n" +
                        "• Olay Kayıtları — Geçmiş üretim olayları"
                },
                // 2 — Bağlantı
                new TourStep
                {
                    Target = f.GetGrpConnect(),
                    Position = CalloutPosition.Bottom,
                    Title = "Önce Bağlan",
                    Description = "İlk olarak PLC'ye bağlanırız. IP/Port önceden ayarlı.",
                    BeforeShow = () => f.SwitchToTab(0)
                },
                // 3 — Bağlan butonu
                new TourStep
                {
                    Target = f.GetBtnConnect(),
                    Position = CalloutPosition.Bottom,
                    Title = "Bağlan Butonu",
                    Description = "Tıklayınca sağda yeşil '● Bağlı' yazısı görmelisin.",
                    BeforeShow = () => f.SwitchToTab(0)
                },
                // 4 — Üretim sekmesi
                new TourStep
                {
                    Target = f.GetTabControl(),
                    Position = CalloutPosition.Bottom,
                    Title = "ÜRETİM Sekmesi",
                    Description = "Şimdi 'ÜRETİM' sekmesine geçtik. Ekran ortadan ikiye bölünmüş — solda M1, sağda M2.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 5 — M1 Banner (mavi)
                new TourStep
                {
                    Target = f.GetPnlBannerM1(),
                    Position = CalloutPosition.Bottom,
                    Title = "MAKİNE 1 (Mavi)",
                    Description =
                        "Sol kolon Makine 1'e ait. Banner mavi renkli ve sağ üstünde durum 'pill' gösterir:\r\n\r\n" +
                        "● BEKLİYOR (gri) — boşta\r\n" +
                        "● ÇALIŞIYOR (yeşil) — motor çalışıyor\r\n" +
                        "❚❚ DURDURULDU (turuncu) — pause\r\n" +
                        "✓ SÜRE DOLDU (mavi) — lab onayı bekliyor\r\n" +
                        "+ EK SÜRE (sarı) — ek süre çalışıyor\r\n" +
                        "⚠ ARIZA (kırmızı)\r\n\r\n" +
                        "Çalışan kolonun ARKA PLAN RENGİ DE DEĞİŞİR — uzaktan bile görülür.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 6 — M2 Banner (turuncu)
                new TourStep
                {
                    Target = f.GetPnlBannerM2(),
                    Position = CalloutPosition.Bottom,
                    Title = "MAKİNE 2 (Turuncu)",
                    Description =
                        "Sağ kolon Makine 2'ye ait. Banner turuncu — Makine 1 ile asla karıştırılmaz.\r\n\r\n" +
                        "İki kolon TAM bağımsızdır: M1 başka reçeteyi, M2 başka reçeteyi paralel çalıştırabilir.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 7 — M1 ComboBox + Yükle
                new TourStep
                {
                    Target = f.GetCmbWO1(),
                    Position = CalloutPosition.Bottom,
                    Title = "M1 İş Emri Seç",
                    Description = "Makine 1 için reçete seç. Sağındaki büyük 'YÜKLE' butonu ile yükle.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 8 — M1 Hammaddeler
                new TourStep
                {
                    Target = f.GetGrdMaterials1(),
                    Position = CalloutPosition.Right,
                    Title = "M1 Hammaddeler",
                    Description =
                        "Reçete yüklenince hammaddeler burada görünür. Her satır için:\r\n" +
                        "1) Tart\r\n2) Lot No gir\r\n3) 'Yüklendi' kutucuğunu işaretle\r\n4) Kazana boşalt",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 9 — M1 Adımlar
                new TourStep
                {
                    Target = f.GetGrdSteps1(),
                    Position = CalloutPosition.Right,
                    Title = "M1 Proses Adımları",
                    Description =
                        "Reçetedeki tüm adımlar burada listelenir. Sadece Karistirma tipindekiler makine ile çalıştırılır.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 10 — M1 Kontrol Paneli (büyük sayaç)
                new TourStep
                {
                    Target = f.GetGrpMachine1(),
                    Position = CalloutPosition.Top,
                    Title = "M1 Aktif Adım Paneli",
                    Description =
                        "Burası en çok kullanacağın yer. Çok büyük yazılı sayaç (00:00), kalın progress bar, " +
                        "ve büyük renkli butonlar.\r\n\r\n" +
                        "Sayaç fontu o kadar büyük ki — odanın diğer ucundan bile okunabilir.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 11 — M1 Başlat
                new TourStep
                {
                    Target = f.GetBtnM1Start(),
                    Position = CalloutPosition.Top,
                    Title = "▶ BAŞLAT (Yeşil)",
                    Description = "Bu butona basınca makine çalışır, sayaç geri sayar. Süre 0'a inince otomatik durur.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 12 — M1 Durdur
                new TourStep
                {
                    Target = f.GetBtnM1Pause(),
                    Position = CalloutPosition.Top,
                    Title = "❚❚ DURDUR (Turuncu)",
                    Description = "Geçici durdurma. Sebep gir, '▶ DEVAM' ile sürdür.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 13 — M1 Ek Süre
                new TourStep
                {
                    Target = f.GetBtnM1Extend(),
                    Position = CalloutPosition.Top,
                    Title = "+ EK SÜRE (Sarı)",
                    Description = "Lab kıvam reddinde ek dakika ekler. Otomatik tekrar başlatır.",
                    BeforeShow = () => f.SwitchToTab(1)
                },
                // 14 — M1 Tamamla (son adım)
                new TourStep
                {
                    Target = f.GetBtnM1Complete(),
                    Position = CalloutPosition.Top,
                    Title = "✓ TAMAMLA (Mavi)",
                    Description =
                        "Adımı kapatır, kayıt yazılır. Makine 2 için aynı işlemler sağ kolonda yapılır.\r\n\r\n" +
                        "Tur burada bitti. 🎉 Detaylı bilgi: NASIL_KULLANILIR.md\r\n" +
                        "Sağ üstteki 'Tur' butonuyla tekrar açabilirsin.",
                    BeforeShow = () => f.SwitchToTab(1)
                }
            };
        }
    }
}
