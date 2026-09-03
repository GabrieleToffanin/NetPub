using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.Subscribing;

public interface IRabbitMqSubscriber<TMessage, TPayload>
    : IRabbitMqSubscriberBase
    where TMessage : Message<TPayload>
{
    static Type ICreatableRabbitMqRegistration.GetMessageType() => typeof(TMessage);

    static SubscriberTransport ICreatableRabbitMqRegistration.GetTransport() =>
        SubscriberTransport.Queue;

    static int ICreatableRabbitMqRegistration.GetSubscriberCount() => 1;

    static RetryPolicy? ICreatableRabbitMqRegistration.GetRetryPolicy() => null;

    static IRabbitMqSubscriberConfiguration ICreatableRabbitMqRegistration.MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        RabbitMqSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount) =>
        RabbitMqSubscriberRegistrationFactory.Create<TMessage, TPayload>(
            subscriberType,
            transport,
            subscriptionConfiguration,
            subscriberCount);

    ValueTask HandleAsync(
        TMessage message,
        CancellationToken cancellationToken = default);
}