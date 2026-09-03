using NetPub.Contracts.Messaging;

namespace NetPub.Publishing;

/// <summary>
/// Delivers messages to a single messaging provider.
/// </summary>
/// <remarks>
/// Every provider registers one implementation; <see cref="IPublisher"/> forwards a message to
/// each provider whose <see cref="CanPublish"/> accepts the message type.
/// </remarks>
public interface IPublishingProvider
{
    bool CanPublish(Type messageType);

    ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage;
}
