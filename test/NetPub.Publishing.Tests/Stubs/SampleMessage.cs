using NetPub.Contracts.Messaging;

namespace NetPub.Publishing.Tests.Stubs;

public record SampleMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload>(Id, Source, Payload);

public record TopicSampleMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload>(Id, Source, Payload);

public record SampleRequestMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload, string>(Id, Source, Payload);

public record OtherRequestMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload, int>(Id, Source, Payload);

public record SamplePayload
{
    public string Content { get; set; } = string.Empty;
}
