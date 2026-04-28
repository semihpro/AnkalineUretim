# Mimari ve Kod Yapısı

Bu döküman uygulamanın iç yapısını, dosya organizasyonunu ve kritik fonksiyonların görevlerini açıklar.

## 1. Dosya Yapısı

```
ModbusTCP-master/
├── ModbusTCP.sln                  # Visual Studio çözüm dosyası
├── ModbusTCP.csproj               # Proje dosyası (.NET 4.7.2)
├── App.config                     # Uygulama konfigürasyonu
├── packages.config                # NuGet paketleri (NModbus4)
├── Program.cs                     # Uygulamanın giriş noktası
├── FrmMain.cs                     # Ana form — iş mantığı
├── FrmMain.Designer.cs            # Ana form — tasarımcı tarafından üretilen UI kodu
├── FrmMain.resx                   # Form kaynak dosyası
├── Properties/
│   ├── AssemblyInfo.cs
│   ├── Resources.resx / .Designer.cs
│   └── Settings.settings / .Designer.cs
├── Cihaz Resimleri/               # PLC fotoğrafları (referans)
├── packages/NModbus4.2.1.0/       # NModbus4 kütüphane paketi
└── bin/Debug/
    ├── ModbusTCP.exe
    ├── NModbus4.dll
    └── ...
```

## 2. Namespace ve Sınıflar

| Namespace | Sınıf | Sorumluluk |
|---|---|---|
| `WindowsFormsApp1` | `Program` | Uygulamanın `Main()` giriş noktası |
| `WindowsFormsApp1` | `FrmMain` | Tüm iş mantığı + Modbus iletişimi (partial — Designer ile birlikte) |

> **Not:** Namespace `WindowsFormsApp1` olmasına rağmen assembly adı `ModbusTCP`. Yeni sınıflar eklerken bu uyumsuzluğu göz önünde bulundurun.

## 3. FrmMain — Bölümler

`FrmMain.cs` dosyası açıkça yorum bantlarıyla ayrılmış 7 bölümden oluşur:

### 3.1 Sınıf Üyeleri ve Sabitler

```csharp
ModbusIpMaster Master;       // NModbus4 master nesnesi
TcpClient tcpClient;         // Alttaki TCP soketi

private const ushort ANALOG_START_ADDRESS = 0x1064;
private const ushort ANALOG_COUNT         = 4;
private const ushort DIGITAL_IN_START     = 1024;
private const ushort DIGITAL_IN_COUNT     = 8;
private const ushort DIGITAL_OUT_START    = 1280;
private const ushort DIGITAL_OUT_COUNT    = 4;
private const byte   SLAVE_ID             = 1;
```

Sabitlerin açıklamaları için bkz. [MODBUS_ADRESLERI.md](MODBUS_ADRESLERI.md).

### 3.2 Bağlantı Yönetimi

| Fonksiyon | Görevi |
|---|---|
| `BtnConnect_Click` | "Bağlan" / "Bağlantıyı Kes" buton tıklamasını yönetir. Bağlanırken `TcpClient` + `ModbusIpMaster` üretir. |
| `Disconnect()` | Timer'ı durdurur, master ve tcpClient kaynaklarını serbest bırakır, UI'yı sıfırlar. |

### 3.3 Periyodik Okuma

| Fonksiyon | Görevi |
|---|---|
| `BtnRead_Click` | Timer'ı toggle eder ("Okumayı Başlat" / "Okumayı Durdur"). |
| `TmrRead_Tick` | Her tick'te 3 işlem yapar: (1) analogları oku, (2) X girişlerini oku, (3) Y çıkışlarını oku ve makine durumunu güncelle. Hata olursa otomatik disconnect. |

### 3.4 Modbus Okuma Fonksiyonları

İnce sarmallayıcılar — NModbus4 API'sini SLAVE_ID ile birlikte çağırır:

```csharp
private ushort[] ReadHoldingRegisters(ushort registerAddress, ushort length);
private bool[]   ReadInputs(ushort startAddress, ushort count);
private bool[]   ReadCoils(ushort startAddress, ushort count);
```

### 3.5 Modbus Yazma Fonksiyonları

```csharp
private void WriteSingleCoil(ushort address, bool value);
```

### 3.6 Makine Kontrol (Start/Stop Olayları)

| Fonksiyon | Yazılan Coil | Değer |
|---|---|---|
| `BtnM1Start_Click` | Y0 (1280) | `true` |
| `BtnM1Stop_Click`  | Y0 (1280) | `false` |
| `BtnM2Start_Click` | Y2 (1282) | `true` |
| `BtnM2Stop_Click`  | Y2 (1282) | `false` |

Tüm yazma işlemleri try/catch içerisinde — hata durumunda kullanıcıya MessageBox ile bildirilir.

### 3.7 Yardımcı Fonksiyonlar

| Fonksiyon | Görevi |
|---|---|
| `ConvertAnalogValue(ushort)` | Ham değeri 10'a bölerek "0.0" formatında string döner |
| `SetInputIndicator(Panel, bool)` | Dijital giriş LED panelinin rengini ayarlar (Lime / koyu gri) |
| `UpdateMachineStatus(...)` | Makine durum panelini ve etiketini günceller (ÇALIŞIYOR / ARIZA / DURDU) |

### 3.8 Form Kapanma Temizliği

```csharp
FrmMain_FormClosing(...)
```

Timer'ı durdurur, `Master.Dispose()` ve `tcpClient.Close()` çağırır. Asılı kaynak bırakmaz.

## 4. UI (FrmMain.Designer.cs)

`FrmMain.Designer.cs` Visual Studio Form Designer tarafından üretilen UI kodunu içerir. Bölümler yorum bantlarıyla ayrılmıştır:

- **BAĞLANTI GRUBU** (`GrpConnection`, `GrpConnect`, `BtnConnect`, `BtnRead`, `LblStatus`, `TxtIP`, `TxtPort`, `TxtRefresh`)
- **MAKİNE 1 GRUBU** (`GrpMachine1`, `BtnM1Start`, `BtnM1Stop`, `PnlM1Status`, `LblM1Status`)
- **MAKİNE 2 GRUBU** (`GrpMachine2`, `BtnM2Start`, `BtnM2Stop`, `PnlM2Status`, `LblM2Status`)
- **ANALOG DEĞERLER GRUBU** (`GrpAnalog`, `LblAnalog1..4`)
- **DİJİTAL GİRİŞLER GRUBU** (`GrpDigitalInputs`, `LblX0..X7`, `PnlX0..X7`)
- **TIMER** (`TmrRead`)

UI'ya yeni bir kontrol eklerken hem `FrmMain.Designer.cs` hem de `FrmMain.cs` (event handler) güncellenmeli.

## 5. Bağımlılık Akışı

```
[ Kullanıcı ]
     |
     v
[ FrmMain (UI + iş mantığı) ]
     |
     v
[ ModbusIpMaster (NModbus4) ]
     |
     v
[ TcpClient ]
     |
     v   ( TCP / IP — port 502 )
     v
[ Delta DVP-12SE PLC ]
     |
     +--- X0..X7 (fiziksel dijital girişler)
     +--- Y0..Y3 (fiziksel dijital çıkışlar)
     +--- D100..D103  <--- DVP-04AD-S2 (CR#12..15)
```

## 6. Genişletme Yönergeleri

### Yeni bir analog kanal eklemek (ör. CH5)
1. PLC'de `FROM K0 K12 D100 K8` gibi 8 kanalı kapsayacak şekilde ladder'ı güncelleyin.
2. `ANALOG_COUNT` sabitini 8'e çıkarın.
3. UI'ya yeni `LblAnalog5..8` ekleyip `TmrRead_Tick` içinde `analogValues[4..7]`'yi atayın.

### Yeni bir makine eklemek (ör. Makine 3 → Y4/Y5)
1. UI'ya `GrpMachine3` grubu, Start/Stop butonları ve durum paneli ekleyin.
2. `BtnM3Start_Click` / `BtnM3Stop_Click` event handler'larını yazın — `WriteSingleCoil((ushort)(DIGITAL_OUT_START + 4), true/false)`.
3. `DIGITAL_OUT_COUNT`'u 6'ya çıkarın.
4. `TmrRead_Tick` içinde `outputs[4]`, `outputs[5]` ile yeni makinenin durumunu güncelleyin.

### Asenkron okuma
Şu anki kod senkron `ReadHoldingRegisters` çağrısı kullanıyor — UI thread'inde çalışıyor. Yüksek frekanslı okumalarda UI takılabilir. NModbus4 `ReadHoldingRegistersAsync` metodlarına geçilebilir.

## 7. Hata Yönetimi Felsefesi

- Bağlantı hatası → MessageBox + bağlanma denemesi durur.
- Periyodik okuma hatası → Timer durur, `Disconnect()` çağrılır, MessageBox.
- Makine kontrol hatası → MessageBox, ama bağlantı korunur (kullanıcı yeniden deneyebilir).

Bu yaklaşım çoğu sahada yeterlidir; üretim için ek olarak loglama (NLog/Serilog) ve otomatik yeniden bağlanma mantığı eklenmesi önerilir.
