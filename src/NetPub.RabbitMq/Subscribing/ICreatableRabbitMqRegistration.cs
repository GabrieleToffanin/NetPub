using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.Subscribing;

/// <summary>
/// Static metadata every RabbitMQ subscriber exposes; implemented by generated code.
/// </summary>
public interface ICreatableRabbitMqRegistration
{
    static abstract Type GetMessageType();

    static abstract SubscriberTransport GetTransport();

    static abstract int GetSubscriberCount();

    /// <summary>
    /// The in-process retry policy of the subscriber, or <see langword="null"/> to fail fast.
    /// </summary>
    static abstract RetryPolicy? GetRetryPolicy();

    static abstract IRabbitMqSubscriberConfiguration MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType,
        SubscriberTransport transport,
        RabbitMqSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount);
}