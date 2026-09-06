using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// Marks a registration able to run a request/response exchange; the result type is only known
/// through <see cref="IDispatchableInMemoryRequest{TResult}"/>.
/// </summary>
public interface IDispatchableInMemoryRequest;

/// <summary>
/// Bridges the weakly typed send call to the strongly typed dispatcher without reflection: the
/// closed generic implementation is created when the subscriber is registered.
/// </summary>
public interface IDispatchableInMemoryRequest<TResult> : IDispatchableInMemoryRequest
{
    ValueTask<TResult> DispatchAsync(
        IInMemoryMessageDispatcher dispatcher,
        IMessage message,
        CancellationToken cancellationToken = default);
}
