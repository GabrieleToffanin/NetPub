using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[HandlesMessage<CustomerRegisteredMessage>]
[Transport(Transport.Topic)]
[Provider(MessagingProvider.RabbitMq)]
[SubscriberCount(4)]
public sealed partial class CustomerAuditSubscriber(MessageRecorder recorder)
{
    public ValueTask HandleAsync(
        CustomerRegisteredMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(CustomerAuditSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}