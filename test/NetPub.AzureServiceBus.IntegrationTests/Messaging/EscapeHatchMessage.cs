using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Carries no NetPub attribute at all, so the generator ignores it. It is only registered
/// through the escape hatch overload of <c>AddNetPub</c>.
/// </summary>
public record EscapeHatchMessage(
    string Id,
    string Source,
    EscapeHatchPayload Payload)
    : Message<EscapeHatchPayload>(Id, Source, Payload);

public record EscapeHatchPayload
{
    public string Content { get; set; } = string.Empty;
}
