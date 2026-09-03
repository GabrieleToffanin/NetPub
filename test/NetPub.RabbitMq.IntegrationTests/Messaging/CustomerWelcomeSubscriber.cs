using NetPub.Contracts.Messaging;
using NetPub.RabbitMq.IntegrationTests.Infrastructure;

namespace NetPub.RabbitMq.IntegrationTests.Messaging;

[HandlesMessage<CustomerRegisteredMessage>]
[Transport(Transport.Topic)]
[Provider(MessagingProvider.RabbitMq)]
public sealed partial class CustomerWelcomeSubscriber(MessageRecorder recorder)
{
    public ValueTask HandleAsync(
        CustomerRegisteredMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(nameof(CustomerWelcomeSubscriber), message.Id, message);

        return ValueTask.CompletedTask;
    }
}