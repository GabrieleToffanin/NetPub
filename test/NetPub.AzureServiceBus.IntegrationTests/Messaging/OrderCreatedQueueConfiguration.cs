using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[QueueConfiguration<OrderCreatedMessage>]
public sealed partial class OrderCreatedQueueConfiguration
{
    public const string QueueName = "netpub-orders";

    public CreateQueueOptions Configure(CreateQueueOptions options)
    {
        options.Name = QueueName;
        options.MaxDeliveryCount = 6;
        options.LockDuration = TimeSpan.FromSeconds(45);

        return options;
    }
}
