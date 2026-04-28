# Kurulum Rehberi

Bu döküman ModbusTCP uygulamasının geliştirme ortamında kurulması, derlenmesi ve PLC ile iletişime hazırlanması adımlarını açıklar.

## 1. Geliştirme Ortamı

| Gereksinim | Sürüm |
|---|---|
| Visual Studio | 2017 veya üzeri (Community sürümü yeterli) |
| .NET Framework | 4.7.2 (Targeting Pack ile birlikte) |
| Workload | ".NET masaüstü geliştirme" (Windows Forms desteği) |

## 2. Projeyi Açma

1. Repoyu klonlayın veya klasörü kopyalayın.
2. `ModbusTCP.sln` dosyasına çift tıklayarak Visual Studio'da açın.
3. Solution Explorer'da `ModbusTCP` projesini sağ tıklayıp **Restore NuGet Packages** seçin.

## 3. Bağımlılıklar

### NModbus4

Modbus TCP haberleşmesi için kullanılan kütüphane. Pakete `packages/NModbus4.2.1.0/lib/net40/NModbus4.dll` üzerinden referans verilmiştir.

Eğer referans bozulursa Package Manager Console'da:

```powershell
Install-Package NModbus4 -Version 2.1.0
```

### MfgControl.AdvancedHMI.Controls (opsiyonel)

`ModbusTCP.csproj` dosyasında kullanıcının `Downloads/AdvancedHMI` dizinine giden bir referans bulunmaktadır:

```xml
<HintPath>..\..\..\..\..\Downloads\AdvancedHMI\AdvancedHMIControls\support\MfgControl.AdvancedHMI.Controls.dll</HintPath>
```

Bu DLL **şu anki kodda doğrudan kullanılmamaktadır**. Derlemede sorun yaşarsanız:

- DLL'i karşılık gelen yola koyun, **veya**
- `ModbusTCP.csproj` içindeki `<Reference Include="MfgControl.AdvancedHMI.Controls">` bloğunu kaldırın.

## 4. Derleme

Visual Studio'da `Build > Build Solution` (Ctrl+Shift+B). Çıktı `bin/Debug/ModbusTCP.exe` olarak üretilir.

`bin/Debug/` klasöründe ayrıca şu dosyalar da bulunur:
- `ModbusTCP.exe` — uygulama
- `ModbusTCP.exe.config` — konfigürasyon
- `NModbus4.dll` — Modbus kütüphanesi
- `NModbus4.xml` — XML dokümantasyon

## 5. PLC Tarafı Hazırlık

PLC üzerinde aşağıdaki ladder mantığının yüklü olması gerekir:

```
FROM K0 K12 D100 K4
```

Bu komut analog modülün (DVP-04AD-S2) CR#12–CR#15 register'larını (CH1–CH4 anlık değerleri) PLC'nin D100–D103 register'larına aktarır. Bu sayede uygulama tek bir Modbus okuma çağrısıyla 4 kanal analog değeri alabilir.

### IP Ayarları

PLC üzerinde Modbus TCP servisinin aktif edildiğinden emin olun (Delta ISPSoft → Communication → Ethernet ayarları). Standart port: **502**.

## 6. İlk Çalıştırma

1. PC ile PLC'yi aynı ağa bağlayın (ör. `192.168.1.x` subnet).
2. `bin/Debug/ModbusTCP.exe` dosyasını çalıştırın.
3. Arayüze PLC IP'sini ve portu (502) girip **Bağlan** butonuna basın.

## Sorun Giderme

| Belirti | Olası Çözüm |
|---|---|
| "Bağlantı hatası: A connection attempt failed..." | PLC IP'si yanlış veya ağ erişimi yok. Ping atarak kontrol edin. |
| "Okuma hatası: ... timeout" | PLC üzerinde Modbus TCP servisi açık değil veya yenileme süresi çok küçük. |
| Analog değerler hep 0 | PLC'de `FROM K0 K12 D100 K4` ladder'ı çalışmıyor. |
| Y0/Y2 yazma çalışmıyor | PLC'de coil yazımı kilitlenmiş; ladder mantığını kontrol edin. |
