using NetPub.Contracts.Resilience;

namespace NetPub.AzureServiceBus.Tests.Resilience;

public sealed class RetryExecutorTests
{
    private static readonly RetryPolicy FastPolicy = new(3, TimeSpan.Zero, TimeSpan.Zero);

    [Fact]
    public async Task ExecuteAsync_ShouldInvokeOperationOnceWhenItSucceeds()
    {
        var attempts = 0;

        await RetryExecutor.ExecuteAsync(
            (_, _) =>
            {
                attempts++;
                return ValueTask.CompletedTask;
            },
            state: 0,
            FastPolicy,
            typeof(RetryExecutorTests),
            onRetry: null,
            CancellationToken.None);

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRetryUntilOperationSucceeds()
    {
        var attempts = 0;
        var retries = new List<(int Attempts, TimeSpan Delay)>();

        await RetryExecutor.ExecuteAsync(
            (_, _) => ++attempts < 3
                ? ValueTask.FromException(new InvalidOperationException($"failure {attempts}"))
                : ValueTask.CompletedTask,
            state: 0,
            new RetryPolicy(5, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2)),
            typeof(RetryExecutorTests),
            (_, _, made, delay) => retries.Add((made, delay)),
            CancellationToken.None);

        Assert.Equal(3, attempts);
        Assert.Equal(
            [(1, TimeSpan.FromMilliseconds(1)), (2, TimeSpan.FromMilliseconds(2))],
            retries);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldThrowRetryExhaustedExceptionWhenAttemptsRunOut()
    {
        var attempts = 0;

        var exception = await Assert.ThrowsAsync<RetryExhaustedException>(
            () => RetryExecutor.ExecuteAsync(
                (_, _) =>
                {
                    attempts++;
                    return ValueTask.FromException(new InvalidOperationException("always"));
                },
                state: 0,
                FastPolicy,
                typeof(RetryExecutorTests),
                onRetry: null,
                CancellationToken.None).AsTask());

        Assert.Equal(3, attempts);
        Assert.Equal(3, exception.Attempts);
        Assert.Equal(typeof(RetryExecutorTests), exception.SubscriberType);
        Assert.IsType<InvalidOperationException>(exception.InnerException);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldWrapSingleAttemptFailure()
    {
        var exception = await Assert.ThrowsAsync<RetryExhaustedException>(
            () => RetryExecutor.ExecuteAsync(
                static (_, _) => ValueTask.FromException(new InvalidOperationException("once")),
                state: 0,
                new RetryPolicy(1, TimeSpan.Zero, TimeSpan.Zero),
                typeof(RetryExecutorTests),
                onRetry: null,
                CancellationToken.None).AsTask());

        Assert.Equal(1, exception.Attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldNotRetryCancellation()
    {
        var attempts = 0;
        using var cancellationTokenSource = new CancellationTokenSource();
        await cancellationTokenSource.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => RetryExecutor.ExecuteAsync(
                (_, token) =>
                {
                    attempts++;
                    token.ThrowIfCancellationRequested();
                    return ValueTask.CompletedTask;
                },
                state: 0,
                FastPolicy,
                typeof(RetryExecutorTests),
                onRetry: null,
                cancellationTokenSource.Token).AsTask());

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldPassStateToOperation()
    {
        var received = string.Empty;

        await RetryExecutor.ExecuteAsync(
            (state, _) =>
            {
                received = state;
                return ValueTask.CompletedTask;
            },
            "payload",
            FastPolicy,
            typeof(RetryExecutorTests),
            onRetry: null,
            CancellationToken.None);

        Assert.Equal("payload", received);
    }
}
