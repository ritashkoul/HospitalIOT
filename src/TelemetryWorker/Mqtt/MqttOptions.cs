using System.ComponentModel.DataAnnotations;

namespace TelemetryWorker.Mqtt;

public sealed class MqttOptions
{
    public const string SectionName = "Mqtt";

    [Required] public string Host { get; set; } = string.Empty;
    [Range(1, 65535)] public int Port { get; set; } = 8883;
    [Required] public string ClientId { get; set; } = string.Empty;
    [Required] public string TopicFilter { get; set; } = string.Empty;

    [Required] public string CaCertificatePath { get; set; } = string.Empty;
    [Required] public string ClientCertificatePath { get; set; } = string.Empty;
    [Required] public string ClientKeyPath { get; set; } = string.Empty;

    [Range(1, 300)] public int ReconnectDelaySeconds { get; set; } = 5;
}
