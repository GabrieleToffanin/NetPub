using NetPub.Contracts.Messaging;

namespace NetPub.Publishing;

/// <summary>
/// Sends a message to the single subscriber that handles it and returns its result.
/// </summary>
/// <remarks>
/// Unlike <see cref="IPublisher"/>, which fans a message out to every subscriber, a send is a
/// request/response exchange: exactly one subscriber may handle the message.
/// </remarks>
public interface ISender
{
    ValueTask<TResult> SendAsync<TResult>(
        IMessage<TResult> message,
        CancellationToken cancellationToken = default);
}
