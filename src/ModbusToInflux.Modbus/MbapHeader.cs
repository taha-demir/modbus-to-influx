using System.Buffers.Binary;

namespace ModbusToInflux.Modbus;

/// <summary>Modbus TCP için 7 baytlık MBAP header.</summary>
/// <param name="TransactionId">İstek sıra numarası; cevapta aynen geri gelir.</param>
/// <param name="ProtocolId">Modbus için her zaman 0.</param>
/// <param name="Length">Arkadan gelen bayt sayısı (unit id + PDU).</param>
/// <param name="UnitId">Hedef cihaz numarası.</param>
public readonly record struct MbapHeader(ushort TransactionId, ushort ProtocolId, ushort Length, byte UnitId)
{
    /// <summary>Header boyutu (bayt).</summary>
    public const int Size = 7;

    /// <summary>Header'ı big-endian olarak <paramref name="dest"/> içine yazar.</summary>
    public void WriteTo(Span<byte> dest)
    {
        if (dest.Length < Size)
        {
            throw new ArgumentException($"Destination must be at least {Size} bytes.", nameof(dest));
        }

        BinaryPrimitives.WriteUInt16BigEndian(dest, TransactionId);
        BinaryPrimitives.WriteUInt16BigEndian(dest[2..], ProtocolId);
        BinaryPrimitives.WriteUInt16BigEndian(dest[4..], Length);
        dest[6] = UnitId;
    }

    /// <summary>Header'ı çözer; protocol id 0 değilse veya length 2'den küçükse reddeder.</summary>
    /// <exception cref="ModbusProtocolException">Header bozuk.</exception>
    public static MbapHeader Parse(ReadOnlySpan<byte> src)
    {
        if (src.Length < Size)
        {
            throw new ModbusProtocolException($"MBAP header needs {Size} bytes but got {src.Length}.");
        }

        var header = new MbapHeader(
            BinaryPrimitives.ReadUInt16BigEndian(src),
            BinaryPrimitives.ReadUInt16BigEndian(src[2..]),
            BinaryPrimitives.ReadUInt16BigEndian(src[4..]),
            src[6]);

        if (header.ProtocolId != 0)
        {
            throw new ModbusProtocolException($"Unexpected MBAP protocol id {header.ProtocolId}.");
        }

        if (header.Length < 2)
        {
            throw new ModbusProtocolException($"Invalid MBAP length {header.Length}.");
        }

        return header;
    }
}
