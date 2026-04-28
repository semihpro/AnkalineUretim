# CLAUDE.md — ModbusTCP Üretim Yönetim Sistemi

> Bu dosya, Claude'un projeyi hızlıca anlaması için hazırlanmıştır.
> Her oturum başında bu dosya okunmalı, her değişiklik sonunda güncellenmelidir.

## Proje Özeti

Boya/kimya fabrikası için tek ekranlı üretim yönetim uygulaması. PLC (Delta DVP-12SE) ile Modbus TCP üzerinden haberleşir. Reçete bazlı batch üretimi yönetir: hammadde yükleme → karıştırma → lab numune → dolum akışını izler.

## Teknoloji Yığını

- **Framework:** .NET Framework 4.7.2, C#, Windows Forms
- **IDE:** Visual Studio (klasik .csproj formatı)
- **Namespace:** `WindowsFormsApp1` (root), `WindowsFormsApp1.Models`, `WindowsFormsApp1.Services`, `WindowsFormsApp1.Controls`
- **Veritabanı:** SQLite (System.Data.SQLite / Stub.System.Data.SQLite.Core.NetFramework 1.0.119)
- **PLC:** NModbus4 2.1.0 — Modbus TCP (DVP-12SE)
- **Kamera:** AForge.Video.DirectShow 2.2.5 (USB kamera ile fotoğraf çekimi)
- **Ses:** System.Speech (Windows yerleşik konuşma tanıma — tr-TR)
- **Proje dosyası:** `ModbusTCP.csproj`
- **DB dosyası:** `bin/Debug/RunLogs/production.db`
- **Log dosyaları:** `bin/Debug/RunLogs/events_YYYYMMDD.log`, `runlogs_YYYYMMDD.log`
- **Fotoğraflar:** `bin/Debug/RunLogs/Photos/`
- **Ayarlar:** `bin/Debug/RunLogs/settings.cfg`

## Mimari

```
Program.cs
  → DatabaseManager.Initialize()     // SQLite tabloları + migration
  → SqliteRecipeRepository.SeedIfEmpty()
  → CameraService.Baslat()
  → FrmLogin (operatör seçimi)
  → AppSettings.Load()
  → FrmUretimWizard (ANA EKRAN)
```

### Ana Ekran Düzeni (FrmUretimWizard)

```
┌──────────┬──────────┬─────────────────────┬──────────────┐
│ SOL      │ ADIMLAR  │ CENTER (Detay)      │ SAĞ          │
│ Makineler│ (Dikey)  │ Adım işlemleri      │ Hammaddeler  │
│ 200px    │ 170px    │ (flex)              │ 320px        │
├──────────┴──────────┴─────────────────────┴──────────────┤
│ FOOTER — Batch aksiyon butonları                         │
└──────────────────────────────────────────────────────────┘
```

- **Sol panel:** Makine listesi (dinamik, DB'den), durum renkleri, tıklayınca o makinanın aktif batch'ini yükler
- **Adım paneli:** Dikey proses listesi (KAR/BEK/LAB/HMD/ONY kısaltmaları, renk kodlu durum çubuğu)
- **Center panel:** Seçili adımın detayı (karıştırma timer'ı, hammadde yükleme, lab onay/red)
- **Sağ panel:** Hammadde kartları (lot takibi, yükleme durumu)
- **Footer:** İptal, Beklet, Başlat, Transfer, Tamamla butonları

### ViewMode

`private enum ViewMode { Uretim, Baglanti, Loglar }`

- **Uretim:** Normal 4-panel üretim görünümü
- **Baglanti:** PLC bağlantı ayarları + sensör okuma
- **Loglar:** Olay listesi + fotoğraf önizleme (sağ panel 300px)

## Modbus Adres Haritası (DVP-12SE)

| Tip | Adres Aralığı | Modbus Adresi | Kullanım |
|-----|---------------|---------------|----------|
| D (Analog) | D100-D103 | 0x1064-0x1067 (4196-4199) | Analog sensörler |
| X (Dijital Giriş) | X0-X7 | 1024-1031 | Dijital girişler |
| Y (Dijital Çıkış) | Y0-Y3 | 1280-1283 | Motor kontrol |

**Makine Coil Adresleri:**
- Makine 1: Run=1280 (Y0), Fault=1281 (Y1)
- Makine 2: Run=1282 (Y2), Fault=1283 (Y3)

Bu adresler `AppSettings`'ten okunur ve değiştirilebilir.

## Veritabanı Tabloları

| Tablo | Açıklama |
|-------|----------|
| Recipes | İş emri/reçete şablonları |
| RawMaterials | Hammadde satırları (RecipeId FK — batch için BatchId kullanılır) |
| MaterialLots | Lot kayıtları (çoklu lot desteği) |
| ProcessSteps | Reçete adım şablonları |
| FillingEntries | Dolum kayıtları |
| QualityTests | Kalite testleri |
| Machines | Makine tanımları |
| Batches | Üretim partileri (PartNo, ParentBatchId ile part desteği) |
| BatchSteps | Runtime adım kayıtları (KalanSureSn persist!) |
| BatchStopRecords | Duruş kayıtları |
| BatchExtendedTimes | Ek süre/düşürme kayıtları |
| LabResults | Lab numune sonuçları |
| BatchTransfers | Makine transfer geçmişi |

## Önemli Enum'lar

```csharp
StepType: HammaddeEkleme, Karistirma, LabNumune, Bekleme, ManuelOnay
StepStatus: Bekliyor, Calisiyor, Durduruldu, Ariza, EkSure, Tamamlandi
BatchDurum: Hazirlaniyor, Uretimde, Beklemede, Tamamlandi, Iptal
RunResult: DevamEdiyor, BasariylaTamamlandi, AriziKapatildi, OperatorIptal, ManuelTamamlandi
StopReason: Manuel, KapakAcik, AcilStop, MotorTermik, Ariza, Diger
LabSonuc: Bekliyor, Onaylandi, Red, KosulluOnay
TransferSebep: MakinaAriza, KapasiteYetersiz, BakimPlani, OncelikDegisikligi, OperatorKarari, Diger
MachineDurum: Bos, Calisiyor, Beklemede, Ariza, Bakim
```

## Geliştirme Kuralları

1. **Dil:** Tüm UI metinleri, değişken/metod isimleri Türkçe. Sadece framework terimleri İngilizce.
2. **C# sürümü:** .NET Framework 4.7.2 uyumlu — yani C# 7.3 max. `string interpolation $""` kullanılabilir ama `string.Format` tercih ediliyor projede. `?.` (null-conditional) ve `??` kullanılabilir ama projede genelde açık null kontrol tercih edilmiş.
3. **Form oluşturma:** Designer kullanılmıyor — tüm UI programatik olarak oluşturuluyor (code-only).
4. **Timer:** `System.Windows.Forms.Timer` kullanılıyor (UI thread'de).
5. **DB erişimi:** Doğrudan `SQLiteCommand` / `SQLiteDataReader` — ORM yok.
6. **Hata yönetimi:** PLC ve kamera işlemleri try-catch ile sarılır, sessizce geçilir.
7. **Fotoğraflar:** `yyyyMMdd_HHmmss` formatında timestamp ile eşleştirilir.
8. **Renk şeması:** Koyu header (#1E2D3D), yeşil başarı (#2EA043), turuncu uyarı (#E68232), kırmızı hata (#DC3232), mor manuel (#826AA0).

## Ayarlar (AppSettings)

`settings.cfg` dosyasından key=value formatında okunur. Runtime'da `AppSettings.{Property}` ile erişilir.

Önemli ayarlar:
- `LotGirisiZorunlu` (default: false) — true ise lot girmeden hammadde adımı tamamlanamaz
- `M1RunCoil`, `M1FaultCoil`, `M2RunCoil`, `M2FaultCoil` — PLC coil adresleri
- `DefaultIp`, `DefaultPort`, `DefaultRefreshMs` — PLC bağlantı varsayılanları

## Bilinen Kısıtlamalar

- AForge.Video.DirectShow NuGet paketleri eklenmiş ama referans çözümlemesi sorunlu olabilir — `Update-Package AForge.Video -Reinstall` gerekebilir.
- CameraService 0-byte fotoğraf üretebiliyor (avicap32'den AForge'a geçiş yapıldı, test bekleniyor).
- ProcessManager sınıfı eski FrmMain yapısından kalma — FrmUretimWizard kendi timer/PLC yönetimini yapıyor.
- FrmMain ve FrmMain.Layout.cs dosyaları hâlâ projede var ama aktif kullanılmıyor (Program.cs doğrudan FrmUretimWizard başlatıyor).

## Dosya Yapısı Özeti

Detaylı dosya haritası için bkz: `PROJECT_STRUCTURE.md`
Değişiklik geçmişi için bkz: `CHANGELOG.md`
