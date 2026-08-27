using Azure.Messaging.ServiceBus.Administration;

namespace NetPub.AzureServiceBus.Subscribing;

public interface ICreatableRegistration
{
    static abstract Type GetMessageType();

    static abstract SubscriberTransport GetTransport();

    static abstract int GetSubscriberCount();

    static abstract ISubscriberConfiguration MakeSubscription(
        Type subscriberType,
        SubscriberTransport transport,
        CreateSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount);
}
