using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

[HandlesMessage<TopicSampleMessage>]
[Transport(Transport.Topic)]
[Provider(MessagingProvider.AzureServiceBus)]
[SubscriberCount(3)]
public sealed partial class GeneratedTopicSubscriber
{
    public ValueTask HandleAsync(
        TopicSampleMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.CompletedTask;
}
