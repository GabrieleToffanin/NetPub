using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

public interface IDispatchableInMemorySubscription
{
    ValueTask DispatchAsync(
        IInMemoryMessageDispatcher dispatcher,
        IMessage message,
        CancellationToken cancellationToken = default);
}