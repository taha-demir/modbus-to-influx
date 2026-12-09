namespace ModbusToInflux.Modbus;

/// <summary><see cref="ModbusTcpClient"/> bağlantı ayarları.</summary>
/// <param name="Host">Cihazın adı veya IP adresi.</param>
/// <param name="Port">TCP portu, varsayılan 502.</param>
public sealed record ModbusTcpClientOptions(string Host, int Port = 502)
{
    /// <summary>Bağlanma ve her istek-cevap için süre sınırı.</summary>
    public TimeSpan Timeout { get; init; } = TimeSpan.FromSeconds(3);
}
