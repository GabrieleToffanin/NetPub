using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Subscribing;

public interface ISubscriber<TMessage, TPayload>
    where TMessage : Message<TPayload>
{
    ValueTask HandleAsync(
        TMessage message,
        CancellationToken cancellationToken = default);
}
