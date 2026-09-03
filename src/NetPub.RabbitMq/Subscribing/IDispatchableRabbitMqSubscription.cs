namespace NetPub.RabbitMq.Subscribing;

internal interface IDispatchableRabbitMqSubscription
{
    ValueTask DispatchAsync(
        IRabbitMqMessageDispatcher dispatcher,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken = default);
}