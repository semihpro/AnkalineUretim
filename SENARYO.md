# Üretim Senaryosu — Boya Fabrikası Karışım Makinaları

Bu doküman ModbusTCP uygulamasının bir **boya fabrikası** üretim hattında karışım/dispers makinalarını yönetmek için nasıl genişletileceğini ve bir tipik üretim turunda kullanıcı–uygulama–PLC etkileşiminin nasıl olacağını anlatır. Örnek olarak `ANKA.01.01` numaralı **POLİÜRETAN SERTLEŞTİRİCİ (HD6800)** üretim formu kullanılmıştır.

---

## 1. Aktörler ve Roller

| Aktör | Sorumluluk |
|---|---|
| **Operatör** | İş emrini seçer, makinayı başlatır, manuel müdahaleleri (duruş, ek süre, lab numune) kayıt altına alır |
| **Vardiya Amiri** | Yeni iş emri oluşturur, üretim sonu raporu onaylar |
| **Lab** | 20 dk sonrası numune alır, "uygun / ek süre gerekli" kararını verir |
| **Uygulama (PC)** | İş emirlerini, prosesleri, süreleri yönetir; PLC ile Modbus TCP üzerinden iletişim kurar |
| **PLC (DVP-12SE)** | Karıştırıcı motorlarını (Y0/Y2) sürer; X0–X7 ile geri bildirim (acil stop, kapak, motor termik vs.) verir |

---

## 2. Veri Modeli (Önerilen)

### 2.1 İş Emri (Work Order)

```
WorkOrder
 ├─ Id            : 2026-001
 ├─ FormNo        : ANKA.01.01
 ├─ UrunAdi       : POLİÜRETAN SERTLEŞTİRİCİ
 ├─ UrunKodu      : HD6800 (HD0613) (MARES PH.015)
 ├─ UretimTarihi  : 2026-04-27
 ├─ ToplamKg      : 1700.000
 ├─ HammaddeListesi[]
 │     ├─ {SiraNo:1, Ad:"Urun1", LotNo:"...", Miktar:340.000, Yuzde:20.000}
 │     ├─ {SiraNo:2, Ad:"Urun2", LotNo:"...", Miktar:676.600, Yuzde:39.800}
 │     ├─ {SiraNo:3, Ad:"Urun3", LotNo:"...", Miktar:510.000, Yuzde:30.000}
 │     ├─ {SiraNo:4, Ad:"Urun4", LotNo:"...", Miktar:170.000, Yuzde:10.000}
 │     └─ {SiraNo:5, Ad:"Urun5", LotNo:"...", Miktar:3.400,   Yuzde:0.200}
 └─ ProsesAdimlari[]
       ├─ Adim 1: "1 ve 2 nolu hammaddeleri kazana al"
       ├─ Adim 2: "Karıştırıcıyı 3,4 hızda 20 dakika çalıştır (DİSPERS)"
       ├─ Adim 3: "Lab numunesi al"
       └─ Adim 4: "(Lab onayına göre) ek süre veya 3-4-5 nolu hammaddeleri ekle"
```

### 2.2 Proses Adımı (Process Step)

```
ProcessStep
 ├─ AdimNo        : 2
 ├─ Tip           : MIXING | MANUEL_EKLEME | LAB_NUMUNE | BEKLEME
 ├─ MakinaId      : 1                       (1 veya 2)
 ├─ HedefSure_dk  : 20
 ├─ HedefHiz      : 3.4                     (DVP-04AD-S2 üzerinden analog setpoint)
 ├─ Aciklama      : "20 DK. DİSPERS"
 └─ Durum         : BEKLIYOR | CALISIYOR | DURDURULDU | TAMAMLANDI | EK_SURE
```

### 2.3 Çalışma Kaydı (Run Log)

Her başlat/durdur olayı kaydedilir — bu sayede ileride üretim raporu üretilebilir.

```
RunLog
 ├─ WorkOrderId   : 2026-001
 ├─ AdimNo        : 2
 ├─ MakinaId      : 1
 ├─ BaslamaZamani : 2026-04-27 09:14:00
 ├─ BitisZamani   : 2026-04-27 09:34:00
 ├─ PlanlananDk   : 20
 ├─ GercekDk      : 20.0
 ├─ DurusKayitlari[]
 │     └─ {Baslangic:09:21:30, Bitis:09:23:10, Sebep:"Operatör manuel durdu - kapak açıldı"}
 ├─ EkSureKayitlari[]
 │     └─ {Sure_dk:5, Sebep:"Lab: kıvam yetersiz"}
 └─ Operator       : "Mehmet Y."
```

---

## 3. Tipik Üretim Turu — Adım Adım Senaryo

Aşağıda **POLİÜRETAN SERTLEŞTİRİCİ HD6800** üretiminin uygulamadaki tipik akışı verilmiştir.

### Adım 0 — Bağlantı

```
Operatör → "Bağlan" → Uygulama TcpClient.Connect(192.168.1.5, 502)
                    → ModbusIpMaster oluşturulur
                    → Durum: "Bağlı" (yeşil)
```

### Adım 1 — İş Emri Seçimi

```
Operatör → "İş Emri Seç" butonu
         → Açılan listeden ANKA.01.01 / HD6800 / 27.09.2023 reçetesi seçilir
         → Uygulama reçete bilgilerini ve proses adımlarını ekrana getirir:
              - Hammadde tablosu (5 satır)
              - Proses adımları (4 adım)
              - Toplam: 1700 kg
```

### Adım 2 — Hammadde Yükleme (Manuel)

```
Operatör  : 1 ve 2 nolu hammaddeleri (Urun1=340 kg, Urun2=676.6 kg) tartar
          : Lot no'ları uygulamaya girer (her satır için)
          : Kazana boşaltır
Uygulama : Hammadde durumunu "Yüklendi ✓" olarak işaretler
```

### Adım 3 — Makine Seçimi ve Karıştırma Başlatma

```
Operatör → Adım 2'yi (MIXING) seçer
         → "Makine 1" seçilir
         → "Başlat" butonu

Uygulama → PLC'ye yaz: WriteSingleCoil(Y0=1280, true)   ; Makine 1 ON
         → Geri sayım başlatılır: 20:00 → 19:59 → 19:58 ...
         → RunLog.BaslamaZamani = şu an
         → Ekran: "Makine 1 ÇALIŞIYOR — Kalan: 19:58"

PLC      → Karıştırıcı motoru çalışır
         → DVP-04AD-S2 üzerinden anlık devir/akım/sıcaklık değerleri D100-D103'te
```

### Adım 4 — Periyodik İzleme (Timer Tick)

Her 500 ms'de bir uygulama:

| Okuma | Yapılan İş |
|---|---|
| `ReadHoldingRegisters(0x1064, 4)` | 4 kanal analog (devir, akım, sıcaklık, vs.) ekrana |
| `ReadInputs(1024, 8)` | X0–X7 → Acil stop, kapak sensörü, motor termik vs. kontrol |
| `ReadCoils(1280, 4)` | Y0/Y2 → Makinanın gerçekten çalıştığını PLC'den teyit |

Uygulama bu sırada geri sayım sayacını da azaltır ve süre bitince otomatik durdurma yapar.

### Adım 5 — Otomatik Durdurma (20 dk dolduğunda)

```
Geri sayım = 0 → Uygulama:
                 → WriteSingleCoil(Y0=1280, false)   ; Makine 1 OFF
                 → RunLog.BitisZamani = şu an
                 → Adım durumu: TAMAMLANDI
                 → Sesli/görsel uyarı: "20 dk doldu. Lab numunesi alın."
```

---

## 4. Alternatif Senaryolar

### 4.1 Manuel Duruş — Kapak Açıldı / Acil Stop

```
T = 09:21:30 (üretimin 7. dakikası)
PLC      → X4 (kapak sensörü) HIGH oldu
Uygulama → ReadInputs okuduğunda inputs[4] == true
         → Otomatik: WriteSingleCoil(Y0, false)  ; güvenlik için motoru kapat
         → Geri sayım PAUSE moduna alınır
         → Ekran: "DURDU — KAPAK AÇIK!" (kırmızı)
         → RunLog.DurusKayitlari'na yeni satır ekle:
              {Baslangic:09:21:30, Sebep:"Kapak sensörü tetiklendi"}

Operatör kapağı kapatır → X4 LOW
Uygulama → "Devam Et" butonunu aktif eder
Operatör → "Devam Et"
Uygulama → DurusKayitlari[son].Bitis = şu an
         → WriteSingleCoil(Y0, true)  ; motoru tekrar başlat
         → Geri sayım kaldığı yerden devam eder (kalan 12:30)
```

### 4.2 Operatörün Manuel Duruşu

```
Operatör → "Manuel Durdur" butonu
         → Açılan diyalogda sebep seçer:
              [ ] Hammadde ekleme molası
              [ ] Numune kontrolü
              [ ] Mekanik problem
              [ ] Diğer: ___________

Uygulama → WriteSingleCoil(Y0, false)
         → DurusKayitlari'na sebep ile birlikte ekler
         → Geri sayım pause
```

### 4.3 Lab Onaylamadı — Ek Süre

```
T = 09:34:00 (otomatik durdurma)
Operatör → Numune alır, laboratuvara götürür
Lab      → "Kıvam yetersiz, 5 dk daha karıştır"
Operatör → "Ek Süre" butonu
         → Diyalog: "Kaç dk?" → 5
         → Sebep: "Lab kıvam reddi"
Uygulama → EkSureKayitlari'na yeni satır:
              {Sure_dk:5, Sebep:"Lab: kıvam yetersiz"}
         → Geri sayım = 5:00 ile yeniden başlatılır
         → WriteSingleCoil(Y0, true)
```

### 4.4 Hız (RPM/Setpoint) Değiştirme

Form üzerinde "3,4" yazıyor — bu büyük olasılıkla devir kademesi/setpoint. Eğer PLC tarafında setpoint için bir D register kullanılıyorsa (örn. D200 → 0x10C8):

```
Operatör → Hız alanına 3.4 yazar → "Uygula"
Uygulama → WriteSingleRegister(0x10C8, (ushort)(3.4 * 10))   ; ölçek 0.1
         → PLC bu değere göre frekans inverterini sürer
```

> Bu özellik mevcut kodda yok — eklenecekse `Master.WriteSingleRegister(SLAVE_ID, address, value)` kullanılır.

### 4.5 Makine Arızası (Y1 / Y3 Fault)

```
PLC ladder'ı Y1'i HIGH yaptı (motor termik vs.)
Uygulama → ReadCoils → outputs[1] == true
         → UpdateMachineStatus → "ARIZA" (kırmızı)
         → WriteSingleCoil(Y0, false)  ; güvenlik için
         → Geri sayım pause
         → Sesli alarm + ekranda detay
         → Operatör arızayı çözmeden başlatma butonu pasif kalır
```

### 4.6 Çift Makine Paralel Çalışma

İki farklı reçete aynı anda iki makinada çalışabilir:

```
Makine 1 → İş Emri 2026-001 (HD6800)         — adım 2 / 20 dk
Makine 2 → İş Emri 2026-002 (Astar AS400)    — adım 3 / 35 dk

Uygulama her iki makinanın geri sayımını paralel yürütür ve
her birinin RunLog'unu ayrı tutar.
```

---

## 5. Önerilen Yeni UI Bileşenleri

Mevcut formdaki gruplara ek olarak:

### 5.1 Üst Bar — İş Emri

| Eleman | Tip | İşlev |
|---|---|---|
| `CmbIsEmri` | ComboBox | Açık iş emirlerini listeler |
| `BtnYeniIsEmri` | Button | Yeni iş emri formu açar |
| `LblUrunAdi` | Label | Seçilen iş emrinin ürün adını gösterir |
| `LblToplamKg` | Label | Toplam kg gösterir |

### 5.2 Reçete & Hammadde Tablosu

`DataGridView` ile 5 satırlı tablo:
| S.No | Hammadde | Lot No | Miktar (kg) | İlaveler | Yüklendi |
|---|---|---|---|---|---|
| 1 | Urun1 | (girilebilir) | 340.000 | | ☐ |
| 2 | Urun2 | | 676.600 | | ☐ |
| ... | | | | | |

### 5.3 Proses Adımları Listesi

`ListView` veya `FlowLayoutPanel` — her adım için bir kart:

```
┌──────────────────────────────────────────┐
│ Adım 2 — DİSPERS                  [▶]   │
│ Süre: 20 dk    Hız: 3,4   Makine: 1    │
│ Durum: BEKLIYOR                          │
└──────────────────────────────────────────┘
```

### 5.4 Aktif Adım Paneli — Geri Sayım

```
┌──────────────────────────────────────────┐
│  MAKİNE 1 — ADIM 2: DİSPERS              │
│                                          │
│           18:42                          │
│       ████████████░░░░░░  62%            │
│                                          │
│  [▮▮ DURDUR]  [+ EK SÜRE]  [✓ TAMAMLA]  │
└──────────────────────────────────────────┘
```

### 5.5 Duruş & Olay Geçmişi

`DataGridView` — gerçek zamanlı log:

| Saat | Tip | Açıklama |
|---|---|---|
| 09:14:00 | BAŞLAT | Makine 1 — Adım 2 |
| 09:21:30 | DURUŞ | Kapak açıldı (X4) |
| 09:23:10 | DEVAM | Operatör onayladı |
| 09:34:00 | TAMAMLA | 20 dk doldu |
| 09:36:00 | EK SÜRE | +5 dk (Lab kıvam) |

---

## 6. Modbus Adresleme Önerileri (Genişleme)

Mevcut adresler (Y0/Y2 makine start) kalmaya devam edebilir. Yeni eklenecekler:

| Sinyal | Tip | Adres | Açıklama |
|---|---|---|---|
| Karıştırıcı 1 RPM setpoint | D Register | `D200` (0x10C8) | Hız ayarı (0.1 ölçekli) |
| Karıştırıcı 1 anlık RPM | D Register | `D210` (0x10D2) | Geri besleme |
| Karıştırıcı 1 motor akımı | D Register | `D211` (0x10D3) | Aşırı yük tespiti |
| Kazan sıcaklığı | D Register | `D212` (0x10D4) | Termal izleme |
| Acil stop | X | `X10` (1034 / 0x040A) | Yangın/acil durum |
| Kapak sensörü Mak.1 | X | `X4` (1028 / 0x0404) | Güvenlik kilidi |
| Kapak sensörü Mak.2 | X | `X5` (1029 / 0x0405) | |
| Motor termik Mak.1 | X | `X6` (1030 / 0x0406) | Aşırı yük |
| Motor termik Mak.2 | X | `X7` (1031 / 0x0407) | |

---

## 7. Veri Saklama (Önerilen)

Üretim sonunda kayıtlar bir veritabanına yazılmalı (SQLite veya SQL Server LocalDB yeterli):

```
Tablolar:
 ├─ WorkOrders
 ├─ ProcessSteps
 ├─ RunLogs
 ├─ StopRecords
 ├─ ExtendedTimeRecords
 └─ MaterialLoads (lot no takibi için)
```

Bu sayede:
- **İzlenebilirlik**: Hangi lot ile hangi üretim yapılmış?
- **OEE**: Planlanan vs. gerçek süre kıyaslaması
- **Lab uyumluluğu**: Hangi reçetede kaç kez ek süre verilmiş?
- **Vardiya raporu**: Günlük/haftalık üretim raporu otomatik

---

## 8. Akış Şeması — Tek Adımın Yaşam Döngüsü

```
                ┌──────────┐
                │ BEKLIYOR │
                └────┬─────┘
                     │ "Başlat" tıkla
                     v
                ┌──────────┐    Y_run = ON
                │ CALISIYOR│ ───────────────► PLC motoru sürer
                └────┬─────┘
        ┌────────────┼─────────────┬──────────────┐
        │            │             │              │
   "Manuel        Kapak          Süre          "Acil
    Durdur"      açıldı /       doldu          Stop"
        │       Termik           │              │
        v       attı             v              v
 ┌─────────────────┐     ┌──────────────┐  ┌──────────┐
 │ DURDURULDU      │     │ TAMAMLANDI   │  │  ARIZA   │
 │ (geri sayım     │     │              │  │          │
 │  pause)         │     └──────┬───────┘  └──────────┘
 └────┬────────────┘            │
      │ "Devam Et"               │ Lab onayı?
      │                  ┌───────┴────────┐
      v                  │                │
 [CALISIYOR'a dön]     UYGUN          KIVAM YOK
                         │                │
                         v                v
                   [Sonraki Adım]    [EK_SURE]
                                          │
                                          v
                                  [CALISIYOR'a dön]
```

---

## 9. Geliştirme Öncelik Sırası (Yol Haritası)

1. **Faz 1 — Mevcut iyileştirmeler** ✓ (zaten yapılmış: bağlantı, makine start/stop, X/Y/D okuma)
2. **Faz 2 — İş Emri & Reçete**
   - JSON/SQLite ile reçete saklama
   - İş emri seçim ekranı
   - Hammadde tablosu + lot no girişi
3. **Faz 3 — Proses Yönetimi**
   - Adım listesi + geri sayım sayacı
   - Otomatik durdurma (süre bitince Y_OFF)
   - Manuel durdurma + sebep diyaloğu
   - Ek süre tanımlama
4. **Faz 4 — Güvenlik & Geri Bildirim**
   - X kanallarıyla acil stop / kapak / termik dinleme
   - Otomatik güvenlik kapatma
5. **Faz 5 — Raporlama**
   - RunLog → veritabanı
   - Vardiya raporu (Excel çıktı)
   - OEE dashboard

---

## 10. Özet

ANKA.01.01 formundaki **20 dk dispers** prosesi, bu uygulamada:

```csharp
// Adım başlat
StartProcessStep(workOrderId: "2026-001", stepNo: 2, machineId: 1);
// Bu fonksiyon:
//   1. WriteSingleCoil(Y0, true)  → motor başlar
//   2. Timer 20 dk geri sayım
//   3. Süre bitince WriteSingleCoil(Y0, false) → motor durur
//   4. RunLog kaydı oluşturulur
//   5. Operatöre "lab numunesi al" uyarısı çıkar
```

şeklinde tek bir tıklama ile yönetilir. Manuel duruş, ek süre ve arıza senaryoları aynı state machine içinde ele alınır ve hepsi RunLog tablosuna kaydedilir — böylece her batch tam izlenebilir olur.
