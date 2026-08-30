using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

internal sealed class TypedQueueSubscriberRegistration<TMessage, TPayload>(Type subscriberType)
    : ISubscriberConfiguration, IDispatchableSubscription
    where TMessage : Message<TPayload>
{
    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(ISubscriber<TMessage, TPayload>);

    public Type GetImplementationType() => SubscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Queue;

    public int GetSubscriberCount() => 1;

    public CreateSubscriptionOptions? GetSubscriptionConfiguration() => null;

    public ValueTask DispatchAsync(
        IMessageDispatcher dispatcher,
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default) =>
        dispatcher.DispatchAsync<TMessage, TPayload>(message, cancellationToken);

    private Type SubscriberType { get; } = subscriberType;
}
