using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Messaging;
using NetPub.Publishing;

namespace NetPub.AzureServiceBus.Tests;

public sealed class PublisherRoutingTests
{
    [Fact]
    public async Task PublishAsync_ShouldForwardToEveryProviderAcceptingTheMessageType()
    {
        var first = new RecordingProvider(typeof(SampleMessage));
        var second = new RecordingProvider(typeof(SampleMessage));
        var other = new RecordingProvider(typeof(TopicSampleMessage));
        var publisher = new Publisher([first, second, other]);
        var message = new SampleMessage("id", "source", new SamplePayload());

        await publisher.PublishAsync(message);

        Assert.Equal([message], first.Published);
        Assert.Equal([message], second.Published);
        Assert.Empty(other.Published);
    }

    [Fact]
    public async Task PublishAsync_ShouldResolveTheRouteOnlyOncePerMessageType()
    {
        var provider = new RecordingProvider(typeof(SampleMessage));
        var publisher = new Publisher([provider]);

        await publisher.PublishAsync(new SampleMessage("first", "source", new SamplePayload()));
        await publisher.PublishAsync(new SampleMessage("second", "source", new SamplePayload()));
        await publisher.PublishAsync(new SampleMessage("third", "source", new SamplePayload()));

        Assert.Equal(1, provider.CanPublishCalls);
        Assert.Equal(3, provider.Published.Count);
    }

    [Fact]
    public async Task PublishAsync_ShouldRejectMessageTypeNoProviderAccepts()
    {
        var provider = new RecordingProvider(typeof(TopicSampleMessage));
        var publisher = new Publisher([provider]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.PublishAsync(new SampleMessage("id", "source", new SamplePayload())).AsTask());

        Assert.Contains("No publisher is configured", exception.Message);
        Assert.Contains(typeof(SampleMessage).FullName!, exception.Message);
    }

    [Fact]
    public async Task PublishAsync_ShouldRejectWhenNoProviderIsRegistered()
    {
        var publisher = new Publisher([]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => publisher.PublishAsync(new SampleMessage("id", "source", new SamplePayload())).AsTask());
    }

    [Fact]
    public async Task PublishAsync_ShouldPropagateCancellationToken()
    {
        var provider = new RecordingProvider(typeof(SampleMessage));
        var publisher = new Publisher([provider]);
        using var cancellationTokenSource = new CancellationTokenSource();

        await publisher.PublishAsync(
            new SampleMessage("id", "source", new SamplePayload()),
            cancellationTokenSource.Token);

        Assert.Equal(cancellationTokenSource.Token, provider.LastCancellationToken);
    }

    private sealed class RecordingProvider(Type acceptedMessageType) : IPublishingProvider
    {
        public List<object> Published { get; } = [];

        public int CanPublishCalls { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public bool CanPublish(Type messageType)
        {
            CanPublishCalls++;
            return messageType == acceptedMessageType;
        }

        public ValueTask PublishAsync<TMessage>(TMessage message, CancellationToken cancellationToken)
            where TMessage : class, IMessage
        {
            Published.Add(message);
            LastCancellationToken = cancellationToken;
            return ValueTask.CompletedTask;
        }
    }
}
