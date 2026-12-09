namespace ModbusToInflux.Modbus.Tests;

public class MbapHeaderTests
{
    [Fact]
    public void Header_RoundTrips()
    {
        var h = new MbapHeader(0x0001, 0, 6, 0x11);
        var buf = new byte[7]; h.WriteTo(buf);
        Assert.Equal(new byte[] { 0x00, 0x01, 0x00, 0x00, 0x00, 0x06, 0x11 }, buf);
        Assert.Equal(h, MbapHeader.Parse(buf));
    }

    [Fact]
    public void Header_NonZeroProtocolId_Throws()
        => Assert.Throws<ModbusProtocolException>(() => MbapHeader.Parse(new byte[] { 0, 1, 0, 1, 0, 6, 1 }));
}
