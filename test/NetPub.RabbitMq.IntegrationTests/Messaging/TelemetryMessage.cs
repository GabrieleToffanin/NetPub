using NetPub.Contracts.Messaging;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Publish-only exchange declared on the message itself: nobody subscribes to it.
/// </summary>
[Transport(Transport.Topic)]
[Provider(MessagingProvider.RabbitMq)]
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