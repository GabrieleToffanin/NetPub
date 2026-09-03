using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[QueueConfiguration<OrderCreatedMessage>]
public sealed partial class OrderCreatedQueueConfiguration
{
    public const string QueueName = "netpub-orders";

    public RabbitMqQueueOptions Configure(RabbitMqQueueOptions options)
    {
        options.Name = QueueName;
        options.Arguments["x-queue-type"] = "classic";

        return options;
    }
}