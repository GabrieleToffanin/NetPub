using Azure.Messaging.ServiceBus;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Configuration;
using System.Text.Json;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Publishing;

public class AzureServiceBusPublisher(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration azureServiceBusConfiguration) : IPublisher
{
    public async ValueTask PublishAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default) 
            where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        var messageType = message.GetType();
        if (!azureServiceBusConfiguration.QueueNamesByMessageType.TryGetValue(
                typeof(TMessage),
                out var queueName))
        {
            throw new InvalidOperationException(
                $"No queue is configured for message type '{messageType.FullName}'.");
        }

        await using var sender = serviceBusClient.CreateSender(queueName);
        var serviceBusMessage = new ServiceBusMessage(
            BinaryData.FromString(JsonSerializer.Serialize(message)));

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }
}