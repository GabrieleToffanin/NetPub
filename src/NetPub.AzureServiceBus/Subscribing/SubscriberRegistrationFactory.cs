using System.Diagnostics.CodeAnalysis;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

/// <summary>
/// Creates the subscriber registrations backing a subscriber declaration.
/// </summary>
public static class SubscriberRegistrationFactory
{
    public static ISubscriberConfiguration Create<TMessage, TPayload>(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        CreateSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriberType);

        return transport switch
        {
            SubscriberTransport.Queue =>
                new TypedQueueSubscriberRegistration<TMessage, TPayload>(subscriberType, subscriberCount),
            SubscriberTransport.Topic when subscriptionConfiguration is not null =>
                new TypedTopicSubscriberRegistration<TMessage, TPayload>(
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