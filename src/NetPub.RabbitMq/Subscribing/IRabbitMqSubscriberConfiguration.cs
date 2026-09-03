using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;

namespace NetPub.RabbitMq.Subscribing;

/// <summary>
/// Describes a subscriber registered against RabbitMQ.
/// </summary>
public interface IRabbitMqSubscriberConfiguration
{
    Type GetMessageType();

    Type GetServiceType();

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type GetImplementationType();

    SubscriberTransport GetTransport();

    int GetSubscriberCount();

    RabbitMqSubscriptionOptions? GetSubscriptionConfiguration();
}