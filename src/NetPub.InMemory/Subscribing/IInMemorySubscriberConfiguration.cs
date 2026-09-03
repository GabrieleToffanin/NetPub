using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// Describes a subscriber registered against the in-memory provider.
/// </summary>
public interface IInMemorySubscriberConfiguration
{
    Type GetMessageType();

    Type GetServiceType();

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type GetImplementationType();

    SubscriberTransport GetTransport();
}