# Kullanım Rehberi

Uygulamanın arayüzü 5 ana gruba ayrılmıştır: Bağlantı, Makine 1, Makine 2, Analog Değerler, Dijital Girişler.

## 1. Bağlantı Grubu (Bağlantı Ayarları)

| Alan | Açıklama | Örnek |
|---|---|---|
| IP Adresi | PLC'nin IP adresi | `192.168.1.5` |
| Port | Modbus TCP portu | `502` |
| Yenileme | Okuma periyodu (ms) | `500` |
| **Bağlan** | TCP bağlantısını açar | — |
| **Okumayı Başlat** | Periyodik okumayı başlatır | — |
| Durum etiketi | "Bağlı" (yeşil) / "Bağlı Değil" (kırmızı) | — |

### Bağlanma Akışı

1. IP, Port ve Yenileme değerlerini girin.
2. **Bağlan** butonuna basın.
3. Başarılıysa: durum etiketi yeşil olur, diğer gruplar aktifleşir, buton metni "Bağlantıyı Kes" olur.
4. Hatalıysa: bir hata mesajı kutusu açılır.

### Okuma Akışı

1. Bağlantı kurulduktan sonra **Okumayı Başlat** butonuna basın.
2. Timer her `Yenileme` ms'de bir okuma yapar:
   - Analog: D100–D103 (4 kanal)
   - Dijital giriş: X0–X7
   - Dijital çıkış: Y0–Y3 (makine durumu için)
3. Tekrar tıklanırsa periyodik okuma durur.

> ⚠️ **Not:** Bir okuma hatası olursa (timeout, kopma vs.) timer otomatik durdurulur ve bağlantı kapatılır.

## 2. Makine Grupları (Makine 1 / Makine 2)

Her makine grubunda iki buton ve bir durum göstergesi vardır:

| Eleman | İşlevi |
|---|---|
| **Başlat** | Makineyi çalıştırır (ilgili Y coil'i ON yapar) |
| **Durdur** | Makineyi durdurur (ilgili Y coil'i OFF yapar) |
| Durum paneli | Yeşil = Çalışıyor, Kırmızı = Arıza, Gri = Durdu |

### Makine ↔ Y Eşleşmesi

| Makine | Start | Stop/Fault |
|---|---|---|
| Makine 1 | Y0 | Y1 |
| Makine 2 | Y2 | Y3 |

Buton aktiflik mantığı: Makine çalışırken **Başlat** pasif, **Durdur** aktif olur. Tam tersi durdurulduğunda geçerlidir.

## 3. Analog Değerler Grubu

4 kanal analog giriş anlık olarak gösterilir:

| Etiket | Kaynak | Kullanım |
|---|---|---|
| Analog 1 | CH1 / D100 | Makine 1 — Sensör 1 |
| Analog 2 | CH2 / D101 | Makine 1 — Sensör 2 |
| Analog 3 | CH3 / D102 | Makine 2 — Sensör 1 |
| Analog 4 | CH4 / D103 | Makine 2 — Sensör 2 |

**Görüntülenen değer = Ham değer / 10** (örn. 2350 → 235.0). DVP-04AD-S2 ham çıkışı genellikle 0–4000 aralığındadır → ekranda 0.0–400.0 görünür.

## 4. Dijital Girişler Grubu (X0 – X7)

Her giriş için bir LED paneli ve "0/1" etiketi vardır:

- **Yeşil panel + "1"** → Giriş aktif (yüksek)
- **Gri panel + "0"** → Giriş pasif (düşük)

Bu girişler PLC'deki X0–X7 fiziksel terminallere karşılık gelir.

## 5. Tipik Çalışma Senaryosu

```
1. PLC'yi aç, ağı kontrol et
2. Uygulamayı başlat
3. IP gir → Bağlan
4. Yenileme ayarla (500 ms önerilir) → Okumayı Başlat
5. Sensörleri/girişleri izle
6. Makine 1 çalıştırmak için → "Başlat" (Makine 1)
7. Sorun olursa → "Durdur"
8. İş bittiğinde → Bağlantıyı Kes
```

## Hatalar ve Anlamları

| Mesaj | Anlamı |
|---|---|
| "Bağlantı hatası: ..." | TCP bağlantısı kurulamadı (IP/Port hatalı veya PLC kapalı) |
| "Okuma hatası: ... Bağlantı kesildi." | Bir Modbus çağrısı başarısız oldu, otomatik disconnect yapıldı |
| "Makine 1 başlatma hatası: ..." | Y0 coil yazımı sırasında hata oluştu |

## Form Kapatılırken

Form kapatılırken `FrmMain_FormClosing` olayı timer'ı durdurur, Modbus master'ı ve TCP bağlantısını temizler. Bu sayede asılı kalan kaynak bırakılmaz.
