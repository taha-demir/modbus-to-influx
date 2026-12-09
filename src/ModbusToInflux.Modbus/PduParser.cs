using System.Buffers.Binary;

namespace ModbusToInflux.Modbus;

/// <summary>Parses response PDUs and turns Modbus exception responses into <see cref="ModbusException"/>.</summary>
internal static class PduParser
{
    public static bool[] ParseBits(ReadOnlySpan<byte> pdu, ModbusFunctionCode expected, ushort quantity)
    {
        ReadOnlySpan<byte> data = ReadPayload(pdu, expected, (quantity + 7) / 8);

        var bits = new bool[quantity];
        for (int i = 0; i < quantity; i++)
        {
            bits[i] = (data[i / 8] & (1 << (i % 8))) != 0; // LSB-first packing
        }

        return bits;
    }

    public static ushort[] ParseRegisters(ReadOnlySpan<byte> pdu, ModbusFunctionCode expected, ushort quantity)
    {
        ReadOnlySpan<byte> data = ReadPayload(pdu, expected, quantity * 2);

        var registers = new ushort[quantity];
        for (int i = 0; i < quantity; i++)
        {
            registers[i] = BinaryPrimitives.ReadUInt16BigEndian(data.Slice(i * 2, 2));
        }

        return registers;
    }

    /// <summary>
    /// Validates the echo of a write response (function codes 5, 6, 15, 16). For function code 5 the caller
    /// passes 0xFF00 (on) or 0x0000 (off) as <paramref name="valueOrQuantity"/>.
    /// </summary>
    public static void ParseWriteResponse(ReadOnlySpan<byte> pdu, ModbusFunctionCode expected, ushort address, ushort valueOrQuantity)
    {
        ThrowIfExceptionOrUnexpected(pdu, expected);
        if (pdu.Length != 5)
        {
            throw new ModbusProtocolException($"Write response for {expected} must be 5 bytes but was {pdu.Length}.");
        }

        ushort echoedAddress = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(1, 2));
        ushort echoedValue = BinaryPrimitives.ReadUInt16BigEndian(pdu.Slice(3, 2));
        if (echoedAddress != address || echoedValue != valueOrQuantity)
        {
            throw new ModbusProtocolException(
                $"Write response for {expected} echoed address {echoedAddress} / value {echoedValue}, " +
                $"expected address {address} / value {valueOrQuantity}.");
        }
    }

    private static ReadOnlySpan<byte> ReadPayload(ReadOnlySpan<byte> pdu, ModbusFunctionCode expected, int expectedByteCount)
    {
        ThrowIfExceptionOrUnexpected(pdu, expected);
        if (pdu.Length < 2)
        {
            throw new ModbusProtocolException($"Response for {expected} is too short ({pdu.Length} bytes).");
        }

        int byteCount = pdu[1];
        if (byteCount != expectedByteCount)
        {
            throw new ModbusProtocolException($"Response for {expected} has byte count {byteCount} but {expectedByteCount} was expected.");
        }

        if (pdu.Length != 2 + byteCount)
        {
            throw new ModbusProtocolException($"Response for {expected} is {pdu.Length} bytes but byte count {byteCount} implies {2 + byteCount}.");
        }

        return pdu.Slice(2, byteCount);
    }

    private static void ThrowIfExceptionOrUnexpected(ReadOnlySpan<byte> pdu, ModbusFunctionCode expected)
    {
        if (pdu.IsEmpty)
        {
            throw new ModbusProtocolException($"Empty response PDU for {expected}.");
        }

        byte fc = pdu[0];
        if (fc == ((byte)expected | 0x80))
        {
            if (pdu.Length != 2)
            {
                throw new ModbusProtocolException($"Exception response for {expected} must be 2 bytes but was {pdu.Length}.");
            }

            throw new ModbusException(expected, (ModbusExceptionCode)pdu[1]);
        }

        if (fc != (byte)expected)
        {
            throw new ModbusProtocolException($"Unexpected function code 0x{fc:X2} in response to {expected}.");
        }
    }
}
