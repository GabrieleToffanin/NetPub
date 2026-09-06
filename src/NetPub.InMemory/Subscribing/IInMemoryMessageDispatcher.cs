using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

public interface IInMemoryMessageDispatcher
{
    ValueTask DispatchAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>;

    /// <summary>
    /// Invokes the single subscriber of <typeparamref name="TMessage"/> and returns its result.
    /// </summary>
    ValueTask<TResult> DispatchAsync<TMessage, TPayload, TResult>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload, TResult>;
}