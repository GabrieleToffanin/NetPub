using NetPub.Contracts.Messaging;
using NetPub.AzureServiceBus.Subscribing;

namespace NetPub.AzureServiceBus.Tests.Stubs;

public record SampleMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload>(Id, Source, Payload);

public record SamplePayload
{
    public string Content { get; set; } = string.Empty;
}

public sealed class SampleSubscriber : ISubscriber<SampleMessage, SamplePayload>
{
    public ValueTask HandleAsync(
        SampleMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}