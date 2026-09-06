using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;

namespace NetPub.InMemory.Publishing;

/// <summary>
/// Runs the request/response exchange of a message against its single in-memory subscriber.
/// </summary>
public sealed class InMemorySendingProvider(
    InMemoryConfiguration configuration,
    IInMemoryMessageDispatcher dispatcher) : ISendingProvider
{
    public bool CanSend(Type messageType) => configuration.HasRequestFor(messageType);

    public async ValueTask<TResult> SendAsync<TResult>(
        IMessage<TResult> message,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(message);

        var messageType = message.GetType();
        if (!configuration.RequestsByMessageType.TryGetValue(messageType, out var registration))
        {
            throw new InvalidOperationException(
                $"No in-memory subscriber is registered for message type '{messageType.FullName}'.");
        }

        // The registration is closed over the result type declared by the message, so a mismatch
        // means the caller inferred a different TResult than the one the subscriber returns.
        if (registration is not IDispatchableInMemoryRequest<TResult> request)
        {
            throw new InvalidOperationException(
                $"The subscriber of message type '{messageType.FullName}' does not return " +
                $"'{typeof(TResult).FullName}'.");
        }

        using var activity = NetPubDiagnostics.StartPublishActivity(
            NetPubDiagnostics.InMemorySystem,
            messageType.Name,
            messageType);

        var result = await request.DispatchAsync(dispatcher, message, cancellationToken)
            .ConfigureAwait(false);

        NetPubDiagnostics.RecordPublished(NetPubDiagnostics.InMemorySystem, messageType.Name, messageType);

        return result;
    }
}
