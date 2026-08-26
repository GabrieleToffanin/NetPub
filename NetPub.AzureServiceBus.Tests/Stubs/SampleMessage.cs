using NetPub.Contracts.Messaging;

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