using Microsoft.Extensions.Options;
using ModbusToInflux.Collector.Decoding;

namespace ModbusToInflux.Collector.Configuration;

/// <summary>Collector ayarlarını doğrular ve tüm hataları birlikte raporlar.</summary>
public sealed class CollectorOptionsValidator : IValidateOptions<CollectorOptions>
{
    /// <summary>Ayarları doğrular.</summary>
    public ValidateOptionsResult Validate(string? name, CollectorOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.Influx.Url))
        {
            errors.Add("Influx Url must not be empty.");
        }
        if (string.IsNullOrWhiteSpace(options.Influx.Token))
        {
            errors.Add("Influx Token must not be empty.");
        }
        if (string.IsNullOrWhiteSpace(options.Influx.Org))
        {
            errors.Add("Influx Org must not be empty.");
        }
        if (string.IsNullOrWhiteSpace(options.Influx.Bucket))
        {
            errors.Add("Influx Bucket must not be empty.");
        }

        if (options.Devices.Count == 0)
        {
            errors.Add("At least one device must be configured.");
        }

        var deviceNames = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < options.Devices.Count; i++)
        {
            var device = options.Devices[i];
            var label = string.IsNullOrWhiteSpace(device.Name) ? $"Device #{i}" : $"Device '{device.Name}'";

            if (string.IsNullOrWhiteSpace(device.Name))
            {
                errors.Add($"{label}: Name must not be empty.");
            }
            else if (!deviceNames.Add(device.Name))
            {
                errors.Add($"{label}: duplicate device name.");
            }

            ValidateDevice(device, label, errors);
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }

    private static void ValidateDevice(DeviceOptions device, string label, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(device.Host))
        {
            errors.Add($"{label}: Host must not be empty.");
        }
        if (device.Port is < 1 or > 65535)
        {
            errors.Add($"{label}: Port {device.Port} must be between 1 and 65535.");
        }
        if (device.PollIntervalMs < 100)
        {
            errors.Add($"{label}: PollIntervalMs {device.PollIntervalMs} must be at least 100.");
        }
        if (device.TimeoutMs < 100)
        {
            errors.Add($"{label}: TimeoutMs {device.TimeoutMs} must be at least 100.");
        }

        var registerNames = new HashSet<string>(StringComparer.Ordinal);
        for (var j = 0; j < device.Registers.Count; j++)
        {
            var reg = device.Registers[j];
            var regLabel = string.IsNullOrWhiteSpace(reg.Name)
                ? $"{label}, register #{j}"
                : $"{label}, register '{reg.Name}'";

            if (string.IsNullOrWhiteSpace(reg.Name))
            {
                errors.Add($"{regLabel}: Name must not be empty.");
            }
            else if (!registerNames.Add(reg.Name))
            {
                errors.Add($"{regLabel}: duplicate register name.");
            }

            var isBitArea = reg.Area is RegisterArea.Coil or RegisterArea.DiscreteInput;
            if (isBitArea && reg.DataType != RegisterDataType.Bool)
            {
                errors.Add($"{regLabel}: area {reg.Area} only supports data type Bool, got {reg.DataType}.");
            }
            if (!isBitArea && reg.DataType == RegisterDataType.Bool)
            {
                errors.Add($"{regLabel}: area {reg.Area} does not support data type Bool.");
            }

            var count = RegisterDecoder.RegisterCount(reg.DataType);
            if (reg.Address + count - 1 > 65535)
            {
                errors.Add($"{regLabel}: address {reg.Address} with {count} register(s) exceeds 65535.");
            }
            if (reg.Scale == 0)
            {
                errors.Add($"{regLabel}: Scale must not be 0.");
            }
        }
    }
}
