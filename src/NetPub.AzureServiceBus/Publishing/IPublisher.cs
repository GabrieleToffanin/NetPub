using Azure.Messaging.ServiceBus;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Publishing;

public interface IPublisher
{
    ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : class, IMessage;

    ValueTask PublishAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default) 
        where TMessage : Message<TPayload>;
}