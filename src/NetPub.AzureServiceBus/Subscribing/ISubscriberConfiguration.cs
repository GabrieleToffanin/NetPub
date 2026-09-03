using System.Diagnostics.CodeAnalysis;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

/// <summary>
/// Describes a subscriber registered against Azure Service Bus.
/// </summary>
public interface ISubscriberConfiguration
{
    Type GetMessageType();

    Type GetServiceType();

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type GetImplementationType();

    SubscriberTransport GetTransport();

    int GetSubscriberCount();

    CreateSubscriptionOptions? GetSubscriptionConfiguration();
}