using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

public record InMemorySampleMessage(
    string Id,
    string Source,
    InMemorySamplePayload Payload)
    : Message<InMemorySamplePayload>(Id, Source, Payload);

public record InMemorySamplePayload;

[HandlesMessage<InMemorySampleMessage>]
[Provider(MessagingProvider.InMemory)]
public sealed partial class GeneratedInMemorySubscriber
{
    public ValueTask HandleAsync(
        InMemorySampleMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}
