using NetPub.AzureServiceBus.IntegrationTests.Infrastructure;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.IntegrationTests.Messaging;

[HandlesMessage<CustomerRegisteredMessage>]
[Transport(Transport.Topic)]
[Provider(MessagingProvider.AzureServiceBus)]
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
