namespace ModbusToInflux.Collector.Configuration;

/// <summary>Modbus register alanı.</summary>
public enum RegisterArea
{
    /// <summary>Coil (FC 1).</summary>
    Coil,
    /// <summary>Discrete input (FC 2).</summary>
    DiscreteInput,
    /// <summary>Holding register (FC 3).</summary>
    HoldingRegister,
    /// <summary>Input register (FC 4).</summary>
    InputRegister,
}

/// <summary>Register değerinin veri tipi.</summary>
public enum RegisterDataType
{
    /// <summary>Tek bit veya 0/1 register.</summary>
    Bool,
    /// <summary>İşaretli 16 bit.</summary>
    Int16,
    /// <summary>İşaretsiz 16 bit.</summary>
    UInt16,
    /// <summary>İşaretli 32 bit (2 register).</summary>
    Int32,
    /// <summary>İşaretsiz 32 bit (2 register).</summary>
    UInt32,
    /// <summary>IEEE 754 float32 (2 register).</summary>
    Float32,
}

/// <summary>32 bitlik değerlerde register sırası.</summary>
public enum WordOrder
{
    /// <summary>Önce yüksek word.</summary>
    HighWordFirst,
    /// <summary>Önce düşük word.</summary>
    LowWordFirst,
}

/// <summary>Collector kök ayarları.</summary>
public sealed class CollectorOptions
{
    /// <summary>Yapılandırma bölümünün adı.</summary>
    public const string Section = "Collector";

    /// <summary>InfluxDB bağlantı ayarları.</summary>
    public InfluxOptions Influx { get; set; } = new();

    /// <summary>İzlenecek cihazlar.</summary>
    public List<DeviceOptions> Devices { get; set; } = [];
}

/// <summary>InfluxDB bağlantı ayarları.</summary>
public sealed class InfluxOptions
{
    /// <summary>Sunucu adresi.</summary>
    public string Url { get; set; } = "";

    /// <summary>API token.</summary>
    public string Token { get; set; } = "";

    /// <summary>Organizasyon adı.</summary>
    public string Org { get; set; } = "";

    /// <summary>Bucket adı.</summary>
    public string Bucket { get; set; } = "";
}

/// <summary>Tek bir Modbus TCP cihazının ayarları.</summary>
public sealed class DeviceOptions
{
    /// <summary>Cihaz adı (benzersiz).</summary>
    public string Name { get; set; } = "";

    /// <summary>Cihaz adresi.</summary>
    public string Host { get; set; } = "";

    /// <summary>TCP portu.</summary>
    public int Port { get; set; } = 502;

    /// <summary>Modbus unit id.</summary>
    public byte UnitId { get; set; } = 1;

    /// <summary>Okuma periyodu (ms).</summary>
    public int PollIntervalMs { get; set; } = 1000;

    /// <summary>Bağlantı ve okuma zaman aşımı (ms).</summary>
    public int TimeoutMs { get; set; } = 2000;

    /// <summary>Okunacak register'lar.</summary>
    public List<RegisterOptions> Registers { get; set; } = [];
}

/// <summary>Tek bir register tanımı.</summary>
public sealed class RegisterOptions
{
    /// <summary>Register adı (cihaz içinde benzersiz).</summary>
    public string Name { get; set; } = "";

    /// <summary>Register alanı.</summary>
    public RegisterArea Area { get; set; }

    /// <summary>Başlangıç adresi.</summary>
    public ushort Address { get; set; }

    /// <summary>Veri tipi.</summary>
    public RegisterDataType DataType { get; set; }

    /// <summary>32 bitlik tiplerde word sırası.</summary>
    public WordOrder WordOrder { get; set; } = WordOrder.HighWordFirst;

    /// <summary>Çözülen değerle çarpılan ölçek.</summary>
    public double Scale { get; set; } = 1.0;
}
