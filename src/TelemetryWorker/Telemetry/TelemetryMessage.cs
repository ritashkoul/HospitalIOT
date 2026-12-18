namespace TelemetryWorker.Telemetry;

public sealed record TelemetryMessage(string DeviceId, string Topic, string Payload, DateTimeOffset ReceivedAt)
{
    // Topics look like devices/DEVICE-1019/telemetry. The broker ACL guarantees the id belongs to the sender.
    public static TelemetryMessage? FromTopic(string topic, string payload, DateTimeOffset receivedAt)
    {
        var parts = topic.Split('/');
        return parts is ["devices", var deviceId, "telemetry"] && deviceId.Length > 0
            ? new TelemetryMessage(deviceId, topic, payload, receivedAt)
            : null;
    }
}
