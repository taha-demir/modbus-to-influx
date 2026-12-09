using ModbusToInflux.Collector.Configuration;
using ModbusToInflux.Collector.Decoding;

namespace ModbusToInflux.Collector.Tests;

public class RegisterDecoderTests
{
    [Theory]
    [InlineData(new ushort[] { 0xFF38 }, RegisterDataType.Int16, WordOrder.HighWordFirst, -200)]
    [InlineData(new ushort[] { 0xFF38 }, RegisterDataType.UInt16, WordOrder.HighWordFirst, 65336)]
    [InlineData(new ushort[] { 0x0001, 0x0000 }, RegisterDataType.UInt32, WordOrder.HighWordFirst, 65536)]
    [InlineData(new ushort[] { 0x0001, 0x0000 }, RegisterDataType.UInt32, WordOrder.LowWordFirst, 1)]
    [InlineData(new ushort[] { 0xFFFF, 0xFFFE }, RegisterDataType.Int32, WordOrder.HighWordFirst, -2)]
    [InlineData(new ushort[] { 0x41C8, 0x0000 }, RegisterDataType.Float32, WordOrder.HighWordFirst, 25.0)]
    [InlineData(new ushort[] { 0x0000, 0x41C8 }, RegisterDataType.Float32, WordOrder.LowWordFirst, 25.0)]
    [InlineData(new ushort[] { 0 }, RegisterDataType.Bool, WordOrder.HighWordFirst, 0.0)]
    [InlineData(new ushort[] { 1 }, RegisterDataType.Bool, WordOrder.HighWordFirst, 1.0)]
    public void Decode_ReturnsExpected(ushort[] regs, RegisterDataType t, WordOrder o, double expected)
        => Assert.Equal(expected, RegisterDecoder.Decode(regs, t, o), 6);

    [Theory]
    [InlineData(RegisterDataType.Bool, 1)]
    [InlineData(RegisterDataType.Int16, 1)]
    [InlineData(RegisterDataType.UInt16, 1)]
    [InlineData(RegisterDataType.Int32, 2)]
    [InlineData(RegisterDataType.UInt32, 2)]
    [InlineData(RegisterDataType.Float32, 2)]
    public void RegisterCount_ReturnsExpected(RegisterDataType t, int expected)
        => Assert.Equal(expected, RegisterDecoder.RegisterCount(t));

    [Fact]
    public void Decode_WrongLength_Throws()
        => Assert.Throws<ArgumentException>(() =>
            RegisterDecoder.Decode(new ushort[] { 1 }, RegisterDataType.Float32, WordOrder.HighWordFirst));
}
