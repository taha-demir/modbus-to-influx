using Microsoft.Extensions.Options;
using ModbusToInflux.Collector.Configuration;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<CollectorOptions>()
    .BindConfiguration(CollectorOptions.Section)
    .ValidateOnStart();
builder.Services.AddSingleton<IValidateOptions<CollectorOptions>, CollectorOptionsValidator>();

var host = builder.Build();
host.Run();
