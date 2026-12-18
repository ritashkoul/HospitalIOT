namespace TelemetryWorker.Telemetry;

public sealed class LoggingTelemetryMessageHandler(ILogger<LoggingTelemetryMessageHandler> logger) : ITelemetryMessageHandler
{
    public Task HandleAsync(TelemetryMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation("Telemetry from {DeviceId}: {Payload}", message.DeviceId, message.Payload);
        return Task.CompletedTask;
    }
}
