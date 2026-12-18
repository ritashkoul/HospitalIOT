using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Options;
using MQTTnet;
using TelemetryWorker.Telemetry;

namespace TelemetryWorker.Mqtt;

public sealed class MqttTelemetrySubscriber(
    IOptions<MqttOptions> options,
    ITelemetryMessageHandler messageHandler,
    TimeProvider timeProvider,
    ILogger<MqttTelemetrySubscriber> logger) : BackgroundService
{
    private readonly MqttOptions m_Options = options.Value;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var hospitalCa = X509CertificateLoader.LoadCertificateFromFile(m_Options.CaCertificatePath);
        using var clientCertificate = MqttConnectionOptionsFactory.LoadClientCertificate(m_Options);
        var connectionOptions = MqttConnectionOptionsFactory.Create(m_Options, hospitalCa, clientCertificate);

        using var client = new MqttClientFactory().CreateMqttClient();
        client.ApplicationMessageReceivedAsync += args => OnMessageReceivedAsync(args, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunSessionAsync(client, connectionOptions, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning("MQTT connection to {Host}:{Port} failed: {Reason}", m_Options.Host, m_Options.Port, ex.Message);
            }

            await DelayBeforeReconnectAsync(stoppingToken);
        }

        if (client.IsConnected)
        {
            await client.DisconnectAsync();
        }
    }

    private async Task RunSessionAsync(IMqttClient client, MqttClientOptions connectionOptions, CancellationToken stoppingToken)
    {
        var disconnected = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Task OnDisconnected(MqttClientDisconnectedEventArgs args)
        {
            disconnected.TrySetResult();
            return Task.CompletedTask;
        }

        client.DisconnectedAsync += OnDisconnected;
        try
        {
            await client.ConnectAsync(connectionOptions, stoppingToken);
            await SubscribeAsync(client, stoppingToken);
            logger.LogInformation("Connected to {Host}:{Port} as {ClientId}, listening on {TopicFilter}",
                m_Options.Host, m_Options.Port, m_Options.ClientId, m_Options.TopicFilter);

            await disconnected.Task.WaitAsync(stoppingToken);
            logger.LogWarning("Disconnected from the MQTT broker");
        }
        finally
        {
            client.DisconnectedAsync -= OnDisconnected;
        }
    }

    private async Task SubscribeAsync(IMqttClient client, CancellationToken stoppingToken)
    {
        var subscribeOptions = new MqttClientSubscribeOptionsBuilder()
            .WithTopicFilter(m_Options.TopicFilter)
            .Build();

        var result = await client.SubscribeAsync(subscribeOptions, stoppingToken);
        var resultCode = result.Items.Single().ResultCode;

        if (resultCode > MqttClientSubscribeResultCode.GrantedQoS2)
        {
            throw new InvalidOperationException($"The broker refused the subscription to {m_Options.TopicFilter}: {resultCode}");
        }
    }

    private async Task OnMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs args, CancellationToken stoppingToken)
    {
        var topic = args.ApplicationMessage.Topic;
        var message = TelemetryMessage.FromTopic(topic, args.ApplicationMessage.ConvertPayloadToString(), timeProvider.GetUtcNow());

        if (message is null)
        {
            logger.LogWarning("Ignored a message on unexpected topic {Topic}", topic);
            return;
        }

        try
        {
            await messageHandler.HandleAsync(message, stoppingToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Handling telemetry from {DeviceId} failed", message.DeviceId);
        }
    }

    private async Task DelayBeforeReconnectAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(m_Options.ReconnectDelaySeconds), timeProvider, stoppingToken);
        }
        catch (OperationCanceledException)
        {
        }
    }
}
