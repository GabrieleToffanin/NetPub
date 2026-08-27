using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[SubscriberConfiguration<CustomerAuditSubscriber>]
public sealed partial class CustomerAuditSubscriptionConfiguration
{
    public const string SubscriptionName = "netpub-customers-audit";

    public CreateSubscriptionOptions Configure(CreateSubscriptionOptions options)
    {
        options.SubscriptionName = SubscriptionName;
        options.MaxDeliveryCount = 7;

        return options;
    }
}
