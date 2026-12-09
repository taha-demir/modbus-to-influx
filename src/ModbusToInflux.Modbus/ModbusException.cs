namespace ModbusToInflux.Modbus;

/// <summary>Thrown when a response violates the Modbus protocol (bad framing, mismatched ids, wrong lengths).</summary>
public class ModbusProtocolException(string message) : Exception(message);

/// <summary>Thrown when a device answers with a valid Modbus exception response (for example, illegal data address).</summary>
public class ModbusException(ModbusFunctionCode function, ModbusExceptionCode code)
    : Exception($"Modbus exception {code} (0x{(byte)code:X2}) for {function}")
{
    /// <summary>The function code of the request that was rejected.</summary>
    public ModbusFunctionCode Function { get; } = function;

    /// <summary>The exception code reported by the device.</summary>
    public ModbusExceptionCode Code { get; } = code;
}
