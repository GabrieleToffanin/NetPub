using Microsoft.Extensions.DependencyInjection;
using NetPub.Contracts.Resilience;
using NetPub.InMemory.Tests.Stubs;
using NetPub.Publishing;

namespace NetPub.InMemory.Tests;

/// <summary>
/// End-to-end coverage of the request/response path: the generated subscribers are registered by
/// the generated <c>AddNetPub</c> and reached through <see cref="ISender"/>.
/// </summary>
public sealed class InMemorySenderTests
{
    [Fact]
    public async Task SendAsync_ShouldReturnTheResultOfTheSubscriber()
    {
        await using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        var summary = await sender.SendAsync(
            new GetOrderSummaryMessage("id", "tests", new OrderQuery("ORD-1")));

        Assert.Equal(new OrderSummary("ORD-1", 42.5m), summary);
    }

    [Fact]
    public async Task SendAsync_ShouldInferTheResultTypeFromTheMessage()
    {
        await using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();

        // No type argument is written at the call site: TResult comes from Message<TPayload, TResult>.
        var summary = await sender.SendAsync(
            new GetOrderSummaryMessage("id", "tests", new OrderQuery("ORD-1")));
        var count = await sender.SendAsync(
            new CountItemsMessage("id", "tests", new OrderQuery("ORD-42")));

        Assert.IsType<OrderSummary>(summary);
        Assert.IsType<int>(count);
        Assert.Equal("ORD-42".Length, count);
    }

    [Fact]
    public async Task SendAsync_ShouldResolveTheSubscriberInItsOwnScope()
    {
        var recorder = new ScopeRecorder();
        await using var provider = BuildProvider(recorder);
        var sender = provider.GetRequiredService<ISender>();

        await sender.SendAsync(new GetOrderSummaryMessage("first", "tests", new OrderQuery("ORD-1")));
        await sender.SendAsync(new GetOrderSummaryMessage("second", "tests", new OrderQuery("ORD-2")));

        Assert.Equal(["ORD-1", "ORD-2"], recorder.Received);
    }

    [Fact]
    public async Task SendAsync_ShouldRetryUntilTheSubscriberSucceedsAndReturnItsResult()
    {
        var recorder = new RetryAttemptRecorder();
        await using var provider = BuildProvider(retryAttemptRecorder: recorder);
        var sender = provider.GetRequiredService<ISender>();

        var result = await sender.SendAsync(
            new RetryingRequestMessage("id", "tests", new RetryingRequestPayload(FailuresBeforeSuccess: 2)));

        Assert.Equal("succeeded on attempt 3", result);
        Assert.Equal(3, recorder.Attempts);
    }

    [Fact]
    public async Task SendAsync_ShouldSurfaceRetryExhaustedExceptionWhenTheSubscriberKeepsFailing()
    {
        var recorder = new RetryAttemptRecorder();
        await using var provider = BuildProvider(retryAttemptRecorder: recorder);
        var sender = provider.GetRequiredService<ISender>();

        var exception = await Assert.ThrowsAsync<RetryExhaustedException>(
            () => sender.SendAsync(
                    new RetryingRequestMessage("id", "tests", new RetryingRequestPayload(10)))
                .AsTask());

        Assert.Equal(3, exception.Attempts);
        Assert.Equal(typeof(RetryingRequestSubscriber), exception.SubscriberType);
        Assert.Equal(3, recorder.Attempts);
    }

    [Fact]
    public async Task SendAsync_ShouldPropagateCancellationToTheSubscriber()
    {
        await using var provider = BuildProvider();
        var sender = provider.GetRequiredService<ISender>();
        using var cancellationTokenSource = new CancellationTokenSource();

        var pending = sender.SendAsync(
                new CancellableRequestMessage("id", "tests", new OrderQuery("ORD-1")),
                cancellationTokenSource.Token)
            .AsTask();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
    }

    [Fact]
    public async Task SendAsync_ShouldRejectAMessageWithoutSubscriber()
    {
        var services = new ServiceCollection();
        services.AddInMemory();

        await using var provider = services.BuildServiceProvider();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => provider.GetRequiredService<ISender>()
                .SendAsync(new GetOrderSummaryMessage("id", "tests", new OrderQuery("ORD-1")))
                .AsTask());

        Assert.Contains("No sender is configured", exception.Message);
    }

    /// <summary>
    /// A message with a result can also be published: every subscriber still runs, the answer is
    /// simply dropped because nobody is waiting for it.
    /// </summary>
    [Fact]
    public async Task PublishAsync_ShouldInvokeTheSubscriberAndDiscardItsResult()
    {
        var recorder = new ScopeRecorder();
        await using var provider = BuildProvider(recorder);

        await provider.GetRequiredService<IPublisher>().PublishAsync(
            new GetOrderSummaryMessage("id", "tests", new OrderQuery("ORD-7")));

        Assert.Equal(["ORD-7"], recorder.Received);
    }

    [Fact]
    public async Task AddNetPub_ShouldRegisterTheSenderAndItsProvider()
    {
        await using var provider = BuildProvider();

        Assert.IsType<Sender>(provider.GetRequiredService<ISender>());
        Assert.Contains(
            provider.GetRequiredService<IEnumerable<ISendingProvider>>(),
            static sendingProvider => sendingProvider is Publishing.InMemorySendingProvider);
    }

    private static ServiceProvider BuildProvider(
        ScopeRecorder? scopeRecorder = null,
        RetryAttemptRecorder? retryAttemptRecorder = null)
    {
        var services = new ServiceCollection()
            .AddSingleton(scopeRecorder ?? new ScopeRecorder())
            .AddSingleton(retryAttemptRecorder ?? new RetryAttemptRecorder());

        services.AddNetPub();

        return services.BuildServiceProvider();
    }
}
