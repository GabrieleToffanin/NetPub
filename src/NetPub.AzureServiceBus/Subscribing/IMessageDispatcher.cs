using Azure.Messaging.ServiceBus;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Subscribing;

public interface IMessageDispatcher
{
    ValueTask DispatchAsync<TMessage, TPayload>(
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>;
}
