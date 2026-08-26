using Azure.Messaging.ServiceBus;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Subscribing;

internal abstract class SubscriberRegistration
{
    public abstract Type MessageType { get; }

    public abstract Type ServiceType { get; }

    public abstract Type ImplementationType { get; }

    public abstract ValueTask DispatchAsync(
        IMessageDispatcher dispatcher,
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken);

    public static SubscriberRegistration Create<TMessage, TPayload, TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        new TypedSubscriberRegistration<TMessage, TPayload, TSubscriber>();

    private sealed class TypedSubscriberRegistration<TMessage, TPayload, TSubscriber>
        : SubscriberRegistration
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload>
    {
        public override Type MessageType => typeof(TMessage);

        public override Type ServiceType => typeof(ISubscriber<TMessage, TPayload>);

        public override Type ImplementationType => typeof(TSubscriber);

        public override ValueTask DispatchAsync(
            IMessageDispatcher dispatcher,
            ServiceBusReceivedMessage message,
            CancellationToken cancellationToken) =>
            dispatcher.DispatchAsync<TMessage, TPayload>(message, cancellationToken);
    }
}
