namespace ModbusToInflux.Modbus.Tests;

public class PduParserTests
{
    [Fact]
    public void ParseRegisters_SpecExample()
        => Assert.Equal(new ushort[] { 0x022B, 0x0000, 0x0064 },
            PduParser.ParseRegisters(new byte[] { 0x03, 0x06, 0x02, 0x2B, 0x00, 0x00, 0x00, 0x64 }, ModbusFunctionCode.ReadHoldingRegisters, 3));

    [Fact]
    public void ParseBits_SpecExample()   // 19 coils, CD 6B 05
    {
        var bits = PduParser.ParseBits(new byte[] { 0x01, 0x03, 0xCD, 0x6B, 0x05 }, ModbusFunctionCode.ReadCoils, 19);
        Assert.Equal(19, bits.Length);
        Assert.Equal(new[] { true, false, true, true, false, false, true, true }, bits[..8]);
        Assert.Equal(new[] { true, false, true }, bits[16..]);
    }

    [Fact]
    public void ExceptionResponse_ThrowsModbusException()
    {
        var ex = Assert.Throws<ModbusException>(() => PduParser.ParseRegisters(new byte[] { 0x83, 0x02 }, ModbusFunctionCode.ReadHoldingRegisters, 1));
        Assert.Equal(ModbusExceptionCode.IllegalDataAddress, ex.Code);
        Assert.Equal(ModbusFunctionCode.ReadHoldingRegisters, ex.Function);
        Assert.Equal("Modbus exception IllegalDataAddress (0x02) for ReadHoldingRegisters", ex.Message);
    }

    [Fact]
    public void ByteCountMismatch_ThrowsProtocolException()
        => Assert.Throws<ModbusProtocolException>(() => PduParser.ParseRegisters(new byte[] { 0x03, 0x04, 0, 1, 0, 2 }, ModbusFunctionCode.ReadHoldingRegisters, 3));

    [Fact]
    public void WrongFunctionCode_ThrowsProtocolException()
        => Assert.Throws<ModbusProtocolException>(() => PduParser.ParseRegisters(new byte[] { 0x04, 0x02, 0, 1 }, ModbusFunctionCode.ReadHoldingRegisters, 1));

    [Fact]
    public void WriteEcho_Mismatch_ThrowsProtocolException()
        => Assert.Throws<ModbusProtocolException>(() => PduParser.ParseWriteResponse(new byte[] { 0x06, 0, 1, 0, 9 }, ModbusFunctionCode.WriteSingleRegister, 1, 3));

    [Fact]
    public void EmptyPdu_ThrowsProtocolException()
        => Assert.Throws<ModbusProtocolException>(() => PduParser.ParseRegisters(ReadOnlySpan<byte>.Empty, ModbusFunctionCode.ReadHoldingRegisters, 1));

    [Fact]
    public void ExceptionPdu_WrongLength_ThrowsProtocolException()
        => Assert.Throws<ModbusProtocolException>(() => PduParser.ParseRegisters(new byte[] { 0x83 }, ModbusFunctionCode.ReadHoldingRegisters, 1));

    [Fact]
    public void WriteMultipleRegisters_ValidEcho_DoesNotThrow()
        => PduParser.ParseWriteResponse(new byte[] { 0x10, 0x00, 0x01, 0x00, 0x02 }, ModbusFunctionCode.WriteMultipleRegisters, 1, 2);
}
