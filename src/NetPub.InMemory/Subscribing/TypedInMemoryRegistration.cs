using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.InMemory.Subscribing;

public class TypedInMemoryRegistration <TMessage, TPayload>(Type inMemorySubscriberType)
    : IInMemorySubscriberConfiguration, IDispatchableInMemorySubscription
    where TMessage : Message<TPayload>, IMessage
{
    public Type GetMessageType() => typeof(TMessage);

    public Type GetServiceType() => typeof(IInMemorySubscriber<TMessage, TPayload>);

    public Type GetImplementationType() => inMemorySubscriberType;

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
                $"Message '{message.GetType().FullName}' cannot be dispatched as " +
                $"'{typeof(TMessage).FullName}'.");
        }

        return dispatcher.DispatchAsync<TMessage, TPayload>(
            typedMessage,
            cancellationToken);
    }
}