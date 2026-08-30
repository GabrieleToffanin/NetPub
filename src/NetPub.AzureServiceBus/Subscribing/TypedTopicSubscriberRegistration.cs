using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

internal sealed class TypedTopicSubscriberRegistration<TMessage, TPayload>
    : ISubscriberConfiguration, IDispatchableSubscription
    where TMessage : Message<TPayload>
{
    public TypedTopicSubscriberRegistration(
        Type subscriberType,
        CreateSubscriptionOptions subscriptionConfiguration,
        int subscriberCount)
    {
        SubscriberType = subscriberType;
        SubscriptionConfiguration = subscriptionConfiguration;
        SubscriberCount = subscriberCount;
    }

    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(ISubscriber<TMessage, TPayload>);

    public Type GetImplementationType() => SubscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Topic;

    public int GetSubscriberCount() => SubscriberCount;

    public CreateSubscriptionOptions GetSubscriptionConfiguration() =>
        SubscriptionConfiguration;

    public ValueTask DispatchAsync(
        IMessageDispatcher dispatcher,
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default) =>
        dispatcher.DispatchAsync<TMessage, TPayload>(message, cancellationToken);

    private CreateSubscriptionOptions SubscriptionConfiguration { get; }

    private int SubscriberCount { get; }

    private Type SubscriberType { get; }
}
