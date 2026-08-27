using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Topic inferred from the subscriber transport, without any configuration class: both the
/// topic and the subscription are named after the message type.
/// </summary>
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
[Provider(MessagingProvider.AzureServiceBus)]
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
