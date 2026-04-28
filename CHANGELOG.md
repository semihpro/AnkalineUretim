# CHANGELOG.md — Değişiklik Geçmişi

> Kronolojik sırada yapılan önemli değişiklikler.
> Her oturumda yapılan işler buraya eklenmelidir.

## 2026-04-28 — Oturum 3: Süre/Manuel/Part + Dokümantasyon

### Yeni Özellikler
- **Süre düşürme:** FrmEkSure artık +/− modlu. Kalan süre düşürülebilir. Kalan 0'a düşerse motor otomatik durur.
- **Manuel tamamlama:** Tüm adım tiplerine mor "MANUEL TAMAMLA" butonu eklendi. Açıklama zorunlu, loglarda `ADIM_MANUEL_TAMAM` olarak kaydedilir, adım Kaynak="Manuel" işaretlenir.
- **Part sistemi:** Batch tamamlanırken dolum toplamı hedeften düşükse Part 2 oluşturma teklifi. Batch modeline PartNo, ParentBatchId, UretilenKg eklendi. DB migration otomatik.
- **Lot opsiyonel:** `AppSettings.LotGirisiZorunlu=false` iken lot boş bırakılabilir → otomatik `OTO_yyyyMMdd_HHmmss` lot üretilir.
- **Ses girişi (Speech-to-Text):** SpeechHelper.cs oluşturuldu. FrmLotEkle, FrmDurusReason, FrmEkSure, FrmUretimWizard not/açıklama alanlarına mikrofon butonu entegre edildi.

### Değişen Dosyalar
- `Models/RunLog.cs` — RunResult.ManuelTamamlandi enum değeri eklendi
- `Models/Batch.cs` — UretilenKg, PartNo, ParentBatchId, KalanKg, PartBilgi eklendi
- `Services/BatchService.cs` — DevamBatchOlustur(), UretilenKgGuncelle() eklendi, EkSureEkle() negatif değer desteği
- `Services/DatabaseManager.cs` — MigrateAddColumn() helper, Batches tablosuna 3 yeni sütun migration
- `Services/SpeechHelper.cs` — **YENİ** System.Speech ile ses-metin dönüşümü
- `FrmEkSure.cs` — Süre ekle/düşür radio buton, constructor'a kalanSn parametresi
- `FrmUretimWizard.cs` — ManuelTamamlaDiyalog(), AdimTamamla() açıklama parametresi, Part sistemi entegrasyonu, tüm adımlara manuel tamamla butonu
- `FrmHammaddeYukle.cs` — Lot zorunluluk kontrolü AppSettings'e bağlandı, placeholder text, ses butonu
- `FrmDurusReason.cs` — Ses girişi butonu eklendi
- `ModbusTCP.csproj` — SpeechHelper.cs eklendi
- `CLAUDE.md`, `PROJECT_STRUCTURE.md`, `CHANGELOG.md` — **YENİ** proje dokümantasyonu

---

## 2026-04-27 — Oturum 2: PLC Entegrasyon + UI İyileştirmeleri

### Yeni Özellikler
- **PLC motor kontrol:** WriteSingleCoil ile Y0/Y2 coil'lerine motor ON/OFF komutu. Tüm batch yaşam döngüsüne entegre (başlat, durdur, devam, tamamla, iptal, form kapanma).
- **PLC durum okuma:** PlcMakineDurumGuncelle() — coil'leri okuyup makine durumlarını günceller, sol panelde renk değişimi.
- **Dikey adım listesi:** Yatay strip'ten dikey sol panele (170px) taşındı. Tip kısaltmaları (KAR/BEK/LAB/HMD/ONY), renk kodlu durum çubuğu.
- **Log & Fotoğraf birleşimi:** Fotoğraflar ayrı view yerine log ekranının sağ paneline (300px) entegre edildi. Timestamp eşleşmesi ile fotoğraf önizleme.
- **CameraService AForge rewrite:** avicap32.dll'den AForge.Video.DirectShow'a geçiş (0-byte fotoğraf sorunu).

### Değişen Dosyalar
- `FrmUretimWizard.cs` — PlcWriteCoil(), GetMakinaRunCoil(), PlcMakineDurumGuncelle(), dikey adım paneli, ViewMode.Fotograflar kaldırıldı
- `Services/CameraService.cs` — AForge ile komple yeniden yazıldı
- `packages.config` — AForge paketleri eklendi
- `ModbusTCP.csproj` — AForge referansları eklendi

---

## 2026-04-26 — Oturum 1: Temel Altyapı + Batch Sistemi

### Yeni Özellikler
- **SQLite veritabanı:** DatabaseManager, 13 tablo, otomatik başlatma
- **Batch üretim sistemi:** Recipe → Batch → BatchStep akışı, BatchService ile CRUD
- **FrmUretimWizard:** 4-panel tek ekran üretim yönetimi (FrmMain'in yerini aldı)
- **Çoklu lot desteği:** MaterialLot modeli, FrmHammaddeYukle çoklu lot girişi
- **Makine yönetimi:** Machine modeli, dinamik makine listesi, transfer desteği
- **Lab entegrasyonu:** LabResult, lab onay/red → otomatik ek karıştırma adımı ekleme
- **Dolum ekranı:** FrmDolum, ambalaj tipi bazlı dolum kaydı
- **Operatör giriş:** FrmLogin, OperatorManager
- **Dosya log sistemi:** FileRunLogService, olay akışı + batch özeti

### Oluşturulan Dosyalar
- Tüm `Models/*.cs` dosyaları
- Tüm `Services/*.cs` dosyaları (ProcessManager hariç — eski)
- `FrmUretimWizard.cs`, `FrmLogin.cs`, `FrmHammaddeYukle.cs`, `FrmDolum.cs`
- `FrmDurusReason.cs`, `FrmEkSure.cs`, `FrmSettings.cs`, `FrmFullList.cs`
- `Controls/HammaddeKart.cs`, `Controls/AdimKart.cs`, `Controls/UcOzetPanel.cs`
