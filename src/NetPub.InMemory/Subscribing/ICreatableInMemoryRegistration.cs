using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// Static metadata every in-memory subscriber exposes; implemented by generated code.
/// </summary>
public interface ICreatableInMemoryRegistration
{
    static abstract Type GetMessageType();

    static abstract SubscriberTransport GetTransport();

    static abstract int GetSubscriberCount();

    /// <summary>
    /// The in-process retry policy of the subscriber, or <see langword="null"/> to fail fast.
    /// </summary>
    static abstract RetryPolicy? GetRetryPolicy();

    static abstract IInMemorySubscriberConfiguration MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType);
}