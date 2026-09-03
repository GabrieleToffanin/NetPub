using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

/// <summary>
/// Routes rejected deliveries to <see cref="DeadLetterQueueName"/> through the default exchange.
/// </summary>
[QueueConfiguration<PaymentAttemptedMessage>]
public sealed partial class PaymentAttemptedQueueConfiguration
{
    public const string QueueName = "netpub-payments";

    public const string DeadLetterQueueName = "netpub-payments-dlq";

    public RabbitMqQueueOptions Configure(RabbitMqQueueOptions options)
    {
        options.Name = QueueName;
        options.Arguments["x-dead-letter-exchange"] = string.Empty;
        options.Arguments["x-dead-letter-routing-key"] = DeadLetterQueueName;

        return options;
    }
}