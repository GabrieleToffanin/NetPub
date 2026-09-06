namespace NetPub.Contracts.Resilience;

/// <summary>
/// Invokes a subscriber operation according to a <see cref="RetryPolicy"/>.
/// </summary>
/// <remarks>
/// The operation receives an explicit state so that callers can pass a <c>static</c> lambda and
/// avoid allocating a closure on the hot path. A completed first attempt never allocates.
/// </remarks>
public static class RetryExecutor
{
    /// <summary>
    /// Invoked before waiting for the next attempt, with the failure, the number of attempts made so
    /// far and the delay that is about to elapse.
    /// </summary>
    public delegate void RetryCallback(Type subscriberType, Exception exception, int attempts, TimeSpan delay);

    public static ValueTask ExecuteAsync<TState>(
        Func<TState, CancellationToken, ValueTask> operation,
        TState state,
        RetryPolicy policy,
        Type subscriberType,
        RetryCallback? onRetry,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(subscriberType);

        return policy.MaxAttempts == 1
            ? ExecuteOnceAsync(operation, state, subscriberType, cancellationToken)
            : ExecuteWithRetriesAsync(operation, state, policy, subscriberType, onRetry, cancellationToken);
    }

    /// <summary>
    /// Runs an operation producing a result under the same policy as
    /// <see cref="ExecuteAsync{TState}"/>; the result of the successful attempt is returned.
    /// </summary>
    public static ValueTask<TResult> ExecuteAsync<TState, TResult>(
        Func<TState, CancellationToken, ValueTask<TResult>> operation,
        TState state,
        RetryPolicy policy,
        Type subscriberType,
        RetryCallback? onRetry,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(subscriberType);

        return policy.MaxAttempts == 1
            ? ExecuteOnceAsync(operation, state, subscriberType, cancellationToken)
            : ExecuteWithRetriesAsync(operation, state, policy, subscriberType, onRetry, cancellationToken);
    }

    private static async ValueTask ExecuteOnceAsync<TState>(
        Func<TState, CancellationToken, ValueTask> operation,
        TState state,
        Type subscriberType,
        CancellationToken cancellationToken)
    {
        try
        {
            await operation(state, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new RetryExhaustedException(subscriberType, 1, exception);
        }
    }

    private static async ValueTask ExecuteWithRetriesAsync<TState>(
        Func<TState, CancellationToken, ValueTask> operation,
        TState state,
        RetryPolicy policy,
        Type subscriberType,
        RetryCallback? onRetry,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1;; attempt++)
        {
            try
            {
                await operation(state, cancellationToken).ConfigureAwait(false);

                return;
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (attempt >= policy.MaxAttempts)
                {
                    throw new RetryExhaustedException(subscriberType, attempt, exception);
                }

                var delay = policy.GetDelay(attempt);
                onRetry?.Invoke(subscriberType, exception, attempt, delay);

                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                }
            }
        }
    }

    private static async ValueTask<TResult> ExecuteOnceAsync<TState, TResult>(
        Func<TState, CancellationToken, ValueTask<TResult>> operation,
        TState state,
        Type subscriberType,
        CancellationToken cancellationToken)
    {
        try
        {
            return await operation(state, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new RetryExhaustedException(subscriberType, 1, exception);
        }
    }

    private static async ValueTask<TResult> ExecuteWithRetriesAsync<TState, TResult>(
        Func<TState, CancellationToken, ValueTask<TResult>> operation,
        TState state,
        RetryPolicy policy,
        Type subscriberType,
        RetryCallback? onRetry,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1;; attempt++)
        {
            try
            {
                return await operation(state, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                if (attempt >= policy.MaxAttempts)
                {
                    throw new RetryExhaustedException(subscriberType, attempt, exception);
                }

                var delay = policy.GetDelay(attempt);
                onRetry?.Invoke(subscriberType, exception, attempt, delay);

                if (delay > TimeSpan.Zero)
                {
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                }
            }
        }
    }
}
