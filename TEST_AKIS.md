# Test Akışı — Prototip Üretim Senaryosu

Bu doküman uygulamayı PLC bağlı veya bağlı olmadan test ederken izleyeceğin tipik adımları gösterir. ANKA.01.01 / HD6800 örnek reçetesi üzerinden gidiyoruz.

## 1. İlk Çalıştırma

1. `bin/Debug/ModbusTCP.exe` çalıştırılır.
2. Uygulama 3 sekme ile açılır: **Bağlantı & Sensörler / Üretim / Olay Kayıtları**.
3. `bin/Debug/RunLogs/` klasörü ilk olay kaydı yazıldığında otomatik oluşur.

## 2. PLC Bağlantısı

1. **Bağlantı & Sensörler** sekmesine git.
2. IP/Port (varsayılan `192.168.1.5` / `502`) gir → **Bağlan**.
3. Durum etiketi yeşil "Bağlı" olur.
4. **Okumayı Başlat** → 4 analog kanal ve X0–X7 dijital girişler canlı izlenir.

## 3. İş Emri Yükleme

1. **Üretim** sekmesine geç.
2. Üst kısımda iş emri ComboBox'tan `WO-2026-001 — POLİÜRETAN SERTLEŞTİRİCİ ...` seç.
3. **Yükle** butonuna bas.
4. Hammaddeler tablosunda 5 satır görünür (Urun1–Urun5, toplam 1700 kg).
5. Adımlar tablosunda 5 proses adımı görünür (HammaddeEkleme → Karistirma 20dk → LabNumune → HammaddeEkleme → Karistirma 10dk).

## 4. Karıştırma Adımının Çalıştırılması (Adım 2 — 20 dk dispers)

> **Not:** Hammadde ekleme adımları (Adım 1 ve 4) elle yapılır; Lab numune adımı (Adım 3) elle "Tamamla" butonu ile geçilir. Sadece Karistirma tipindeki adımlar makina ile çalıştırılır.

1. Makine 1 panelinde **▶ Başlat** butonuna bas.
2. Uygulama:
   - Y0 coil'ine `true` yazar (PLC motoru başlatır)
   - 20:00 geri sayım başlar
   - Durum: **ÇALIŞIYOR** (yeşil)
   - Olay log: `BASLAT | M1 | Adım 2: 20 DK. DİSPERS (1200 sn)`

## 5. Manuel Duruş Senaryosu

1. Geri sayım çalışırken **❚❚ Durdur** butonuna bas.
2. Açılan diyalogda:
   - Sebep: `KapakAcik` / `Manuel` / `MotorTermik` vb.
   - Açıklama: serbest metin
3. Tamam → Y0 OFF, geri sayım PAUSE, durum **DURDURULDU** (turuncu).
4. **▶ Devam** → Y0 ON, kaldığı yerden devam eder.

## 6. Otomatik Bitiş (Süre Dolduğunda)

1. Geri sayım 00:00'a iner.
2. Otomatik:
   - Y0 OFF
   - Durum: **SÜRE DOLDU — Lab onayı / Tamamla bekleniyor** (mavi)
3. Operatör lab numunesini gönderir, sonucu bekler.

## 7. Lab Kıvam Reddi → Ek Süre

1. Adım "SÜRE DOLDU" durumundayken **+ Ek Süre** butonuna bas.
2. Diyalogda:
   - Dakika: 5
   - Sebep: "Lab: kıvam yetersiz"
3. Tamam → Y0 ON, geri sayım 5:00 ile yeniden başlar, durum **EK SÜRE ÇALIŞIYOR** (sarı).
4. 5 dk sonra tekrar SÜRE DOLDU → Lab tekrar kontrol → uygunsa **✓ Tamamla**.

## 8. Tamamlama

1. **✓ Tamamla** butonuna bas → onay diyalogu.
2. Y0 OFF, RunLog dosyaya yazılır.
3. Adım durumu: **Tamamlandi**, panel BEKLİYOR durumuna döner.
4. Sıradaki Karistirma adımı (varsa) **▶ Başlat** ile başlatılabilir.

## 9. Olay Kayıtlarını İzleme

1. **Olay Kayıtları** sekmesine geç.
2. **Yenile** → bugünkü `events_YYYYMMDD.log` dosyasının son 500 satırı (en yeni üstte) listelenir.
3. **Klasörü Aç** → Windows Explorer'da `RunLogs/` klasörü açılır.

## 10. Paralel Makine Senaryosu

İkinci iş emri (`WO-2026-002 — ASTAR BOYA`) Makine 2'ye atanmıştır:

1. Sekme **Üretim** → İş Emri ComboBox'tan WO-2026-002 seç → **Yükle**.
2. Makine 2 panelinden **▶ Başlat** → 30 dk dispers başlar.
3. Bu sırada Makine 1'de WO-2026-001 hâlâ çalışıyor olabilir → iki üretim paralel akar.

> **Limitasyon:** Şu anki prototipte tek seferde tek bir iş emri "yüklü" olur. Paralel senaryoda her makinanın kendi iş emrini bağımsız yükleyebilmesi için Tab2'ye iki ayrı reçete paneli (M1 ve M2 için) eklenmelidir — sonraki iterasyonda yapılacak.

## 11. PLC'siz Test Modu (Geliştirme)

PLC olmadan test etmek için iki yol:

### Seçenek A: Modbus TCP simulator
- `Modbus Slave` (modbustools.com) veya `Modsim32` çalıştır.
- Slave ID = 1 ayarla, port 502'yi dinlet.
- Uygulama bağlandığında Y0/Y2 yazma çağrıları simulator'da görülür.

### Seçenek B: Mock master ekleme
İleriki iterasyonda `MockModbusMaster` sınıfı eklenip `Master` field'ı bununla değiştirilebilir — fiziksel donanım gerekmez.

## 12. Beklenen Log Çıktısı (örnek tam akış)

```
2026-04-27 09:00:00 | -            | -  | BAGLAN          | PLC bağlantısı kuruldu: 192.168.1.5:502
2026-04-27 09:00:30 | WO-2026-001  | -  | IS_EMRI_YUKLE   | POLİÜRETAN SERTLEŞTİRİCİ (HD6800 ...) yüklendi
2026-04-27 09:14:00 | WO-2026-001  | M1 | BASLAT          | Adım 2: 20 DK. DİSPERS — Karışım altında 3,4 (1200 sn)
2026-04-27 09:21:30 | WO-2026-001  | M1 | DURUS           | Sebep: KapakAcik — Operatör kapağı açtı
2026-04-27 09:23:10 | WO-2026-001  | M1 | DEVAM           | Operatör devam etti
2026-04-27 09:35:40 | WO-2026-001  | M1 | OTO_DUR         | Süre doldu — Adım 2 bekleme modunda...
2026-04-27 09:38:00 | WO-2026-001  | M1 | EKSURE_BASLA    | +300 sn — Lab: kıvam yetersiz
2026-04-27 09:43:00 | WO-2026-001  | M1 | OTO_DUR         | Süre doldu — Adım 2 bekleme modunda...
2026-04-27 09:43:30 | WO-2026-001  | M1 | TAMAMLA         | Adım 2 → BasariylaTamamlandi (Plan 1200sn / Gerçek 1500sn / Duruş 100sn)
```

Aynı zamanda `runlogs_20260427.log` dosyasına özet kaydı eklenir.
