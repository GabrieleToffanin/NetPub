using Microsoft.Extensions.DependencyInjection;
using NetPub.AzureServiceBus.IntegrationTests.Messaging;
using NetPub.AzureServiceBus.Tests.Stubs;
using NetPub.Contracts.Resilience;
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
    
    [Fact]
    public async Task PublishAsync_ShouldRetryGeneratedSubscriberUntilItSucceeds()
    {
        var recorder = new RetryAttemptRecorder();
        var services = new ServiceCollection().AddSingleton(recorder);
        services.AddInMemory(builder => builder.AddSubscriber<GeneratedRetryingInMemorySubscriber>());
        services.AddPublisher();

        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        await publisher.PublishAsync(
            new RetryingSampleMessage("message-id", "tests", new RetryingSamplePayload(FailuresBeforeSuccess: 2)));

        Assert.Equal(3, recorder.Attempts);
    }

    [Fact]
    public async Task PublishAsync_ShouldSurfaceRetryExhaustedExceptionWhenGeneratedSubscriberKeepsFailing()
    {
        var recorder = new RetryAttemptRecorder();
        var services = new ServiceCollection().AddSingleton(recorder);
        services.AddInMemory(builder => builder.AddSubscriber<GeneratedRetryingInMemorySubscriber>());
        services.AddPublisher();

        await using var provider = services.BuildServiceProvider();
        var publisher = provider.GetRequiredService<IPublisher>();

        var exception = await Assert.ThrowsAsync<RetryExhaustedException>(
            () => publisher.PublishAsync(
                new RetryingSampleMessage("message-id", "tests", new RetryingSamplePayload(FailuresBeforeSuccess: 10)))
                .AsTask());

        Assert.Equal(3, recorder.Attempts);
        Assert.Equal(3, exception.Attempts);
        Assert.Equal(typeof(GeneratedRetryingInMemorySubscriber), exception.SubscriberType);
        Assert.Equal("Attempt 3 failed.", exception.InnerException?.Message);
    }

    [Fact]
    public void GeneratedSubscriber_ShouldExposeRetryPolicyDeclaredByAttribute()
    {
        var policy = GeneratedRetryingInMemorySubscriber.GetRetryPolicy();

        Assert.NotNull(policy);
        Assert.Equal(3, policy.MaxAttempts);
        Assert.Equal(TimeSpan.FromMilliseconds(1), policy.InitialDelay);
        Assert.Equal(TimeSpan.FromMilliseconds(5), policy.MaxDelay);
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
