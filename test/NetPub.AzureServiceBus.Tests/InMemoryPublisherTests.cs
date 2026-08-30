using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.InMemory;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;

namespace NetPub.AzureServiceBus.Tests;

public sealed class InMemoryPublisherTests
{
    [Fact]
    public async Task PublishAsync_ShouldDispatchToEverySubscriberForMessageType()
    {
        var recorder = new DispatchRecorder();
        var services = new ServiceCollection()
            .AddSingleton(recorder);

        services.AddInMemory(builder =>
        {
            builder.AddSubscriber<FirstInMemorySubscriber>();
            builder.AddSubscriber<SecondInMemorySubscriber>();
        });
        services.AddPublisher();

        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();
        var message = new InMemorySampleMessage(
            "message-id",
            "tests",
            new InMemorySamplePayload());

        await publisher.PublishAsync(message);

        Assert.Equal(
            [nameof(FirstInMemorySubscriber), nameof(SecondInMemorySubscriber)],
            recorder.Received);
    }
    
    private sealed class FirstInMemorySubscriber(DispatchRecorder recorder)
        : IInMemorySubscriber<InMemorySampleMessage, InMemorySamplePayload>
    {
        public ValueTask HandleAsync(
            InMemorySampleMessage message,
            CancellationToken cancellationToken = default)
        {
            recorder.Record(nameof(FirstInMemorySubscriber));
            return ValueTask.CompletedTask;
        }
    }

    private sealed class SecondInMemorySubscriber(DispatchRecorder recorder)
        : IInMemorySubscriber<InMemorySampleMessage, InMemorySamplePayload>
    {
        public ValueTask HandleAsync(
            InMemorySampleMessage message,
            CancellationToken cancellationToken = default)
        {
            recorder.Record(nameof(SecondInMemorySubscriber));
            return ValueTask.CompletedTask;
        }
    }

    private sealed class DispatchRecorder
    {
        private readonly List<string> _received = [];

        public IReadOnlyList<string> Received => _received;

        public void Record(string subscriberName) => _received.Add(subscriberName);
    }
}
