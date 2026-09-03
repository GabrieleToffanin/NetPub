using NetPub.Contracts.Messaging;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Routed through a queue whose name and options come from an explicit
/// <c>[QueueConfiguration&lt;T&gt;]</c> class. The provider is declared once on the message and
/// inherited by its subscriber and configuration.
/// </summary>
[Provider(MessagingProvider.RabbitMq)]
public record OrderCreatedMessage(
    string Id,
    string Source,
    OrderCreatedPayload Payload)
    : Message<OrderCreatedPayload>(Id, Source, Payload);

public record OrderCreatedPayload
{
    public string OrderNumber { get; set; } = string.Empty;

    public decimal Total { get; set; }
}