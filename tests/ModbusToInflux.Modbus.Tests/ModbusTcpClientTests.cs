using System.Buffers.Binary;
using System.Diagnostics;

namespace ModbusToInflux.Modbus.Tests;

public class ModbusTcpClientTests
{
    private static readonly byte[] SpecResponsePdu = [0x03, 0x06, 0x02, 0x2B, 0x00, 0x00, 0x00, 0x64];

    private static ModbusTcpClient CreateClient(FakeModbusServer server, TimeSpan? timeout = null)
        => new(new ModbusTcpClientOptions("127.0.0.1", server.Port) { Timeout = timeout ?? TimeSpan.FromSeconds(3) });

    [Fact]
    public async Task ReadHoldingRegisters_ResponseInFragments_ReturnsValues()
    {
        await using var server = new FakeModbusServer(request =>
        {
            byte[] frame = FakeModbusServer.BuildResponse(request, SpecResponsePdu);
            return [frame[..3], frame[3..8], frame[8..]];
        });
        await using var client = CreateClient(server);

        ushort[] values = await client.ReadHoldingRegistersAsync(1, 0x006B, 3);

        Assert.Equal(new ushort[] { 0x022B, 0x0000, 0x0064 }, values);
    }

    [Fact]
    public async Task ExceptionResponse_ThrowsModbusException_AndKeepsConnection()
    {
        int calls = 0;
        await using var server = new FakeModbusServer(request =>
            [FakeModbusServer.BuildResponse(request, Interlocked.Increment(ref calls) == 1 ? [0x83, 0x02] : SpecResponsePdu)]);
        await using var client = CreateClient(server);

        var ex = await Assert.ThrowsAsync<ModbusException>(() => client.ReadHoldingRegistersAsync(1, 0, 3));
        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, ex.Code);

        ushort[] values = await client.ReadHoldingRegistersAsync(1, 0, 3);
        Assert.Equal(3, values.Length);
        Assert.Equal(1, server.AcceptedConnections);
    }

    [Fact]
    public async Task TransactionIdMismatch_ThrowsProtocolException()
    {
        await using var server = new FakeModbusServer(request =>
            [FakeModbusServer.BuildResponse(request, SpecResponsePdu, transactionIdOffset: 1)]);
        await using var client = CreateClient(server);

        await Assert.ThrowsAsync<ModbusProtocolException>(() => client.ReadHoldingRegistersAsync(1, 0, 3));
    }

    [Fact]
    public async Task NoResponse_ThrowsTimeoutException()
    {
        await using var server = new FakeModbusServer(_ => []);
        await using var client = CreateClient(server, TimeSpan.FromMilliseconds(200));

        var stopwatch = Stopwatch.StartNew();
        await Assert.ThrowsAsync<TimeoutException>(() => client.ReadHoldingRegistersAsync(1, 0, 3));
        stopwatch.Stop();

        Assert.True(stopwatch.Elapsed < TimeSpan.FromSeconds(2), $"Took {stopwatch.Elapsed}.");
    }

    [Fact]
    public async Task Reconnects_AfterServerClosesConnection()
    {
        await using var server = new FakeModbusServer(request => [FakeModbusServer.BuildResponse(request, SpecResponsePdu)])
        {
            CloseOnNextRequest = true,
        };
        await using var client = CreateClient(server);

        await Assert.ThrowsAnyAsync<IOException>(() => client.ReadHoldingRegistersAsync(1, 0, 3));

        ushort[] values = await client.ReadHoldingRegistersAsync(1, 0, 3);
        Assert.Equal(3, values.Length);
        Assert.Equal(2, server.AcceptedConnections);
    }

    [Fact]
    public async Task ConcurrentCalls_AreSerialized()
    {
        await using var server = new FakeModbusServer(request =>
        {
            byte[] pdu = FakeModbusServer.PduOf(request);
            ushort start = BinaryPrimitives.ReadUInt16BigEndian(pdu.AsSpan(1));
            return [FakeModbusServer.BuildResponse(request, [0x03, 0x02, (byte)(start >> 8), (byte)start])];
        });
        await using var client = CreateClient(server);

        ushort[][] results = await Task.WhenAll(
            Enumerable.Range(0, 10).Select(i => client.ReadHoldingRegistersAsync(1, (ushort)(i * 100), 1)));

        for (int i = 0; i < 10; i++)
        {
            Assert.Equal(new[] { (ushort)(i * 100) }, results[i]);
        }

        Assert.Equal(1, server.AcceptedConnections);
    }

    [Fact]
    public async Task WriteMultipleRegisters_SendsExpectedFrame()
    {
        byte[]? seenPdu = null;
        await using var server = new FakeModbusServer(request =>
        {
            seenPdu = FakeModbusServer.PduOf(request);
            return [FakeModbusServer.BuildResponse(request, [0x10, 0x00, 0x01, 0x00, 0x02])];
        });
        await using var client = CreateClient(server);

        await client.WriteMultipleRegistersAsync(1, 0x0001, new ushort[] { 0x000A, 0x0102 });

        Assert.Equal(new byte[] { 0x10, 0x00, 0x01, 0x00, 0x02, 0x04, 0x00, 0x0A, 0x01, 0x02 }, seenPdu);
    }
}
