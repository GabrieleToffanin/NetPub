using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

public interface ICreatableInMemoryRegistration
{
    static abstract Type GetMessageType();

    static abstract SubscriberTransport GetTransport();

    static abstract int GetSubscriberCount();

    static abstract IInMemorySubscriberConfiguration MakeSubscription(
        Type subscriberType);
}