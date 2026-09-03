using System.Collections.Concurrent;
using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Serialization;
using NetPub.Publishing;
using NetPub.RabbitMq.Configuration;
using RabbitMQ.Client;

namespace NetPub.RabbitMq.Publishing;

/// <summary>
/// Publishes messages to the queue or exchange bound to their type over a bounded pool of channels.
/// </summary>
/// <remarks>
/// Publisher confirmations are enabled: <see cref="PublishAsync{TMessage}"/> completes once the
/// broker has accepted the message. Exchange and routing key are pre-encoded once per message type
/// through <see cref="CachedString"/>, and the body is serialized into a pooled buffer that is
/// returned after the frame has been written. <see cref="IMessage.Id"/> travels as
/// <c>message_id</c>/<c>correlation_id</c>, <see cref="IMessage.Source"/> as <c>app_id</c>.
/// </remarks>
public sealed class RabbitMqPublishingProvider(
    RabbitMqConnectionAccessor connectionAccessor,
    RabbitMqConfiguration configuration) : IPublishingProvider, IAsyncDisposable
{
    private const string JsonContentType = "application/json";

    private readonly RabbitMqChannelPool _channels = new(
        connectionAccessor,
        configuration.PublishChannelCount,
        new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true));

    private readonly ConcurrentDictionary<Type, PublishRoute> _routes = new();

    public bool CanPublish(Type messageType) =>
        configuration.TryGetDestination(messageType, out _);

    public async ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        var route = GetRoute(typeof(TMessage));
        using var activity = NetPubDiagnostics.StartPublishActivity(
            NetPubDiagnostics.RabbitMqSystem,
            route.DestinationName,
            typeof(TMessage));
        using var body = MessageSerializer.Serialize(message, configuration.SerializerOptions);

        var properties = new BasicProperties
        {
            ContentType = JsonContentType,
            DeliveryMode = DeliveryModes.Persistent,
            Type = route.MessageTypeName,
            MessageId = message.Id,
            CorrelationId = message.Id,
            AppId = message.Source
        };

        var channel = await _channels.RentAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await channel.BasicPublishAsync(
                    route.Exchange,
                    route.RoutingKey,
                    mandatory: false,
                    properties,
                    body.Memory,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            await _channels.ReturnAsync(channel).ConfigureAwait(false);
        }

        NetPubDiagnostics.RecordPublished(
            NetPubDiagnostics.RabbitMqSystem,
            route.DestinationName,
            typeof(TMessage));
    }

    public ValueTask DisposeAsync() => _channels.DisposeAsync();

    private PublishRoute GetRoute(Type messageType) =>
        _routes.TryGetValue(messageType, out var route)
            ? route
            : _routes.GetOrAdd(messageType, ResolveRoute, configuration);

    private static PublishRoute ResolveRoute(Type messageType, RabbitMqConfiguration configuration)
    {
        if (!configuration.TryGetDestination(messageType, out var destination))
        {
            throw new InvalidOperationException(
                $"No RabbitMQ entity is configured for message type '{messageType.FullName}'.");
        }

        return new PublishRoute(
            new CachedString(destination.Exchange),
            new CachedString(destination.RoutingKey),
            destination.Name,
            messageType.Name);
    }

    private sealed record PublishRoute(
        CachedString Exchange,
        CachedString RoutingKey,
        string DestinationName,
        string MessageTypeName);
}