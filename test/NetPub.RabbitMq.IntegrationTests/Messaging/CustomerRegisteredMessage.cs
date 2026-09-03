using NetPub.Contracts.Messaging;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Routed through a fanout exchange with an explicit configuration class and consumed by two
/// different subscribers sharing a single subscription queue.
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