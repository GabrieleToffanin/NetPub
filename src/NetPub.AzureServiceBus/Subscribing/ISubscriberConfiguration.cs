using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

public interface ISubscriberConfiguration
{
    Type GetMessageType();

    Type GetServiceType();

    Type GetImplementationType();

    SubscriberTransport GetTransport();

    int GetSubscriberCount();

    CreateSubscriptionOptions? GetSubscriptionConfiguration();
}
