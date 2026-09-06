using NetPub.Contracts.Messaging;
using NetPub.Publishing.Tests.Stubs;

namespace NetPub.Publishing.Tests;

public sealed class SenderRoutingTests
{
    [Fact]
    public async Task SendAsync_ShouldReturnTheResultOfTheProviderAcceptingTheMessageType()
    {
        var provider = new RecordingProvider(typeof(SampleRequestMessage), "answer");
        var sender = new Sender([provider]);
        var message = new SampleRequestMessage("id", "source", new SamplePayload());

        var result = await sender.SendAsync(message);

        Assert.Equal("answer", result);
        Assert.Equal([message], provider.Sent);
    }

    [Fact]
    public async Task SendAsync_ShouldInferTheResultTypeFromTheMessage()
    {
        var sender = new Sender(
        [
            new RecordingProvider(typeof(SampleRequestMessage), "text"),
            new RecordingProvider(typeof(OtherRequestMessage), 42)
        ]);

        string text = await sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload()));
        int number = await sender.SendAsync(new OtherRequestMessage("id", "source", new SamplePayload()));

        Assert.Equal("text", text);
        Assert.Equal(42, number);
    }

    [Fact]
    public async Task SendAsync_ShouldResolveTheRouteOnlyOncePerMessageType()
    {
        var provider = new RecordingProvider(typeof(SampleRequestMessage), "answer");
        var sender = new Sender([provider]);

        await sender.SendAsync(new SampleRequestMessage("first", "source", new SamplePayload()));
        await sender.SendAsync(new SampleRequestMessage("second", "source", new SamplePayload()));
        await sender.SendAsync(new SampleRequestMessage("third", "source", new SamplePayload()));

        Assert.Equal(1, provider.CanSendCalls);
        Assert.Equal(3, provider.Sent.Count);
    }

    [Fact]
    public async Task SendAsync_ShouldRejectMessageTypeNoProviderAccepts()
    {
        var sender = new Sender([new RecordingProvider(typeof(OtherRequestMessage), 0)]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload())).AsTask());

        Assert.Contains("No sender is configured", exception.Message);
        Assert.Contains(typeof(SampleRequestMessage).FullName!, exception.Message);
    }

    [Fact]
    public async Task SendAsync_ShouldRejectWhenNoProviderIsRegistered()
    {
        var sender = new Sender([]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload())).AsTask());
    }

    /// <summary>
    /// A request has a single answer, so an ambiguous route is a configuration error rather than a
    /// fan-out like it is for <see cref="IPublisher"/>.
    /// </summary>
    [Fact]
    public async Task SendAsync_ShouldRejectMoreThanOneProviderForTheSameMessageType()
    {
        var sender = new Sender(
        [
            new RecordingProvider(typeof(SampleRequestMessage), "first"),
            new RecordingProvider(typeof(SampleRequestMessage), "second")
        ]);

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload())).AsTask());

        Assert.Contains("More than one provider", exception.Message);
    }

    [Fact]
    public async Task SendAsync_ShouldNotCacheAFailedRoute()
    {
        var sender = new Sender([]);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload())).AsTask());
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => sender.SendAsync(new SampleRequestMessage("id", "source", new SamplePayload())).AsTask());
    }

    [Fact]
    public async Task SendAsync_ShouldPropagateCancellationToken()
    {
        var provider = new RecordingProvider(typeof(SampleRequestMessage), "answer");
        var sender = new Sender([provider]);
        using var cancellationTokenSource = new CancellationTokenSource();

        await sender.SendAsync(
            new SampleRequestMessage("id", "source", new SamplePayload()),
            cancellationTokenSource.Token);

        Assert.Equal(cancellationTokenSource.Token, provider.LastCancellationToken);
    }

    [Fact]
    public async Task SendAsync_ShouldRejectNullMessage()
    {
        var sender = new Sender([]);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => sender.SendAsync<string>(null!).AsTask());
    }

    private sealed class RecordingProvider(Type acceptedMessageType, object result) : ISendingProvider
    {
        public List<object> Sent { get; } = [];

        public int CanSendCalls { get; private set; }

        public CancellationToken LastCancellationToken { get; private set; }

        public bool CanSend(Type messageType)
        {
            CanSendCalls++;

            return messageType == acceptedMessageType;
        }

        public ValueTask<TResult> SendAsync<TResult>(
            IMessage<TResult> message,
            CancellationToken cancellationToken)
        {
            Sent.Add(message);
            LastCancellationToken = cancellationToken;

            return ValueTask.FromResult((TResult)result);
        }
    }
}
