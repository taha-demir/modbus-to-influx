# modbus-to-influx

Modbus TCP destekli PLC ve endüstriyel cihazlardan periyodik olarak veri toplayıp InfluxDB'ye yazan, Grafana ile izlenebilen hafif bir veri toplama servisi.

Proje iki bileşenden oluşur:

- **ModbusToInflux.Modbus:** Harici bağımlılığı olmayan, async bir Modbus TCP istemci kütüphanesi.
- **ModbusToInflux.Collector:** `ModbusToInflux.Modbus` ile cihazları okuyan ve ölçümleri zaman serisi veritabanına yazan Worker Service.

## Mimari

```mermaid
flowchart LR
    PLC["PLC / Modbus TCP cihazı"] -- "Modbus TCP" --> C["Collector<br/>(.NET Worker Service)"]
    C -- "Line protocol" --> I[("InfluxDB 2.x")]
    I --> G["Grafana"]
```

## Özellikler

**Modbus kütüphanesi**
- Fonksiyon kodları: Read Coils (01), Read Discrete Inputs (02), Read Holding Registers (03), Read Input Registers (04), Write Single Coil (05), Write Single Register (06), Write Multiple Coils (15), Write Multiple Registers (16)
- Parçalı TCP okumalarında çerçeve bütünlüğü (MBAP length tabanlı okuma)
- Transaction ID ve Unit ID eşleştirmesi
- İstek başına timeout ve bağlantı kopmalarında otomatik yeniden bağlanma
- Eşzamanlı çağrılarda istek serileştirme
- Modbus exception yanıtları için tipli hata modeli (`ModbusException`, `ModbusProtocolException`)

**Collector**
- Cihaz ve register haritasının `appsettings.json` üzerinden tanımlanması
- Int16, UInt16, Int32, UInt32, Float32 ve Bool veri tipleri
- 32 bit değerler için word order (HighWordFirst / LowWordFirst) desteği
- Ölçekleme katsayısı (ör. `250 × 0.1 = 25.0 °C`)
- Uygulama açılışında konfigürasyon doğrulama

## Kütüphane kullanımı

```csharp
using ModbusToInflux.Modbus;

await using var client = new ModbusTcpClient(new ModbusTcpClientOptions("192.168.1.10", 502)
{
    Timeout = TimeSpan.FromSeconds(2),
});

ushort[] registers = await client.ReadHoldingRegistersAsync(unitId: 1, start: 0, quantity: 4);
bool[] coils = await client.ReadCoilsAsync(unitId: 1, start: 0, quantity: 8);
await client.WriteSingleRegisterAsync(unitId: 1, address: 10, value: 1500);
```

## Konfigürasyon

```json
{
  "Collector": {
    "Influx": { "Url": "http://influxdb:8086", "Token": "<token>", "Org": "demo", "Bucket": "modbus" },
    "Devices": [
      {
        "Name": "press-01",
        "Host": "192.168.1.10",
        "Port": 502,
        "UnitId": 1,
        "PollIntervalMs": 1000,
        "TimeoutMs": 2000,
        "Registers": [
          { "Name": "temperature", "Area": "HoldingRegister", "Address": 0, "DataType": "Int16", "Scale": 0.1 },
          { "Name": "flow_rate", "Area": "HoldingRegister", "Address": 2, "DataType": "Float32", "WordOrder": "HighWordFirst" },
          { "Name": "pump_running", "Area": "Coil", "Address": 0, "DataType": "Bool" }
        ]
      }
    ]
  }
}
```

| Alan | Açıklama |
|---|---|
| `Area` | `Coil`, `DiscreteInput`, `HoldingRegister`, `InputRegister` |
| `DataType` | `Bool`, `Int16`, `UInt16`, `Int32`, `UInt32`, `Float32` |
| `WordOrder` | 32 bit tipler için register sırası. Varsayılan `HighWordFirst` |
| `Scale` | Okunan değerle çarpılan katsayı. Varsayılan `1.0` |

## Proje yapısı

```
├── src/
│   ├── ModbusToInflux.Modbus/       # Modbus TCP istemci kütüphanesi
│   └── ModbusToInflux.Collector/    # Veri toplama servisi
└── tests/
    ├── ModbusToInflux.Modbus.Tests/
    └── ModbusToInflux.Collector.Tests/
```

## Derleme ve test

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
dotnet build
dotnet test
```

Protokol testleri, Modbus Application Protocol spesifikasyonundaki örnek çerçeveler üzerinden doğrulanır. TCP istemci testleri gerçek bir cihaz gerektirmez; parçalı yanıt, timeout ve bağlantı kopması gibi senaryolar yerel bir test sunucusuyla canlandırılır.

## Yol haritası

- [x] **Protokol katmanı:** MBAP header ve istek PDU'larının kodlanması
- [x] **Yanıt işleme:** Yanıt PDU'larının çözümlenmesi ve exception yanıtlarının tipli hatalara dönüştürülmesi
- [x] **TCP istemci:** Async bağlantı yönetimi, timeout, yeniden bağlanma ve istek serileştirme
- [x] **Konfigürasyon ve veri çözümleme:** Register haritası, açılış doğrulaması, veri tipleri ve word order desteği
- [ ] **Veri toplama:** Periyodik okuma, InfluxDB'ye yazma ve cihaz ya da veritabanı kesintilerine karşı dayanıklılık
- [ ] **Demo ortamı:** Modbus simülatörü, InfluxDB ve hazır Grafana dashboard'u ile Docker Compose kurulumu
- [ ] **CI:** Uçtan uca entegrasyon testi ve GitHub Actions

## Lisans

Bu proje [MIT lisansı](LICENSE) ile lisanslanmıştır.
