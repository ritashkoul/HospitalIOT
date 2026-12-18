namespace TelemetryWorker.Telemetry;

public interface ITelemetryMessageHandler
{
    Task HandleAsync(TelemetryMessage message, CancellationToken cancellationToken);
}
