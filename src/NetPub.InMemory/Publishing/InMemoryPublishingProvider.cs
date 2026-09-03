using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;
using NetPub.Publishing;

namespace NetPub.InMemory.Publishing;

/// <summary>
/// Publishes messages by dispatching them synchronously to the in-memory subscribers of their type.
/// </summary>
public sealed class InMemoryPublishingProvider(
    InMemoryConfiguration configuration,
    IInMemoryMessageDispatcher dispatcher) : IPublishingProvider
{
    public bool CanPublish(Type messageType) => configuration.HasSubscribersFor(messageType);

    public async ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!configuration.SubscriptionsByMessageType.TryGetValue(typeof(TMessage), out var subscription))
        {
            throw new InvalidOperationException(
                $"No in-memory subscriber is registered for message type '{typeof(TMessage).FullName}'.");
        }

        using var activity = NetPubDiagnostics.StartPublishActivity(
            NetPubDiagnostics.InMemorySystem,
            typeof(TMessage).Name,
            typeof(TMessage));

        await subscription.DispatchAsync(dispatcher, message, cancellationToken).ConfigureAwait(false);

        NetPubDiagnostics.RecordPublished(NetPubDiagnostics.InMemorySystem, typeof(TMessage).Name, typeof(TMessage));
    }
}