using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// Creates the subscriber registrations backing an in-memory subscriber declaration.
/// </summary>
public static class InMemorySubscriberRegistrationFactory
{
    public static IInMemorySubscriberConfiguration Create<TMessage, TPayload>(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriberType);

        return new TypedInMemorySubscriberRegistration<TMessage, TPayload>(subscriberType);
    }

    /// <summary>
    /// Creates the registration of a subscriber returning <typeparamref name="TResult"/>.
    /// </summary>
    public static IInMemorySubscriberConfiguration Create<TMessage, TPayload, TResult>(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType)
        where TMessage : Message<TPayload, TResult>
    {
        ArgumentNullException.ThrowIfNull(subscriberType);

        return new TypedInMemoryRequestRegistration<TMessage, TPayload, TResult>(subscriberType);
    }
}