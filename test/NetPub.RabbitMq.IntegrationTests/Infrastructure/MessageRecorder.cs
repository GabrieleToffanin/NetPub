using System.Collections.Concurrent;

namespace NetPub.RabbitMq.IntegrationTests.Infrastructure;

/// <summary>
/// Collects the messages handled by the generated subscribers so that tests can await a
/// specific delivery without polling.
/// </summary>
public sealed class MessageRecorder
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<object>> _deliveries =
        new(StringComparer.Ordinal);

    private readonly ConcurrentDictionary<string, int> _attempts = new(StringComparer.Ordinal);

    /// <summary>
    /// Counts an invocation of <paramref name="handler"/> for <paramref name="messageId"/> and returns
    /// the attempt number, starting at one.
    /// </summary>
    public int CountAttempt(string handler, string messageId) =>
        _attempts.AddOrUpdate($"{handler}|{messageId}", 1, static (_, attempts) => attempts + 1);

    public int GetAttempts(string handler, string messageId) =>
        _attempts.GetValueOrDefault($"{handler}|{messageId}");

    public void Record(string handler, string messageId, object message) =>
        GetOrAddDelivery(handler, messageId).TrySetResult(message);

    public async Task<TMessage> WaitForAsync<TMessage>(
        string handler,
        string messageId,
        TimeSpan timeout)
    {
        var delivery = await GetOrAddDelivery(handler, messageId).Task.WaitAsync(timeout);

        return (TMessage)delivery;
    }

    private TaskCompletionSource<object> GetOrAddDelivery(string handler, string messageId) =>
        _deliveries.GetOrAdd(
            $"{handler}|{messageId}",
            static _ => new TaskCompletionSource<object>(
                TaskCreationOptions.RunContinuationsAsynchronously));
}