using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[HandlesMessage<SampleMessage>]
[Transport(Transport.Queue)]
[Provider(MessagingProvider.AzureServiceBus)]
public sealed partial class GeneratedQueueSubscriber
{
    public ValueTask HandleAsync(
        SampleMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}
