using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Exchange inferred from the subscriber transport, without any configuration class: both the
/// exchange and the subscription queue are named after the message type.
/// </summary>
[Provider(MessagingProvider.RabbitMq)]
public record AlertMessage(
    string Id,
    string Source,
    AlertPayload Payload)
    : Message<AlertPayload>(Id, Source, Payload);

public record AlertPayload
{
    public string Severity { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;
}

[HandlesMessage<AlertMessage>]
[Transport(Transport.Topic)]
public sealed partial class AlertSubscriber(MessageRecorder recorder)
{
    public ValueTask HandleAsync(
        AlertMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(AlertSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}