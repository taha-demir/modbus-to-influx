using System.Net.Sockets;

namespace ModbusToInflux.Modbus;

/// <summary>
/// Modbus TCP istemcisi. İlk istekte bağlanır, istekleri sırayla gönderir. Ağ veya çerçeve hatasında
/// bağlantıyı kapatır, sonraki istek yeniden bağlanır. Kendi başına tekrar denemez.
/// </summary>
public sealed class ModbusTcpClient(ModbusTcpClientOptions options) : IModbusClient
{
    // Unit id (1) + maximum PDU (253).
    private const int MaxMbapLength = 254;

    private readonly SemaphoreSlim _gate = new(1, 1);
    private TcpClient? _tcp;
    private NetworkStream? _stream;
    private ushort _transactionId;
    private volatile bool _disposed;

    /// <inheritdoc />
    public async Task<bool[]> ReadCoilsAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.Read(ModbusFunctionCode.ReadCoils, start, quantity), ct);
        return PduParser.ParseBits(response, ModbusFunctionCode.ReadCoils, quantity);
    }

    /// <inheritdoc />
    public async Task<bool[]> ReadDiscreteInputsAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.Read(ModbusFunctionCode.ReadDiscreteInputs, start, quantity), ct);
        return PduParser.ParseBits(response, ModbusFunctionCode.ReadDiscreteInputs, quantity);
    }

    /// <inheritdoc />
    public async Task<ushort[]> ReadHoldingRegistersAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.Read(ModbusFunctionCode.ReadHoldingRegisters, start, quantity), ct);
        return PduParser.ParseRegisters(response, ModbusFunctionCode.ReadHoldingRegisters, quantity);
    }

    /// <inheritdoc />
    public async Task<ushort[]> ReadInputRegistersAsync(byte unitId, ushort start, ushort quantity, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.Read(ModbusFunctionCode.ReadInputRegisters, start, quantity), ct);
        return PduParser.ParseRegisters(response, ModbusFunctionCode.ReadInputRegisters, quantity);
    }

    /// <inheritdoc />
    public async Task WriteSingleCoilAsync(byte unitId, ushort address, bool value, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.WriteSingleCoil(address, value), ct);
        PduParser.ParseWriteResponse(response, ModbusFunctionCode.WriteSingleCoil, address, value ? (ushort)0xFF00 : (ushort)0x0000);
    }

    /// <inheritdoc />
    public async Task WriteSingleRegisterAsync(byte unitId, ushort address, ushort value, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.WriteSingleRegister(address, value), ct);
        PduParser.ParseWriteResponse(response, ModbusFunctionCode.WriteSingleRegister, address, value);
    }

    /// <inheritdoc />
    public async Task WriteMultipleCoilsAsync(byte unitId, ushort start, IReadOnlyList<bool> values, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.WriteMultipleCoils(start, values), ct);
        PduParser.ParseWriteResponse(response, ModbusFunctionCode.WriteMultipleCoils, start, (ushort)values.Count);
    }

    /// <inheritdoc />
    public async Task WriteMultipleRegistersAsync(byte unitId, ushort start, IReadOnlyList<ushort> values, CancellationToken ct = default)
    {
        byte[] response = await SendAsync(unitId, PduBuilder.WriteMultipleRegisters(start, values), ct);
        PduParser.ParseWriteResponse(response, ModbusFunctionCode.WriteMultipleRegisters, start, (ushort)values.Count);
    }

    /// <summary>Bağlantıyı kapatır. Sonraki çağrılar <see cref="ObjectDisposedException"/> fırlatır.</summary>
    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        await _gate.WaitAsync();
        try
        {
            Disconnect();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<byte[]> SendAsync(byte unitId, byte[] pdu, CancellationToken ct)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        await _gate.WaitAsync(ct);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(options.Timeout);
            try
            {
                NetworkStream stream = await EnsureConnectedAsync(timeoutCts.Token);
                return await ExchangeAsync(stream, unitId, pdu, timeoutCts.Token);
            }
            catch (Exception ex) when (
                ex is OperationCanceledException or IOException or SocketException
                && timeoutCts.IsCancellationRequested && !ct.IsCancellationRequested)
            {
                // The timeout fired, not the caller's token.
                Disconnect();
                throw new TimeoutException(
                    $"Modbus request to {options.Host}:{options.Port} timed out after {options.Timeout.TotalMilliseconds:F0} ms.", ex);
            }
            catch (Exception ex) when (
                ex is IOException or SocketException or TimeoutException or ModbusProtocolException or OperationCanceledException)
            {
                // The stream may be half-read or the peer gone; the next call reconnects.
                Disconnect();
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<NetworkStream> EnsureConnectedAsync(CancellationToken ct)
    {
        if (_stream is not null)
        {
            return _stream;
        }

        var tcp = new TcpClient { NoDelay = true };
        try
        {
            await tcp.ConnectAsync(options.Host, options.Port, ct);
        }
        catch
        {
            tcp.Dispose();
            throw;
        }

        _tcp = tcp;
        _stream = tcp.GetStream();
        return _stream;
    }

    private async Task<byte[]> ExchangeAsync(NetworkStream stream, byte unitId, byte[] pdu, CancellationToken ct)
    {
        ushort transactionId = unchecked(++_transactionId);

        var request = new byte[MbapHeader.Size + pdu.Length];
        new MbapHeader(transactionId, 0, (ushort)(1 + pdu.Length), unitId).WriteTo(request);
        pdu.CopyTo(request, MbapHeader.Size);
        await stream.WriteAsync(request, ct);

        var headerBytes = new byte[MbapHeader.Size];
        await stream.ReadExactlyAsync(headerBytes, ct);
        MbapHeader header = MbapHeader.Parse(headerBytes);

        if (header.Length > MaxMbapLength)
        {
            throw new ModbusProtocolException($"MBAP length {header.Length} exceeds the maximum of {MaxMbapLength}.");
        }

        if (header.TransactionId != transactionId)
        {
            throw new ModbusProtocolException(
                $"Transaction id mismatch: expected {transactionId} but received {header.TransactionId}.");
        }

        if (header.UnitId != unitId)
        {
            throw new ModbusProtocolException($"Unit id mismatch: expected {unitId} but received {header.UnitId}.");
        }

        var response = new byte[header.Length - 1];
        await stream.ReadExactlyAsync(response, ct);
        return response;
    }

    private void Disconnect()
    {
        _stream?.Dispose();
        _tcp?.Dispose();
        _stream = null;
        _tcp = null;
    }
}
