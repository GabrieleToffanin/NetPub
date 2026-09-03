using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[SubscriberConfiguration<CustomerAuditSubscriber>]
public sealed partial class CustomerAuditSubscriptionConfiguration
{
    public const string QueueName = "netpub-customers-audit";

    public RabbitMqSubscriptionOptions Configure(RabbitMqSubscriptionOptions options)
    {
        options.Name = QueueName;

        return options;
    }
}