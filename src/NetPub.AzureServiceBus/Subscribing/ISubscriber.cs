using System.Diagnostics.CodeAnalysis;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

public interface ISubscriber<TMessage, TPayload>
    : ISubscriberBase
    where TMessage : Message<TPayload>
{
    static Type ICreatableRegistration.GetMessageType() => typeof(TMessage);

    static SubscriberTransport ICreatableRegistration.GetTransport() =>
        SubscriberTransport.Queue;

    static int ICreatableRegistration.GetSubscriberCount() => 1;

    static RetryPolicy? ICreatableRegistration.GetRetryPolicy() => null;

    static ISubscriberConfiguration ICreatableRegistration.MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        CreateSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount) =>
        SubscriberRegistrationFactory.Create<TMessage, TPayload>(
            subscriberType,
            transport,
            subscriptionConfiguration,
            subscriberCount);

    ValueTask HandleAsync(
        TMessage message,
        CancellationToken cancellationToken = default);
}