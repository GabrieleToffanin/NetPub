using NetPub.Contracts.Resilience;

namespace NetPub.Contracts.Tests.Resilience;

/// <summary>
/// The overload returning a value backs the in-memory request/response path, so it has to keep the
/// exact same semantics as the void one while carrying the result of the successful attempt.
/// </summary>
public sealed class RetryExecutorResultTests
{
    private static readonly RetryPolicy FastPolicy = new(3, TimeSpan.Zero, TimeSpan.Zero);

    [Fact]
    public async Task ExecuteAsync_ShouldReturnTheResultOfTheFirstAttempt()
    {
        var attempts = 0;

        var result = await RetryExecutor.ExecuteAsync(
            (_, _) =>
            {
                attempts++;
                return ValueTask.FromResult("answer");
            },
            state: 0,
            FastPolicy,
            typeof(RetryExecutorResultTests),
            onRetry: null,
            CancellationToken.None);

        Assert.Equal("answer", result);
        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldReturnTheResultOfTheAttemptThatSucceeds()
    {
        var attempts = 0;
        var retries = new List<(int Attempts, TimeSpan Delay)>();

        var result = await RetryExecutor.ExecuteAsync(
            (_, _) => ++attempts < 3
                ? ValueTask.FromException<int>(new InvalidOperationException($"failure {attempts}"))
                : ValueTask.FromResult(attempts),
            state: 0,
            new RetryPolicy(5, TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(2)),
            typeof(RetryExecutorResultTests),
            (_, _, made, delay) => retries.Add((made, delay)),
            CancellationToken.None);

        Assert.Equal(3, result);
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
                    return ValueTask.FromException<int>(new InvalidOperationException("always"));
                },
                state: 0,
                FastPolicy,
                typeof(RetryExecutorResultTests),
                onRetry: null,
                CancellationToken.None).AsTask());

        Assert.Equal(3, attempts);
        Assert.Equal(3, exception.Attempts);
        Assert.Equal(typeof(RetryExecutorResultTests), exception.SubscriberType);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldWrapSingleAttemptFailure()
    {
        var exception = await Assert.ThrowsAsync<RetryExhaustedException>(
            () => RetryExecutor.ExecuteAsync(
                static (_, _) => ValueTask.FromException<int>(new InvalidOperationException("once")),
                state: 0,
                new RetryPolicy(1, TimeSpan.Zero, TimeSpan.Zero),
                typeof(RetryExecutorResultTests),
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
                    return ValueTask.FromResult(0);
                },
                state: 0,
                FastPolicy,
                typeof(RetryExecutorResultTests),
                onRetry: null,
                cancellationTokenSource.Token).AsTask());

        Assert.Equal(1, attempts);
    }

    [Fact]
    public async Task ExecuteAsync_ShouldRejectNullArguments()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(
            () => RetryExecutor.ExecuteAsync(
                (Func<int, CancellationToken, ValueTask<int>>)null!,
                state: 0,
                FastPolicy,
                typeof(RetryExecutorResultTests),
                onRetry: null,
                CancellationToken.None).AsTask());

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => RetryExecutor.ExecuteAsync(
                static (_, _) => ValueTask.FromResult(0),
                state: 0,
                null!,
                typeof(RetryExecutorResultTests),
                onRetry: null,
                CancellationToken.None).AsTask());
    }
}
