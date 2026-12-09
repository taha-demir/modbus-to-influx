namespace ModbusToInflux.Modbus;

/// <summary>Thrown when a response violates the Modbus protocol (bad framing, mismatched ids, wrong lengths).</summary>
public class ModbusProtocolException(string message) : Exception(message);
