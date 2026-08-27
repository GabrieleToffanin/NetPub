using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

public record TopicSampleMessage(
    string Id,
    string Source,
    TopicSamplePayload Payload)
    : Message<TopicSamplePayload>(Id, Source, Payload);

public record TopicSamplePayload
{
    public string Content { get; set; } = string.Empty;
}
