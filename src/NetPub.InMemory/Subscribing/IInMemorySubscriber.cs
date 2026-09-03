using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

public interface IInMemorySubscriber<TMessage, TPayload>
    : IInMemorySubscriberBase
    where TMessage : Message<TPayload>
{
    static Type ICreatableInMemoryRegistration.GetMessageType() => typeof(TMessage);

    static SubscriberTransport ICreatableInMemoryRegistration.GetTransport() =>
        SubscriberTransport.Memory;

    static int ICreatableInMemoryRegistration.GetSubscriberCount() => 1;

    static RetryPolicy? ICreatableInMemoryRegistration.GetRetryPolicy() => null;

    static IInMemorySubscriberConfiguration ICreatableInMemoryRegistration.MakeSubscription(
        [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
        Type subscriberType) =>
        InMemorySubscriberRegistrationFactory.Create<TMessage, TPayload>(subscriberType);

    ValueTask HandleAsync(
        TMessage message,
        CancellationToken cancellationToken = default);
}