using NetPub.Contracts.Messaging;

namespace NetPub.Contracts.Tests.Stubs;

public record SampleMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload>(Id, Source, Payload);

public record SamplePayload
{
    public string Content { get; set; } = string.Empty;
}

/// <summary>
/// A message whose subscriber answers with a <see cref="SampleResult"/>.
/// </summary>
public record SampleRequestMessage(
    string Id,
    string Source,
    SamplePayload Payload)
    : Message<SamplePayload, SampleResult>(Id, Source, Payload);

public sealed record SampleResult(string Content);
