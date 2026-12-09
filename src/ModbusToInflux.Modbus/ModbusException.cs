namespace ModbusToInflux.Modbus;

/// <summary>Cevap protokole uymadığında fırlatılır (bozuk çerçeve, uyuşmayan id, yanlış uzunluk).</summary>
public class ModbusProtocolException(string message) : Exception(message);

/// <summary>Cihaz geçerli bir hata cevabı döndüğünde fırlatılır (ör. geçersiz adres).</summary>
public class ModbusException(ModbusFunctionCode function, ModbusExceptionCode code)
    : Exception($"Modbus exception {code} (0x{(byte)code:X2}) for {function}")
{
    /// <summary>Reddedilen isteğin fonksiyon kodu.</summary>
    public ModbusFunctionCode Function { get; } = function;

    /// <summary>Cihazın bildirdiği hata kodu.</summary>
    public ModbusExceptionCode Code { get; } = code;
}
