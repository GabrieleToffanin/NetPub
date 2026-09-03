namespace NetPub.Contracts.Resilience;

/// <summary>
/// Describes how many times a subscriber is invoked for the same message before giving up, and how
/// long to wait between two attempts.
/// </summary>
public sealed class RetryPolicy
{
    public RetryPolicy(int maxAttempts, TimeSpan initialDelay, TimeSpan maxDelay)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxAttempts, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(initialDelay.Ticks);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxDelay, initialDelay);

        MaxAttempts = maxAttempts;
        InitialDelay = initialDelay;
        MaxDelay = maxDelay;
    }

    /// <summary>
    /// Total number of attempts, including the first one.
    /// </summary>
    public int MaxAttempts { get; }

    public TimeSpan InitialDelay { get; }

    public TimeSpan MaxDelay { get; }

    /// <summary>
    /// Exponential backoff: the delay doubles after every failed attempt and is capped at
    /// <see cref="MaxDelay"/>.
    /// </summary>
    /// <param name="failedAttempts">Number of attempts that already failed (at least one).</param>
    public TimeSpan GetDelay(int failedAttempts)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(failedAttempts, 1);

        var shift = Math.Min(failedAttempts - 1, 30);
        var ticks = InitialDelay.Ticks * (1L << shift);

        return ticks < 0 || ticks > MaxDelay.Ticks ? MaxDelay : TimeSpan.FromTicks(ticks);
    }
}
