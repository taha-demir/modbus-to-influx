using System.Buffers.Binary;

namespace ModbusToInflux.Modbus;

/// <summary>Builds request PDUs (function code plus data). All multi-byte fields are big-endian.</summary>
internal static class PduBuilder
{
    public static byte[] Read(ModbusFunctionCode fc, ushort start, ushort quantity)
    {
        int max = fc switch
        {
            ModbusFunctionCode.ReadCoils or ModbusFunctionCode.ReadDiscreteInputs => 2000,
            ModbusFunctionCode.ReadHoldingRegisters or ModbusFunctionCode.ReadInputRegisters => 125,
            _ => throw new ArgumentOutOfRangeException(nameof(fc), fc, "Not a read function code."),
        };
        if (quantity < 1 || quantity > max)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), quantity, $"Quantity must be 1..{max}.");
        }

        var pdu = new byte[5];
        pdu[0] = (byte)fc;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), start);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), quantity);
        return pdu;
    }

    public static byte[] WriteSingleCoil(ushort address, bool value)
        => WriteSingle(ModbusFunctionCode.WriteSingleCoil, address, value ? (ushort)0xFF00 : (ushort)0x0000);

    public static byte[] WriteSingleRegister(ushort address, ushort value)
        => WriteSingle(ModbusFunctionCode.WriteSingleRegister, address, value);

    public static byte[] WriteMultipleCoils(ushort start, IReadOnlyList<bool> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count < 1 || values.Count > 1968)
        {
            throw new ArgumentOutOfRangeException(nameof(values), values.Count, "Coil count must be 1..1968.");
        }

        int byteCount = (values.Count + 7) / 8;
        var pdu = new byte[6 + byteCount];
        pdu[0] = (byte)ModbusFunctionCode.WriteMultipleCoils;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), start);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), (ushort)values.Count);
        pdu[5] = (byte)byteCount;
        for (int i = 0; i < values.Count; i++)
        {
            if (values[i])
            {
                pdu[6 + i / 8] |= (byte)(1 << (i % 8)); // LSB-first packing
            }
        }

        return pdu;
    }

    public static byte[] WriteMultipleRegisters(ushort start, IReadOnlyList<ushort> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count < 1 || values.Count > 123)
        {
            throw new ArgumentOutOfRangeException(nameof(values), values.Count, "Register count must be 1..123.");
        }

        var pdu = new byte[6 + values.Count * 2];
        pdu[0] = (byte)ModbusFunctionCode.WriteMultipleRegisters;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), start);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), (ushort)values.Count);
        pdu[5] = (byte)(values.Count * 2);
        for (int i = 0; i < values.Count; i++)
        {
            BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(6 + i * 2), values[i]);
        }

        return pdu;
    }

    private static byte[] WriteSingle(ModbusFunctionCode fc, ushort address, ushort value)
    {
        var pdu = new byte[5];
        pdu[0] = (byte)fc;
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(1), address);
        BinaryPrimitives.WriteUInt16BigEndian(pdu.AsSpan(3), value);
        return pdu;
    }
}
