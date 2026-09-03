using System.Collections.Concurrent;
using NetPub.Contracts.Messaging;

namespace NetPub.Publishing;

/// <summary>
/// Routes a message to every registered <see cref="IPublishingProvider"/> that knows its type.
/// </summary>
/// <remarks>
/// Provider configurations are immutable once the container is built, so the set of providers
/// accepting a message type is resolved once and cached per type.
/// </remarks>
public sealed class Publisher(IEnumerable<IPublishingProvider> providers) : IPublisher
{
    private readonly IPublishingProvider[] _providers = providers.ToArray();

    private readonly ConcurrentDictionary<Type, IPublishingProvider[]> _routes = new();

    public ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : class, IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        return PublishToProvidersAsync(message, cancellationToken);
    }

    public ValueTask PublishAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        return PublishToProvidersAsync(message, cancellationToken);
    }

    private ValueTask PublishToProvidersAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        var route = GetRoute(typeof(TMessage));

        return route.Length switch
        {
            0 => throw new InvalidOperationException(
                $"No publisher is configured for message type '{typeof(TMessage).FullName}'."),
            1 => route[0].PublishAsync(message, cancellationToken),
            _ => PublishToManyAsync(route, message, cancellationToken)
        };
    }

    private static async ValueTask PublishToManyAsync<TMessage>(
        IPublishingProvider[] route,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        foreach (var provider in route)
        {
            await provider.PublishAsync(message, cancellationToken).ConfigureAwait(false);
        }
    }

    private IPublishingProvider[] GetRoute(Type messageType) =>
        _routes.TryGetValue(messageType, out var route)
            ? route
            : _routes.GetOrAdd(messageType, ResolveRoute, _providers);

    private static IPublishingProvider[] ResolveRoute(Type messageType, IPublishingProvider[] providers)
    {
        var route = new List<IPublishingProvider>(providers.Length);
        foreach (var provider in providers)
        {
            if (provider.CanPublish(messageType))
            {
                route.Add(provider);
            }
        }

        return route.ToArray();
    }
}