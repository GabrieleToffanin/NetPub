using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Is handled by the in-memory provider and therefore does not declare an Azure Service Bus
/// entity.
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
[Transport(Transport.Memory)]
[Provider(MessagingProvider.InMemory)]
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
