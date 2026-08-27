using Azure.Messaging.ServiceBus;
using NetPub.AzureServiceBus.Configuration;
using System.Text.Json;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Publishing;

public class AzureServiceBusPublisher(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration azureServiceBusConfiguration) : IPublisher
{
    public async ValueTask PublishAsync<TMessage>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : class, IMessage
    {
        ArgumentNullException.ThrowIfNull(message);

        await PublishMessageAsync(
            typeof(TMessage),
            message,
            cancellationToken);
    }

    public async ValueTask PublishAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default) 
            where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        await PublishMessageAsync(
            typeof(TMessage),
            message,
            cancellationToken);
    }

    private async ValueTask PublishMessageAsync<TMessage>(
        Type messageType,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class
    {
        var destinationName = ResolveDestinationName(messageType);
        await SendMessageAsync(
            destinationName,
            message,
            cancellationToken);
    }

    private string ResolveDestinationName(Type messageType)
    {
        if (azureServiceBusConfiguration.QueueNamesByMessageType.TryGetValue(
                messageType,
                out var queueName))
        {
            return queueName;
        }

        if (azureServiceBusConfiguration.TopicNamesByMessageType.TryGetValue(
                messageType,
                out var topicName))
        {
            return topicName;
        }

        throw new InvalidOperationException(
            $"No queue is configured for message type '{messageType.FullName}', and no topic is configured.");
    }

    private async ValueTask SendMessageAsync<TMessage>(
        string destinationName,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class
    {
        await using var sender = serviceBusClient.CreateSender(destinationName);
        var serviceBusMessage = new ServiceBusMessage(
            BinaryData.FromString(JsonSerializer.Serialize(message)));

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }
}