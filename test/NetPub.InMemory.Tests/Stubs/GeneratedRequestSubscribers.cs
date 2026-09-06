using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Tests.Stubs;

/// <summary>
/// The generator adds <c>IInMemorySubscriber&lt;GetOrderSummaryMessage, OrderQuery, OrderSummary&gt;</c>
/// to the base list because the message declares a result.
/// </summary>
[HandlesMessage<GetOrderSummaryMessage>]
[Provider(MessagingProvider.InMemory)]
public sealed partial class GetOrderSummarySubscriber(ScopeRecorder recorder)
{
    public ValueTask<OrderSummary> HandleAsync(
        GetOrderSummaryMessage message,
        CancellationToken cancellationToken = default)
    {
        recorder.Record(message.Payload.OrderNumber);

        return ValueTask.FromResult(new OrderSummary(message.Payload.OrderNumber, 42.5m));
    }
}

[HandlesMessage<CountItemsMessage>]
[Provider(MessagingProvider.InMemory)]
public sealed partial class CountItemsSubscriber
{
    public ValueTask<int> HandleAsync(
        CountItemsMessage message,
        CancellationToken cancellationToken = default) =>
        ValueTask.FromResult(message.Payload.OrderNumber.Length);
}

[HandlesMessage<RetryingRequestMessage>]
[Provider(MessagingProvider.InMemory)]
[Retry(3, InitialDelayMilliseconds = 1, MaxDelayMilliseconds = 5)]
public sealed partial class RetryingRequestSubscriber(RetryAttemptRecorder recorder)
{
    public ValueTask<string> HandleAsync(
        RetryingRequestMessage message,
        CancellationToken cancellationToken = default)
    {
        var attempt = recorder.Record();
        if (attempt <= message.Payload.FailuresBeforeSuccess)
        {
            throw new InvalidOperationException($"Attempt {attempt} failed.");
        }

        return ValueTask.FromResult($"succeeded on attempt {attempt}");
    }
}

[HandlesMessage<CancellableRequestMessage>]
[Provider(MessagingProvider.InMemory)]
public sealed partial class CancellableRequestSubscriber
{
    public async ValueTask<string> HandleAsync(
        CancellableRequestMessage message,
        CancellationToken cancellationToken = default)
    {
        await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);

        return "never";
    }
}

/// <summary>
/// Records the order numbers a subscriber received and how many scopes were created for them.
/// </summary>
public sealed class ScopeRecorder
{
    private readonly List<string> _received = [];

    public IReadOnlyList<string> Received => _received;

    public void Record(string orderNumber)
    {
        lock (_received)
        {
            _received.Add(orderNumber);
        }
    }
}
