using Microsoft.Extensions.DependencyInjection;
using NetPub.Contracts.Messaging;

namespace NetPub.InMemory.Subscribing;

public sealed class InMemoryMessageDispatcher(
    IServiceScopeFactory serviceScopeFactory) : IInMemoryMessageDispatcher
{
    public async ValueTask DispatchAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        using var scope = serviceScopeFactory.CreateScope();
        var subscribers = scope.ServiceProvider
            .GetServices<IInMemorySubscriber<TMessage, TPayload>>()
            .ToArray();

        if (subscribers.Length == 0)
        {
            throw new InvalidOperationException(
                $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");
        }

        foreach (var subscriber in subscribers)
        {
            await subscriber.HandleAsync(message, cancellationToken);
        }
    }
}
