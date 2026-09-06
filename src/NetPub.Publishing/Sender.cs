using System.Collections.Concurrent;
using NetPub.Contracts.Messaging;

namespace NetPub.Publishing;

/// <summary>
/// Routes a message to the single <see cref="ISendingProvider"/> that knows its type and returns
/// the result produced by its subscriber.
/// </summary>
/// <remarks>
/// The route is resolved from the runtime type of the message — the call site only knows it as
/// <see cref="IMessage{TResult}"/> — and cached, because provider configurations are immutable once
/// the container is built.
/// </remarks>
public sealed class Sender(IEnumerable<ISendingProvider> providers) : ISender
{
    private readonly ISendingProvider[] _providers = providers.ToArray();

    private readonly ConcurrentDictionary<Type, ISendingProvider> _routes = new();

    public ValueTask<TResult> SendAsync<TResult>(
        IMessage<TResult> message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(message);

        return GetRoute(message.GetType()).SendAsync(message, cancellationToken);
    }

    private ISendingProvider GetRoute(Type messageType) =>
        _routes.TryGetValue(messageType, out var route)
            ? route
            : _routes.GetOrAdd(messageType, ResolveRoute, _providers);

    private static ISendingProvider ResolveRoute(Type messageType, ISendingProvider[] providers)
    {
        ISendingProvider? route = null;
        foreach (var provider in providers)
        {
            if (!provider.CanSend(messageType))
            {
                continue;
            }

            if (route is not null)
            {
                throw new InvalidOperationException(
                    $"More than one provider can send message type '{messageType.FullName}'.");
            }

            route = provider;
        }

        return route ?? throw new InvalidOperationException(
            $"No sender is configured for message type '{messageType.FullName}'.");
    }
}
