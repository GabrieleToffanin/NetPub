using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

public class InMemorySubscriberRegistrationFactory
{
    public static IInMemorySubscriberConfiguration Create<TMessage, TPayload>(
        Type subscriberType)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriberType);

        return new TypedInMemoryRegistration<TMessage, TPayload>(subscriberType);
    }
}