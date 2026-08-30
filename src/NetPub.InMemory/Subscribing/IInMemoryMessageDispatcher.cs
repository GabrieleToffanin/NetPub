using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

public interface IInMemoryMessageDispatcher
{
    ValueTask DispatchAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>;
}