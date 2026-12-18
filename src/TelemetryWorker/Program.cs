using TelemetryWorker.Mqtt;
using TelemetryWorker.Telemetry;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddOptions<MqttOptions>()
    .BindConfiguration(MqttOptions.SectionName)
    .ValidateDataAnnotations()
    .ValidateOnStart()
    .PostConfigure<IHostEnvironment>((options, environment) =>
    {
        options.CaCertificatePath = Path.GetFullPath(options.CaCertificatePath, environment.ContentRootPath);
        options.ClientCertificatePath = Path.GetFullPath(options.ClientCertificatePath, environment.ContentRootPath);
        options.ClientKeyPath = Path.GetFullPath(options.ClientKeyPath, environment.ContentRootPath);
    });

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITelemetryMessageHandler, LoggingTelemetryMessageHandler>();
builder.Services.AddHostedService<MqttTelemetrySubscriber>();

builder.Build().Run();
