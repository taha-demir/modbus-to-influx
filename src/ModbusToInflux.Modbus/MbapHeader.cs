using System.Buffers.Binary;

namespace ModbusToInflux.Modbus;

/// <summary>The 7-byte Modbus TCP application protocol (MBAP) header.</summary>
/// <param name="TransactionId">Echoed by the server to match responses to requests.</param>
/// <param name="ProtocolId">Always 0 for Modbus.</param>
/// <param name="Length">Number of following bytes: unit id plus PDU.</param>
/// <param name="UnitId">Target device (slave) identifier.</param>
public readonly record struct MbapHeader(ushort TransactionId, ushort ProtocolId, ushort Length, byte UnitId)
{
    /// <summary>Size of the encoded header in bytes.</summary>
    public const int Size = 7;

    /// <summary>Writes the header big-endian into <paramref name="dest"/>.</summary>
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

    /// <summary>Parses a header, rejecting a non-zero protocol id or a length below 2.</summary>
    /// <exception cref="ModbusProtocolException">The header is malformed.</exception>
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
