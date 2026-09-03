using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

internal sealed class TypedInMemorySubscriberRegistration<TMessage, TPayload>(
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    Type subscriberType)
    : IInMemorySubscriberConfiguration, IDispatchableInMemorySubscription
    where TMessage : Message<TPayload>
{
    [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    private readonly Type _subscriberType = subscriberType;

    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(IInMemorySubscriber<TMessage, TPayload>);

    [return: DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)]
    public Type GetImplementationType() => _subscriberType;

    public SubscriberTransport GetTransport() => SubscriberTransport.Memory;

    public ValueTask DispatchAsync(
        IInMemoryMessageDispatcher dispatcher,
        IMessage message,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(dispatcher);
        ArgumentNullException.ThrowIfNull(message);

        if (message is not TMessage typedMessage)
        {
            throw new InvalidOperationException(
                $"Message '{message.GetType().FullName}' cannot be dispatched as '{typeof(TMessage).FullName}'.");
        }

        return dispatcher.DispatchAsync<TMessage, TPayload>(typedMessage, cancellationToken);
    }
}