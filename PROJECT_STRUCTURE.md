# PROJECT_STRUCTURE.md — Dosya ve Sınıf Haritası

> Her dosyanın sorumluluğu, içerdiği sınıflar ve bağımlılıkları.
> Yeni dosya eklendiğinde veya sorumluluk değiştiğinde güncellenmelidir.

## Kök Dosyalar

| Dosya | Açıklama |
|-------|----------|
| `Program.cs` | Giriş noktası. DB init → Kamera init → FrmLogin → AppSettings.Load → FrmUretimWizard başlatır. |
| `ModbusTCP.csproj` | Proje dosyası (.NET 4.7.2). Tüm Compile, Reference ve NuGet tanımları burada. |
| `packages.config` | NuGet paketleri: NModbus4, System.Data.SQLite, AForge (3 paket). |
| `App.config` | Uygulama config (minimal). |
| `CLAUDE.md` | Bu proje için Claude rehber dosyası. |
| `PROJECT_STRUCTURE.md` | Bu dosya — dosya/sınıf haritası. |
| `CHANGELOG.md` | Değişiklik geçmişi. |

## Models/ — Veri Modelleri

| Dosya | Sınıflar | Açıklama |
|-------|----------|----------|
| `Recipe.cs` | `Recipe`, `RawMaterial`, `ProcessStep`, `enum StepType`, `enum StepStatus` | İş emri/reçete şablonu. Hammadde listesi + proses adımları. Clone() desteği. RawMaterial içinde çoklu lot desteği (List\<MaterialLot>). |
| `Batch.cs` | `Batch`, `enum BatchDurum` | Runtime üretim partisi. Recipe'den türer. PartNo/ParentBatchId ile part desteği. UretilenKg takibi. |
| `BatchStep.cs` | `BatchStep` | Runtime adım kaydı. ProcessStep'ten kopyalanır. KalanSureSn her saniye DB'ye persist edilir (elektrik kesintisi koruması). Kaynak: "Recete" / "LabRed" / "Manuel". |
| `RunLog.cs` | `RunLog`, `StopRecord`, `ExtendedTimeRecord`, `enum StopReason`, `enum RunResult` | Bir adımın koşum kaydı. Duruş ve ek süre alt kayıtları. RunResult.ManuelTamamlandi → manuel kapanan adımlar. |
| `Machine.cs` | `Machine`, `enum MachineDurum` | Makine tanımı. ModbusIp/Port/SlaveId, MaksKapasiteKg, Aktif flag. |
| `MaterialLot.cs` | `MaterialLot` | Hammadde lot kaydı. RawMaterialId FK, BatchId, LotNo, MiktarKg, YukleyenOperator. |
| `FillingEntry.cs` | `FillingEntry` | Dolum satırı. AmbalajTipi, Adet, BirimKg, ToplamKg. |
| `LabResult.cs` | `LabResult`, `enum LabSonuc` | Lab numune sonucu. Red → yeni karıştırma+lab adımı eklenir. |
| `BatchTransfer.cs` | `BatchTransfer`, `enum TransferSebep` | Makine transfer geçmişi. EskiMakinaId → YeniMakinaId. |

## Services/ — İş Mantığı ve Altyapı

| Dosya | Sınıf | Açıklama |
|-------|-------|----------|
| `DatabaseManager.cs` | `DatabaseManager` (static) | SQLite bağlantı yönetimi. Initialize() → CREATE TABLE + migration. MigrateAddColumn() idempotent sütun ekleme. |
| `BatchService.cs` | `BatchService` | Batch CRUD ve yaşam döngüsü. Makine CRUD. Adım durum güncelleme, duruş/ek süre kayıt, lab sonuç, makine transferi. DevamBatchOlustur() → Part 2 oluşturma. |
| `SqliteRecipeRepository.cs` | `SqliteRecipeRepository` : `IRecipeRepository` | Reçete CRUD (SQLite). SeedIfEmpty() → örnek reçeteler. |
| `SampleRecipeRepository.cs` | `SampleRecipeRepository` : `IRecipeRepository` | In-memory örnek reçete deposu (artık kullanılmıyor, SQLite geçildi). |
| `IRecipeRepository.cs` | `IRecipeRepository` (interface) | Listele(), Getir(id) soyutlaması. |
| `FileRunLogService.cs` | `FileRunLogService` : `IRunLogService` | Dosya tabanlı log servisi. runlogs_YYYYMMDD.log (batch özeti) + events_YYYYMMDD.log (olay akışı). |
| `IRunLogService.cs` | `IRunLogService` (interface) | Kaydet(RunLog), OlayYaz(), SonOlaylar(n) soyutlaması. |
| `ProcessManager.cs` | `ProcessManager` | **ESKİ** — FrmMain için state machine. FrmUretimWizard kendi timer/PLC yönetimini yapıyor. Referans olarak duruyor. |
| `AppSettings.cs` | `AppSettings` (static) | settings.cfg okuma/yazma. PLC adresleri, bağlantı varsayılanları, LotGirisiZorunlu flag. |
| `OperatorManager.cs` | `OperatorManager` (static) | Aktif operatör bilgisi. Hardcoded operatör listesi: Semih, Caner, Demet. |
| `CameraService.cs` | `CameraService` (static) | AForge.Video.DirectShow ile USB kamera fotoğraf çekimi. NewFrame event, ManualResetEvent ile senkron yakalama. |
| `SpeechHelper.cs` | `SpeechHelper` (static) | System.Speech.Recognition ile ses-metin dönüşümü. MikrofonEkle(TextBox) → TextBox yanına mikrofon butonu. tr-TR dil desteği. |

## Formlar (UI)

| Dosya | Sınıf | Açıklama |
|-------|-------|----------|
| `FrmUretimWizard.cs` | `FrmUretimWizard` : `Form` | **ANA EKRAN (~3000+ satır)**. 4-panel layout. Batch oluşturma, adım yönetimi, karıştırma timer, PLC bağlantı, log/fotoğraf görünümü. İçindeki önemli metotlar: `MakinaSec()`, `AdimSec()`, `BuildKaristirmaDetay()`, `BuildHammaddeDetay()`, `BuildLabDetay()`, `BuildManuelDetay()`, `ManuelTamamlaDiyalog()`, `AdimTamamla()`, `TmrKaristirma_Tick()`, `PlcWriteCoil()`, `BtnUretimTamamla_Click()` (Part sistemi dahil). |
| `FrmLogin.cs` | `FrmLogin` : `Form` | Operatör giriş ekranı. ComboBox ile seçim, fotoğraf çekimi. |
| `FrmHammaddeYukle.cs` | `FrmHammaddeYukle` : `Form`, `FrmLotEkle` (inner) | Hammadde lot yükleme diyaloğu. Çoklu lot desteği. FrmLotEkle: lot no (opsiyonel, auto-generate OTO_*) + miktar girişi. |
| `FrmDolum.cs` | `FrmDolum` : `Form` | Üretim sonu dolum ekranı. Ambalaj tipi/adet/birim kg girişi. |
| `FrmDurusReason.cs` | `FrmDurusReason` : `Form` | Duruş sebebi + açıklama diyaloğu. Ses girişi entegre. |
| `FrmEkSure.cs` | `FrmEkSure` : `Form` | Süre ekle/düşür diyaloğu. Radio buton ile mod seçimi. Constructor: `FrmEkSure(int kalanSn = 0)`. Ses girişi entegre. |
| `FrmSettings.cs` | `FrmSettings` : `Form` | PLC ayarları diyaloğu (coil adresleri vb.). |
| `FrmFullList.cs` | `FrmFullList` : `Form` | Tam ekran reçete listesi. |
| `FrmMain.cs` | `FrmMain` : `Form` | **ESKİ ANA EKRAN** — artık kullanılmıyor. Program.cs FrmUretimWizard'ı başlatıyor. |
| `FrmMain.Designer.cs` | Partial FrmMain | Designer kodu. |
| `FrmMain.Layout.cs` | Partial FrmMain | Layout kodu. |

## Controls/ — Özel Kontroller

| Dosya | Sınıf | Açıklama |
|-------|-------|----------|
| `HammaddeKart.cs` | `HammaddeKart` : `UserControl` | Sağ panelde hammadde kartı. Lot durumu, yükleme yüzdesi gösterir. |
| `AdimKart.cs` | `AdimKart` : `UserControl` | Adım kartı (eski yatay layout için, şimdi dikey panel programatik). |
| `UcOzetPanel.cs` | `UcOzetPanel` : `UserControl` | Üretim özet paneli. |

## Tour/ — Uygulama İçi Tur

| Dosya | Sınıf | Açıklama |
|-------|-------|----------|
| `TourStep.cs` | `TourStep` | Tur adım tanımı. |
| `TourOverlay.cs` | `TourOverlay` : `Form` | Tur karartma overlay'i. |
| `TourCallout.cs` | `TourCallout` : `Form` | Tur açıklama balonu. |
| `TourManager.cs` | `TourManager` | Tur yönetimi. |
| `AppTours.cs` | `AppTours` | Uygulama turları tanımları. |

## Bağımlılık Akışı

```
Program.cs
  ├── DatabaseManager (static — tüm DB erişimi buradan)
  ├── SqliteRecipeRepository → IRecipeRepository
  ├── CameraService (static)
  ├── OperatorManager (static)
  ├── AppSettings (static)
  └── FrmUretimWizard
       ├── BatchService (tüm batch/makine işlemleri)
       ├── IRecipeRepository (reçete okuma)
       ├── IRunLogService → FileRunLogService (log yazma)
       ├── SpeechHelper (static — ses girişi)
       ├── FrmHammaddeYukle → FrmLotEkle
       ├── FrmDolum
       ├── FrmDurusReason
       ├── FrmEkSure
       └── CameraService (fotoğraf çekimi)
```

## csproj'a Dosya Ekleme

Yeni .cs dosyası oluşturulduğunda `ModbusTCP.csproj`'un `<ItemGroup>` bölümüne `<Compile Include="..." />` eklenmelidir. Form dosyaları `<SubType>Form</SubType>` gerektirir.
