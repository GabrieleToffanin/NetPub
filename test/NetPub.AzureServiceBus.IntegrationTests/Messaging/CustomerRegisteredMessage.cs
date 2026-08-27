using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

/// <summary>
/// Routed through a topic with an explicit configuration class and consumed by two different
/// subscribers sharing a single subscription.
/// </summary>
public record CustomerRegisteredMessage(
    string Id,
    string Source,
    CustomerRegisteredPayload Payload)
    : Message<CustomerRegisteredPayload>(Id, Source, Payload);

public record CustomerRegisteredPayload
{
    public string CustomerId { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;
}
