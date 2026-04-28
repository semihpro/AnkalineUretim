# ModbusTCP — Delta PLC İzleme & Kontrol Uygulaması

Delta **DVP-12SE** PLC ve **DVP-04AD-S2** analog giriş modülü ile **Modbus TCP** üzerinden haberleşen bir C# Windows Forms uygulamasıdır. NModbus4 kütüphanesi (DLL) kullanılarak elektronik cihaza bağlanır, dijital/analog değerleri okur ve makine start/stop komutlarını gönderir.

## Özellikler

- TCP/IP üzerinden Delta PLC'ye bağlantı (varsayılan port: **502**)
- 4 kanal analog değer izleme (DVP-04AD-S2 → CR#12–15 → D100–D103)
- 8 adet dijital giriş izleme (X0–X7) — anlık LED gösterge
- 2 makine için Start/Stop kontrolü (Y0 = Makine 1, Y2 = Makine 2)
- Periyodik (timer tabanlı) okuma — kullanıcı tarafından ayarlanabilir yenileme süresi
- Bağlantı kopması durumunda otomatik temizleme ve hata mesajı

## Hızlı Başlangıç

1. PLC'nizin IP adresini ve portunu girin (örn. `192.168.1.5`, `502`).
2. **Bağlan** butonuna basın — durum etiketi yeşil "Bağlı" olarak değişir.
3. Yenileme süresini (ms) ayarlayın ve **Okumayı Başlat** butonuna basın.
4. Makine kontrolleri için **Başlat / Durdur** butonlarını kullanın.

## Donanım Gereksinimleri

| Bileşen | Açıklama |
|---|---|
| PLC | Delta DVP-12SE (Ethernet portlu) |
| Analog Modül | Delta DVP-04AD-S2 (4 kanal analog giriş) |
| Ağ | Ethernet bağlantısı (PC ↔ PLC aynı subnet'te olmalı) |

## Yazılım Bağımlılıkları

- .NET Framework **4.7.2**
- NModbus4 **2.1.0** (paket içinde gelir — `packages/NModbus4.2.1.0/lib/net40/NModbus4.dll`)
- Visual Studio 2017 veya üzeri (geliştirme için)

## Daha Fazla Dokümantasyon

### 👷 Operatörler ve Yeni Personel İçin

- **[NASIL_KULLANILIR.md](NASIL_KULLANILIR.md) — 👈 Yeni başlıyorsanız buradan başlayın.** Sıfırdan adım adım kullanım rehberi, sık sorulan sorular, hata durumları ve hızlı referans kartı.
- [TEST_AKIS.md](TEST_AKIS.md) — Tipik üretim turunun adım adım test akışı ve örnek log çıktıları.

### 🔧 Geliştiriciler ve Yöneticiler İçin

- [KURULUM.md](KURULUM.md) — Geliştirme ortamı kurulumu, bağımlılıkların yüklenmesi.
- [KULLANIM.md](KULLANIM.md) — Arayüz referansı (her grup, her buton, her sahanın detayı).
- [MODBUS_ADRESLERI.md](MODBUS_ADRESLERI.md) — Modbus adres haritası (D, X, Y register'ları).
- [MIMARI.md](MIMARI.md) — Kod yapısı, sınıflar, bağımlılık akışı.
- [SENARYO.md](SENARYO.md) — Üretim senaryosu ve genişleme yol haritası.

## Lisans

Bu proje eğitim/dahili kullanım amacıyla geliştirilmiştir. NModbus4 kütüphanesi MIT lisansı altındadır.
