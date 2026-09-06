using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// The registration of a subscriber returning a result. It doubles as the publish bridge so that a
/// message with a result can also be published, in which case the result is discarded.
/// </summary>
internal sealed class TypedInMemoryRequestRegistration<TMessage, TPayload, TResult>(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type subscriberType)
    : IInMemorySubscriberConfiguration,
        IDispatchableInMemorySubscription,
        IDispatchableInMemoryRequest<TResult>
    where TMessage : Message<TPayload, TResult>
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    private readonly Type _subscriberType = subscriberType;

    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(IInMemorySubscriber<TMessage, TPayload, TResult>);

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public Type GetImplementationType() => _subscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Memory;

    public ValueTask<TResult> DispatchAsync(
        IInMemoryMessageDispatcher dispatcher,
        IMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(message);

        return dispatcher.DispatchAsync<TMessage, TPayload, TResult>(Cast(message), cancellationToken);
    }

    async ValueTask IDispatchableInMemorySubscription.DispatchAsync(
        IInMemoryMessageDispatcher dispatcher,
        IMessage message,
        CancellationToken cancellationToken)
    {
        await DispatchAsync(dispatcher, message, cancellationToken).ConfigureAwait(false);
    }

    private static TMessage Cast(IMessage message) =>
        message as TMessage ?? throw new InvalidOperationException(
            $"Message '{message.GetType().FullName}' cannot be dispatched as '{typeof(TMessage).FullName}'.");
}
