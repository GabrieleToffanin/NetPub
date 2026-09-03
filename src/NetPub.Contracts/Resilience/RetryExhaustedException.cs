namespace NetPub.Contracts.Resilience;

/// <summary>
/// Raised when a subscriber keeps failing after every attempt allowed by its <see cref="RetryPolicy"/>.
/// Providers dead-letter the message instead of redelivering it.
/// </summary>
public sealed class RetryExhaustedException(Type subscriberType, int attempts, Exception innerException)
    : Exception(
        $"Subscriber '{subscriberType.FullName}' failed {attempts} time(s); the message is dead-lettered.",
        innerException)
{
    public Type SubscriberType { get; } = subscriberType;

    public int Attempts { get; } = attempts;
}
