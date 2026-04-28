# Modbus Adres Haritası (DVP-12SE)

Bu döküman uygulamanın okuduğu/yazdığı tüm Modbus adreslerini ve PLC tarafındaki karşılıklarını listeler. Adresler **Delta DVP-12SE** modeli için geçerlidir.

## 1. Slave ID

```
SLAVE_ID = 1
```

Tüm okuma ve yazma çağrılarında kullanılır.

## 2. Holding Register'lar (D Registers)

`Master.ReadHoldingRegisters(...)` ile okunur.

| PLC Adresi | Modbus Adresi (Decimal) | Modbus Adresi (Hex) | Açıklama |
|---|---|---|---|
| D0   | 4096 | `0x1000` | D register başlangıcı |
| D100 | 4196 | `0x1064` | DVP-04AD-S2 CH1 anlık değer |
| D101 | 4197 | `0x1065` | DVP-04AD-S2 CH2 anlık değer |
| D102 | 4198 | `0x1066` | DVP-04AD-S2 CH3 anlık değer |
| D103 | 4199 | `0x1067` | DVP-04AD-S2 CH4 anlık değer |

**Hesaplama:** `D Modbus adresi = 0x1000 + N` (N = D register numarası)

### Analog Değer Akışı

PLC ladder'ında şu komut çalışmalıdır:

```
FROM K0 K12 D100 K4
```

Bu komut DVP-04AD-S2 modülünün **CR#12 – CR#15** register'larını PLC'nin **D100 – D103** register'larına kopyalar. Uygulama tek bir Modbus çağrısıyla 4 kanalı birden okur:

```csharp
ushort[] analogValues = Master.ReadHoldingRegisters(SLAVE_ID, 0x1064, 4);
```

| CR (Modülde) | D (PLC'de) | Anlamı |
|---|---|---|
| CR#12 | D100 | CH1 anlık değer |
| CR#13 | D101 | CH2 anlık değer |
| CR#14 | D102 | CH3 anlık değer |
| CR#15 | D103 | CH4 anlık değer |

**Ham değer aralığı:** 0 – 4000 (DVP-04AD-S2 standart konfigürasyonu)
**Ekrana yansıtma:** `value / 10` (örn. 3500 → "350.0")

## 3. Discrete Inputs (X Inputs)

`Master.ReadInputs(...)` ile okunur. Bu register'lar salt okunurdur (PLC'nin fiziksel girişlerine bağlıdır).

| PLC Adresi | Modbus Adresi (Decimal) | Modbus Adresi (Hex) |
|---|---|---|
| X0 | 1024 | `0x0400` |
| X1 | 1025 | `0x0401` |
| X2 | 1026 | `0x0402` |
| X3 | 1027 | `0x0403` |
| X4 | 1028 | `0x0404` |
| X5 | 1029 | `0x0405` |
| X6 | 1030 | `0x0406` |
| X7 | 1031 | `0x0407` |

**Hesaplama:** `X Modbus adresi = 1024 + N` (N = X numarası)

```csharp
bool[] inputs = Master.ReadInputs(SLAVE_ID, 1024, 8);
```

## 4. Coils (Y Outputs)

`Master.ReadCoils(...)` ile okunur, `Master.WriteSingleCoil(...)` ile yazılır.

| PLC Adresi | Modbus Adresi (Decimal) | Modbus Adresi (Hex) | Bu Uygulamadaki Rolü |
|---|---|---|---|
| Y0 | 1280 | `0x0500` | Makine 1 — Start (Run) |
| Y1 | 1281 | `0x0501` | Makine 1 — Fault |
| Y2 | 1282 | `0x0502` | Makine 2 — Start (Run) |
| Y3 | 1283 | `0x0503` | Makine 2 — Fault |

**Hesaplama:** `Y Modbus adresi = 1280 + N` (N = Y numarası)

### Makine Durum Mantığı

Uygulamada her makine için 2 coil okunur ve şu duruma çevrilir:

| Y_run | Y_fault | Durum | Renk |
|---|---|---|---|
| `true`  | x | **ÇALIŞIYOR** | Yeşil |
| `false` | `true`  | **ARIZA** | Kırmızı |
| `false` | `false` | **DURDU** | Gri |

### Komut Yazma

```csharp
// Makine 1 başlat
Master.WriteSingleCoil(SLAVE_ID, 1280, true);   // Y0 ON

// Makine 1 durdur
Master.WriteSingleCoil(SLAVE_ID, 1280, false);  // Y0 OFF

// Makine 2 başlat
Master.WriteSingleCoil(SLAVE_ID, 1282, true);   // Y2 ON

// Makine 2 durdur
Master.WriteSingleCoil(SLAVE_ID, 1282, false);  // Y2 OFF
```

## 5. Kodda Tanımlı Sabitler

```csharp
private const ushort ANALOG_START_ADDRESS = 0x1064; // D100
private const ushort ANALOG_COUNT         = 4;      // D100~D103
private const ushort DIGITAL_IN_START     = 1024;   // X0
private const ushort DIGITAL_IN_COUNT     = 8;      // X0~X7
private const ushort DIGITAL_OUT_START    = 1280;   // Y0
private const ushort DIGITAL_OUT_COUNT    = 4;      // Y0~Y3
private const byte   SLAVE_ID             = 1;
```

## 6. Genişletme Önerileri

Yeni adresler eklemek isterseniz:

| Veri Tipi | Modbus Fonksiyonu | Adres Tabanı |
|---|---|---|
| M (auxiliary relays) | ReadCoils / WriteSingleCoil | `0x0800` (M0) |
| S (step relays) | ReadCoils | `0x0E00` (S0) |
| T (timer contact) | ReadCoils | `0x0600` (T0) |
| C (counter contact) | ReadCoils | `0x0E00 + ...` (modele bağlı) |
| T (timer current value) | ReadHoldingRegisters | `0x0600` |
| C (counter current value) | ReadHoldingRegisters | `0x0E00` |

> Delta DVP-12SE modbus haritasının resmi dökümanı için **DVP-PLC Application Manual: Programming** (Bölüm 1.2 — Modbus Communication) belgesine bakınız.
