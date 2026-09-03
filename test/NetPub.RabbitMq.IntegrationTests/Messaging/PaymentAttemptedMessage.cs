using NetPub.Contracts.Messaging;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Handled by a subscriber with a <c>[Retry]</c> policy; the payload drives how many attempts fail.
/// </summary>
[Provider(MessagingProvider.RabbitMq)]
public record PaymentAttemptedMessage(
    string Id,
    string Source,
    PaymentAttemptedPayload Payload)
    : Message<PaymentAttemptedPayload>(Id, Source, Payload);

public record PaymentAttemptedPayload
{
    public int FailuresBeforeSuccess { get; set; }
}