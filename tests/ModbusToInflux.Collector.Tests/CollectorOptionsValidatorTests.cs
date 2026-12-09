using Microsoft.Extensions.Options;
using ModbusToInflux.Collector.Configuration;

namespace ModbusToInflux.Collector.Tests;

public class CollectorOptionsValidatorTests
{
    private static CollectorOptions Valid() => new()
    {
        Influx = new InfluxOptions { Url = "http://localhost:8086", Token = "tok", Org = "demo", Bucket = "modbus" },
        Devices =
        [
            new DeviceOptions
            {
                Name = "plc1",
                Host = "localhost",
                Port = 5020,
                Registers =
                [
                    new RegisterOptions { Name = "temperature", Area = RegisterArea.HoldingRegister, Address = 0, DataType = RegisterDataType.Int16, Scale = 0.1 },
                    new RegisterOptions { Name = "flow_rate", Area = RegisterArea.HoldingRegister, Address = 2, DataType = RegisterDataType.Float32 },
                    new RegisterOptions { Name = "pump_running", Area = RegisterArea.Coil, Address = 0, DataType = RegisterDataType.Bool },
                ],
            },
        ],
    };

    private static ValidateOptionsResult Validate(CollectorOptions o)
        => new CollectorOptionsValidator().Validate(null, o);

    private static void AssertFails(ValidateOptionsResult r, string keyword)
    {
        Assert.True(r.Failed);
        Assert.Contains(keyword, r.FailureMessage);
    }

    [Fact]
    public void ValidConfig_Succeeds() => Assert.True(Validate(Valid()).Succeeded);

    [Fact]
    public void Coil_WithInt16_Fails()
    {
        var o = Valid();
        o.Devices[0].Registers[2].DataType = RegisterDataType.Int16;
        AssertFails(Validate(o), "pump_running");
    }

    [Fact]
    public void HoldingRegister_WithBool_Fails()
    {
        var o = Valid();
        o.Devices[0].Registers[0].DataType = RegisterDataType.Bool;
        AssertFails(Validate(o), "temperature");
    }

    [Fact]
    public void Address65535_WithFloat32_Fails()
    {
        var o = Valid();
        o.Devices[0].Registers[1].Address = 65535;
        AssertFails(Validate(o), "flow_rate");
    }

    [Fact]
    public void DuplicateRegisterName_Fails()
    {
        var o = Valid();
        o.Devices[0].Registers[1].Name = "temperature";
        AssertFails(Validate(o), "temperature");
    }

    [Fact]
    public void EmptyDeviceList_Fails()
    {
        var o = Valid();
        o.Devices.Clear();
        AssertFails(Validate(o), "device");
    }

    [Fact]
    public void PollIntervalTooSmall_Fails()
    {
        var o = Valid();
        o.Devices[0].PollIntervalMs = 50;
        AssertFails(Validate(o), "plc1");
    }

    [Fact]
    public void EmptyToken_Fails()
    {
        var o = Valid();
        o.Influx.Token = "";
        AssertFails(Validate(o), "Token");
    }

    [Fact]
    public void DuplicateDeviceName_Fails()
    {
        var o = Valid();
        o.Devices.Add(new DeviceOptions { Name = "plc1", Host = "other" });
        AssertFails(Validate(o), "plc1");
    }

    [Fact]
    public void EmptyHost_Fails()
    {
        var o = Valid();
        o.Devices[0].Host = "";
        AssertFails(Validate(o), "plc1");
    }

    [Fact]
    public void PortZero_Fails()
    {
        var o = Valid();
        o.Devices[0].Port = 0;
        AssertFails(Validate(o), "plc1");
    }

    [Fact]
    public void TimeoutTooSmall_Fails()
    {
        var o = Valid();
        o.Devices[0].TimeoutMs = 50;
        AssertFails(Validate(o), "plc1");
    }

    [Fact]
    public void ScaleZero_Fails()
    {
        var o = Valid();
        o.Devices[0].Registers[0].Scale = 0;
        AssertFails(Validate(o), "temperature");
    }
}
