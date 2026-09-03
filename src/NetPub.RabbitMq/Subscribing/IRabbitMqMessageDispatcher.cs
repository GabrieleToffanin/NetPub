using NetPub.Contracts.Messaging;

namespace NetPub.RabbitMq.Subscribing;

public interface IRabbitMqMessageDispatcher
{
    ValueTask DispatchAsync<TMessage, TPayload>(
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>;
}