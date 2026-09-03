using System.Collections.Concurrent;
using Azure.Messaging.ServiceBus;
using NetPub.AzureServiceBus.Configuration;
using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Serialization;
using NetPub.Publishing;

namespace NetPub.AzureServiceBus.Publishing;

/// <summary>
/// Publishes messages to the queue or topic bound to their type, caching one sender per entity.
/// </summary>
/// <remarks>
/// The body is serialized into a pooled buffer that is returned once the SDK has sent the message.
/// <see cref="ServiceBusMessage.MessageId"/> and <see cref="ServiceBusMessage.CorrelationId"/> carry
/// <see cref="IMessage.Id"/>, which enables broker side duplicate detection, while
/// <see cref="ServiceBusMessage.Subject"/> carries the message type name.
/// </remarks>
public sealed class AzureServiceBusPublishingProvider(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration configuration) : IPublishingProvider, IAsyncDisposable
{
    private const string JsonContentType = "application/json";

    /// <summary>
    /// Application property holding <see cref="IMessage.Source"/>.
    /// </summary>
    public const string SourceProperty = "netpub.source";

    private readonly ConcurrentDictionary<string, ServiceBusSender> _senders =
        new(StringComparer.Ordinal);

    public bool CanPublish(Type messageType) =>
        configuration.TryGetDestinationName(messageType, out _);

    public async ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        if (!configuration.TryGetDestinationName(typeof(TMessage), out var destinationName))
        {
            throw new InvalidOperationException(
                $"No Azure Service Bus entity is configured for message type '{typeof(TMessage).FullName}'.");
        }

        using var activity = NetPubDiagnostics.StartPublishActivity(
            NetPubDiagnostics.AzureServiceBusSystem,
            destinationName,
            typeof(TMessage));
        using var body = MessageSerializer.Serialize(message, configuration.SerializerOptions);

        var serviceBusMessage = new ServiceBusMessage(BinaryData.FromBytes(body.Memory))
        {
            ContentType = JsonContentType,
            MessageId = message.Id,
            CorrelationId = message.Id,
            Subject = typeof(TMessage).Name
        };
        serviceBusMessage.ApplicationProperties[SourceProperty] = message.Source;

        await GetSender(destinationName)
            .SendMessageAsync(serviceBusMessage, cancellationToken)
            .ConfigureAwait(false);

        NetPubDiagnostics.RecordPublished(
            NetPubDiagnostics.AzureServiceBusSystem,
            destinationName,
            typeof(TMessage));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var sender in _senders.Values)
        {
            await sender.DisposeAsync().ConfigureAwait(false);
        }

        _senders.Clear();
    }

    private ServiceBusSender GetSender(string destinationName)
    {
        if (_senders.TryGetValue(destinationName, out var sender))
        {
            return sender;
        }

        var createdSender = serviceBusClient.CreateSender(destinationName);
        if (_senders.TryAdd(destinationName, createdSender))
        {
            return createdSender;
        }

        // Another publisher won the race: release the extra sender and reuse the cached one.
        _ = createdSender.DisposeAsync();

        return _senders[destinationName];
    }
}