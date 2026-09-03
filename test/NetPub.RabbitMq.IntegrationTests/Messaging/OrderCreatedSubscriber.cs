using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[HandlesMessage<OrderCreatedMessage>]
public sealed partial class OrderCreatedSubscriber(MessageRecorder recorder)
{
    public ValueTask HandleAsync(
        OrderCreatedMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(OrderCreatedSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}