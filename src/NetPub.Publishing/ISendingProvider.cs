using NetPub.Contracts.Messaging;

namespace NetPub.Publishing;

/// <summary>
/// A provider able to run the request/response exchange of a message type.
/// </summary>
public interface ISendingProvider
{
    bool CanSend(Type messageType);

    ValueTask<TResult> SendAsync<TResult>(
        IMessage<TResult> message,
        CancellationToken cancellationToken);
}
