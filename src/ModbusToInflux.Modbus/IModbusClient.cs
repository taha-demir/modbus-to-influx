namespace ModbusToInflux.Modbus;

/// <summary>Async Modbus istemcisi. Aynı anda tek istek gönderilir.</summary>
public interface IModbusClient : IAsyncDisposable
{
    /// <summary>1..2000 coil okur (FC 1).</summary>
    Task<bool[]> ReadCoilsAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default);

    /// <summary>1..2000 discrete input okur (FC 2).</summary>
    Task<bool[]> ReadDiscreteInputsAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default);

    /// <summary>1..125 holding register okur (FC 3).</summary>
    Task<ushort[]> ReadHoldingRegistersAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default);

    /// <summary>1..125 input register okur (FC 4).</summary>
    Task<ushort[]> ReadInputRegistersAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default);

    /// <summary>Tek coil yazar (FC 5).</summary>
    Task WriteSingleCoilAsync(byte unitId, ushort address, bool value, CancellationToken ct = default);

    /// <summary>Tek holding register yazar (FC 6).</summary>
    Task WriteSingleRegisterAsync(byte unitId, ushort address, ushort value, CancellationToken ct = default);

    /// <summary>1..1968 coil yazar (FC 15).</summary>
    Task WriteMultipleCoilsAsync(byte unitId, ushort start, IReadOnlyList<bool> values, CancellationToken ct = default);

    /// <summary>1..123 holding register yazar (FC 16).</summary>
    Task WriteMultipleRegistersAsync(byte unitId, ushort start, IReadOnlyList<ushort> values, CancellationToken ct = default);
}
