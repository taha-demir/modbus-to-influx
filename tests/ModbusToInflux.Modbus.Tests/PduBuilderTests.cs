namespace ModbusToInflux.Modbus.Tests;

public class PduBuilderTests
{
    [Fact]
    public void ReadHoldingRegisters_Pdu()
        => Assert.Equal(new byte[] { 0x03, 0x00, 0x6B, 0x00, 0x03 }, PduBuilder.Read(ModbusFunctionCode.ReadHoldingRegisters, 0x006B, 3));

    [Fact]
    public void ReadCoils_Pdu()
        => Assert.Equal(new byte[] { 0x01, 0x00, 0x13, 0x00, 0x13 }, PduBuilder.Read(ModbusFunctionCode.ReadCoils, 0x0013, 19));

    [Fact]
    public void WriteSingleCoil_On_Pdu()
        => Assert.Equal(new byte[] { 0x05, 0x00, 0xAC, 0xFF, 0x00 }, PduBuilder.WriteSingleCoil(0x00AC, true));

    [Fact]
    public void WriteMultipleCoils_Pdu()   // 10 coils: 1,0,1,1,0,0,1,1, 1,0 -> CD 01
        => Assert.Equal(new byte[] { 0x0F, 0x00, 0x13, 0x00, 0x0A, 0x02, 0xCD, 0x01 },
            PduBuilder.WriteMultipleCoils(0x0013, new[] { true, false, true, true, false, false, true, true, true, false }));

    [Fact]
    public void WriteMultipleRegisters_Pdu()
        => Assert.Equal(new byte[] { 0x10, 0x00, 0x01, 0x00, 0x02, 0x04, 0x00, 0x0A, 0x01, 0x02 },
            PduBuilder.WriteMultipleRegisters(0x0001, new ushort[] { 0x000A, 0x0102 }));

    [Theory]
    [InlineData(ModbusFunctionCode.ReadHoldingRegisters, 0)]
    [InlineData(ModbusFunctionCode.ReadHoldingRegisters, 126)]
    [InlineData(ModbusFunctionCode.ReadCoils, 2001)]
    public void ReadRequest_QuantityOutOfRange_Throws(ModbusFunctionCode fc, int qty)
        => Assert.Throws<ArgumentOutOfRangeException>(() => PduBuilder.Read(fc, 0, (ushort)qty));
}
