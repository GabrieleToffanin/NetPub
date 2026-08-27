using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Publish only message: the topic is declared on the message itself, so it is created even
/// though no subscriber consumes it.
/// </summary>
[Transport(Transport.Topic)]
public record TelemetryMessage(
    string Id,
    string Source,
    TelemetryPayload Payload)
    : Message<TelemetryPayload>(Id, Source, Payload);

public record TelemetryPayload
{
    public string Metric { get; set; } = string.Empty;

    public double Value { get; set; }
}
