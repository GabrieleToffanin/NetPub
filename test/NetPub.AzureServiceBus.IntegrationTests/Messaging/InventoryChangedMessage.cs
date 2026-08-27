using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Has no configuration class at all: the queue is inferred from the transport declared by
/// <see cref="InventoryChangedSubscriber"/> and is named after the message type.
/// </summary>
public record InventoryChangedMessage(
    string Id,
    string Source,
    InventoryChangedPayload Payload)
    : Message<InventoryChangedPayload>(Id, Source, Payload);

public record InventoryChangedPayload
{
    public string Sku { get; set; } = string.Empty;

    public int Quantity { get; set; }
}

[HandlesMessage<InventoryChangedMessage>]
[Transport(Transport.Queue)]
[Provider(MessagingProvider.AzureServiceBus)]
public sealed partial class InventoryChangedSubscriber(MessageRecorder recorder)
{
    public ValueTask HandleAsync(
        InventoryChangedMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(InventoryChangedSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}
