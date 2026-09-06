using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// An in-memory subscriber returning a result to the caller of
/// <c>NetPub.Publishing.ISender.SendAsync</c>. A message with a result may have a single subscriber.
/// </summary>
public interface IInMemorySubscriber<TMessage, TPayload, TResult>
    : IInMemorySubscriberBase
    where TMessage : Message<TPayload, TResult>
{
    static Type ICreatableInMemoryRegistration.GetMessageType() => typeof(TMessage);

    static SubscriberTransport ICreatableInMemoryRegistration.GetTransport() =>
        SubscriberTransport.Memory;

    static int ICreatableInMemoryRegistration.GetSubscriberCount() => 1;

    static RetryPolicy? ICreatableInMemoryRegistration.GetRetryPolicy() => null;

    static IInMemorySubscriberConfiguration ICreatableInMemoryRegistration.MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType) =>
        InMemorySubscriberRegistrationFactory.Create<TMessage, TPayload, TResult>(subscriberType);

    ValueTask<TResult> HandleAsync(
        TMessage message,
        CancellationToken cancellationToken = default);
}
