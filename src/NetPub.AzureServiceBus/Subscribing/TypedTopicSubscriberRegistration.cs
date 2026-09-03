using System.Diagnostics.CodeAnalysis;
using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

internal sealed class TypedTopicSubscriberRegistration<TMessage, TPayload>(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type subscriberType,
    CreateSubscriptionOptions subscriptionConfiguration,
    int subscriberCount)
    : ISubscriberConfiguration, IDispatchableSubscription
    where TMessage : Message<TPayload>
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    private readonly Type _subscriberType = subscriberType;

    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(ISubscriber<TMessage, TPayload>);

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public Type GetImplementationType() => _subscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Topic;

    public int GetSubscriberCount() => subscriberCount;

    public CreateSubscriptionOptions GetSubscriptionConfiguration() => subscriptionConfiguration;

    public ValueTask DispatchAsync(
        IMessageDispatcher dispatcher,
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default) =>
        dispatcher.DispatchAsync<TMessage, TPayload>(message, cancellationToken);
}