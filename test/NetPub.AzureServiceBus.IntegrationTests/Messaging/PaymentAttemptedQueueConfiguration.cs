using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[QueueConfiguration<PaymentAttemptedMessage>]
public sealed partial class PaymentAttemptedQueueConfiguration
{
    public const string QueueName = "netpub-payments";

    public CreateQueueOptions Configure(CreateQueueOptions options)
    {
        options.Name = QueueName;

        return options;
    }
}