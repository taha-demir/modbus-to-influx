using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace ModbusToInflux.Modbus.Tests;

/// <summary>
/// Testler için localhost'ta çalışan sahte Modbus TCP sunucusu. Handler tam istek çerçevesini alır ve
/// gönderilecek parçaları döner; parçalar arada kısa beklemeyle gönderilir. Boş liste = cevap verme.
/// </summary>
internal sealed class FakeModbusServer : IAsyncDisposable
{
    private static readonly TimeSpan ChunkDelay = TimeSpan.FromMilliseconds(20);

    private readonly TcpListener _listener;
    private readonly Func<byte[], IEnumerable<byte[]>> _handler;
    private readonly CancellationTokenSource _cts = new();
    private readonly object _lock = new();
    private readonly List<TcpClient> _clients = [];
    private readonly List<Task> _connectionTasks = [];
    private readonly Task _acceptTask;
    private TcpClient? _current;
    private int _acceptedConnections;
    private int _closeOnNextRequest;

    public FakeModbusServer(Func<byte[], IEnumerable<byte[]>> handler)
    {
        _handler = handler;
        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();
        Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        _acceptTask = AcceptLoopAsync();
    }

    public int Port { get; }

    /// <summary>Şimdiye kadar kabul edilen bağlantı sayısı.</summary>
    public int AcceptedConnections => Volatile.Read(ref _acceptedConnections);

    /// <summary>Açıksa sunucu bir sonraki isteğe cevap vermek yerine bağlantıyı kapatır.</summary>
    public bool CloseOnNextRequest
    {
        get => Volatile.Read(ref _closeOnNextRequest) != 0;
        set => Volatile.Write(ref _closeOnNextRequest, value ? 1 : 0);
    }

    /// <summary>Son kabul edilen bağlantıyı kapatır.</summary>
    public void CloseCurrentConnection()
    {
        TcpClient? client;
        lock (_lock)
        {
            client = _current;
        }

        client?.Close();
    }

    /// <summary>İsteğin id'lerini taşıyan MBAP header ile <paramref name="pdu"/> için cevap çerçevesi üretir.</summary>
    public static byte[] BuildResponse(byte[] request, byte[] pdu, int transactionIdOffset = 0)
    {
        var frame = new byte[MbapHeader.Size + pdu.Length];
        var header = new MbapHeader(
            (ushort)(BinaryPrimitives.ReadUInt16BigEndian(request) + transactionIdOffset),
            0,
            (ushort)(pdu.Length + 1),
            request[6]);
        header.WriteTo(frame);
        pdu.CopyTo(frame, MbapHeader.Size);
        return frame;
    }

    /// <summary>İstek çerçevesinin PDU kısmı.</summary>
    public static byte[] PduOf(byte[] request) => request[MbapHeader.Size..];

    private async Task AcceptLoopAsync()
    {
        try
        {
            while (!_cts.IsCancellationRequested)
            {
                TcpClient client = await _listener.AcceptTcpClientAsync(_cts.Token);
                client.NoDelay = true;
                Interlocked.Increment(ref _acceptedConnections);
                lock (_lock)
                {
                    _clients.Add(client);
                    _current = client;
                    _connectionTasks.Add(HandleConnectionAsync(client));
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
        {
            // Shutting down.
        }
    }

    private async Task HandleConnectionAsync(TcpClient client)
    {
        try
        {
            using (client)
            {
                NetworkStream stream = client.GetStream();
                var header = new byte[MbapHeader.Size];
                while (!_cts.IsCancellationRequested)
                {
                    await stream.ReadExactlyAsync(header, _cts.Token);
                    int pduLength = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(4)) - 1;
                    var request = new byte[MbapHeader.Size + pduLength];
                    header.CopyTo(request, 0);
                    await stream.ReadExactlyAsync(request.AsMemory(MbapHeader.Size), _cts.Token);

                    if (Interlocked.Exchange(ref _closeOnNextRequest, 0) != 0)
                    {
                        return;
                    }

                    bool first = true;
                    foreach (byte[] chunk in _handler(request))
                    {
                        if (!first)
                        {
                            await Task.Delay(ChunkDelay, _cts.Token);
                        }

                        first = false;
                        await stream.WriteAsync(chunk, _cts.Token);
                        await stream.FlushAsync(_cts.Token);
                    }
                }
            }
        }
        catch (Exception ex) when (ex is OperationCanceledException or IOException or SocketException or ObjectDisposedException)
        {
            // Client went away or the server is shutting down.
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _cts.CancelAsync();
        _listener.Stop();

        Task[] connections;
        lock (_lock)
        {
            foreach (TcpClient client in _clients)
            {
                client.Close();
            }

            connections = [.. _connectionTasks];
        }

        await _acceptTask;
        await Task.WhenAll(connections);
        _cts.Dispose();
    }
}
