using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[SubscriberConfiguration<GeneratedTopicSubscriber>]
public sealed partial class GeneratedTopicSubscriberConfiguration
{
    public CreateSubscriptionOptions Configure(CreateSubscriptionOptions options)
    {
        options.MaxDeliveryCount = 5;
        return options;
    }
}
