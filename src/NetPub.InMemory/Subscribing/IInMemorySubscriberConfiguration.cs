using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

public interface IInMemorySubscriberConfiguration
{
    Type GetMessageType();

    Type GetServiceType();

    Type GetImplementationType();

    SubscriberTransport GetTransport();
}