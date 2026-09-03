using System.Diagnostics.CodeAnalysis;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

/// <summary>
/// Static metadata every Azure Service Bus subscriber exposes; implemented by generated code.
/// </summary>
public interface ICreatableRegistration
{
    static abstract Type GetMessageType();

    static abstract SubscriberTransport GetTransport();

    static abstract int GetSubscriberCount();

    /// <summary>
    /// The in-process retry policy of the subscriber, or <see langword="null"/> to fail fast.
    /// </summary>
    static abstract RetryPolicy? GetRetryPolicy();

    static abstract ISubscriberConfiguration MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        CreateSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount);
}