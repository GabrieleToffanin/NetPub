using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.Subscribing;

/// <summary>
/// Creates the subscriber registrations backing a RabbitMQ subscriber declaration.
/// </summary>
public static class RabbitMqSubscriberRegistrationFactory
{
    public static IRabbitMqSubscriberConfiguration Create<TMessage, TPayload>(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        RabbitMqSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriberType);

        return transport switch
        {
            SubscriberTransport.Queue =>
                new TypedRabbitMqQueueSubscriberRegistration<TMessage, TPayload>(
                    subscriberType,
                    subscriberCount),
            SubscriberTransport.Topic when subscriptionConfiguration is not null =>
                new TypedRabbitMqTopicSubscriberRegistration<TMessage, TPayload>(
                    subscriberType,
                    subscriptionConfiguration,
                    subscriberCount),
            SubscriberTransport.Topic =>
                throw new InvalidOperationException(
                    "A subscription configuration is required for topic subscribers."),
            _ => throw new ArgumentOutOfRangeException(nameof(transport), transport, null)
        };
    }
}