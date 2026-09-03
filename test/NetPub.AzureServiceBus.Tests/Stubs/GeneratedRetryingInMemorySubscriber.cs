using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Tests.Stubs;

public record RetryingSampleMessage(
    string Id,
    string Source,
    RetryingSamplePayload Payload)
    : Message<RetryingSamplePayload>(Id, Source, Payload);

public record RetryingSamplePayload(int FailuresBeforeSuccess);

/// <summary>
/// Fails <see cref="RetryingSamplePayload.FailuresBeforeSuccess"/> times before succeeding, so tests can
/// observe the generated retry policy end to end.
/// </summary>
[HandlesMessage<RetryingSampleMessage>]
[Provider(MessagingProvider.InMemory)]
[Retry(3, InitialDelayMilliseconds = 1, MaxDelayMilliseconds = 5)]
public sealed partial class GeneratedRetryingInMemorySubscriber(RetryAttemptRecorder recorder)
{
    public ValueTask HandleAsync(
        RetryingSampleMessage message,
        CancellationToken cancellationToken = default)
    {
        var attempt = recorder.Record();
        if (attempt <= message.Payload.FailuresBeforeSuccess)
        {
            throw new InvalidOperationException($"Attempt {attempt} failed.");
        }

        return ValueTask.CompletedTask;
    }
}

public sealed class RetryAttemptRecorder
{
    private int _attempts;

    public int Attempts => _attempts;

    public int Record() => Interlocked.Increment(ref _attempts);
}
