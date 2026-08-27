using Azure.Messaging.ServiceBus.Administration;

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
