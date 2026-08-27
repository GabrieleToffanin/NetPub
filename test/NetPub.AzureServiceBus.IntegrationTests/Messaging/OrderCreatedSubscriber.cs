using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[HandlesMessage<OrderCreatedMessage>]
[Transport(Transport.Queue)]
[Provider(MessagingProvider.AzureServiceBus)]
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
