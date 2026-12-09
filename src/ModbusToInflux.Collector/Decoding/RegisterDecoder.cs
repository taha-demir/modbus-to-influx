using ModbusToInflux.Collector.Configuration;

namespace ModbusToInflux.Collector.Decoding;

/// <summary>Ham register değerlerini sayıya çevirir.</summary>
public static class RegisterDecoder
{
    /// <summary>Veri tipinin kaç register kapladığını döner.</summary>
    public static int RegisterCount(RegisterDataType type) => type switch
    {
        RegisterDataType.Bool or RegisterDataType.Int16 or RegisterDataType.UInt16 => 1,
        RegisterDataType.Int32 or RegisterDataType.UInt32 or RegisterDataType.Float32 => 2,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
    };

    /// <summary>Register'ları çözer. Ölçek uygulanmaz.</summary>
    /// <exception cref="ArgumentException">Register sayısı tipe uymuyorsa.</exception>
    public static double Decode(ReadOnlySpan<ushort> registers, RegisterDataType type, WordOrder order)
    {
        var expected = RegisterCount(type);
        if (registers.Length != expected)
        {
            throw new ArgumentException(
                $"Data type {type} needs {expected} register(s), got {registers.Length}.", nameof(registers));
        }

        if (expected == 1)
        {
            var value = registers[0];
            return type switch
            {
                RegisterDataType.Bool => value == 0 ? 0.0 : 1.0,
                RegisterDataType.Int16 => (short)value,
                _ => value,
            };
        }

        var (high, low) = order == WordOrder.HighWordFirst
            ? (registers[0], registers[1])
            : (registers[1], registers[0]);
        var raw = ((uint)high << 16) | low;

        return type switch
        {
            RegisterDataType.Int32 => (int)raw,
            RegisterDataType.UInt32 => raw,
            _ => BitConverter.Int32BitsToSingle((int)raw),
        };
    }
}
