using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[Transport(Transport.Topic)]
public record BroadcastMessage(
    string Id,
    string Source,
    BroadcastPayload Payload)
    : Message<BroadcastPayload>(Id, Source, Payload);

public record BroadcastPayload
{
    public string Content { get; set; } = string.Empty;
}
