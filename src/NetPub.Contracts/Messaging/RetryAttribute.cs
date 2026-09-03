namespace NetPub.Contracts.Messaging;

/// <summary>
/// Retries the handler of a subscriber in-process, with exponential backoff, before the message is
/// dead-lettered.
/// </summary>
/// <param name="maxAttempts">Total number of attempts, including the first one. Must be positive.</param>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class RetryAttribute(int maxAttempts) : Attribute
{
    public int MaxAttempts { get; } = maxAttempts;

    /// <summary>
    /// Delay before the second attempt, in milliseconds. Doubles after every failure.
    /// </summary>
    public int InitialDelayMilliseconds { get; set; } = 200;

    /// <summary>
    /// Upper bound of the delay between two attempts, in milliseconds.
    /// </summary>
    public int MaxDelayMilliseconds { get; set; } = 30_000;
}
