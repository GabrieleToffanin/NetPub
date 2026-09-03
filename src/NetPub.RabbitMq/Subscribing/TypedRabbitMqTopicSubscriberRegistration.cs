using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.Subscribing;

internal sealed class TypedRabbitMqTopicSubscriberRegistration<TMessage, TPayload>(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type subscriberType,
    RabbitMqSubscriptionOptions subscriptionConfiguration,
    int subscriberCount)
    : IRabbitMqSubscriberConfiguration, IDispatchableRabbitMqSubscription
    where TMessage : Message<TPayload>
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    private readonly Type _subscriberType = subscriberType;

    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(IRabbitMqSubscriber<TMessage, TPayload>);

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public Type GetImplementationType() => _subscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Topic;

    public int GetSubscriberCount() => subscriberCount;

    public RabbitMqSubscriptionOptions GetSubscriptionConfiguration() => subscriptionConfiguration;

    public ValueTask DispatchAsync(
        IRabbitMqMessageDispatcher dispatcher,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken = default) =>
        dispatcher.DispatchAsync<TMessage, TPayload>(body, cancellationToken);
}