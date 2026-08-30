using System.Text.Json;
using Azure.Messaging.ServiceBus;
using NetPub.AzureServiceBus.Configuration;
using NetPub.Contracts.Messaging;
using NetPub.InMemory.Configuration;
using NetPub.InMemory.Subscribing;

namespace NetPub.Publishing;

public class Publisher(
    ServiceBusClient? serviceBusClient = null,
    AzureServiceBusConfiguration? azureServiceBusConfiguration = null,
    InMemoryConfiguration? inMemoryConfiguration = null,
    IInMemoryMessageDispatcher? inMemoryMessageDispatcher = null) : IPublisher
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
        where TMessage : class, IMessage
    {
        var wasAzureServiceBusPublishing =
            await TryPublishAzureServiceBusMessage(messageType, message, cancellationToken);

        var wasInMemoryPublishing =
            await TryPublishInMemoryMessage(messageType, message, cancellationToken);

        if (!wasAzureServiceBusPublishing && !wasInMemoryPublishing)
        {
            throw new InvalidOperationException(
                $"No publisher is configured for message type '{messageType.FullName}'.");
        }
    }

    private async ValueTask<bool> TryPublishInMemoryMessage<TMessage>(
        Type messageType,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        var inMemorySubscriberConfiguration = inMemoryConfiguration?
            .SubscriberConfigurations
            .FirstOrDefault(config => config.GetMessageType() == messageType);

        if (inMemorySubscriberConfiguration is not null)
        {
            if (inMemoryMessageDispatcher is null)
            {
                throw new InvalidOperationException(
                    "In-memory messaging is not configured for the current service collection.");
            }

            var dispatchableSubscription =
                inMemorySubscriberConfiguration as IDispatchableInMemorySubscription
                ?? throw new InvalidOperationException(
                    $"Subscriber configuration for message type '{messageType.FullName}' " +
                    "cannot dispatch messages.");

            await dispatchableSubscription.DispatchAsync(
                inMemoryMessageDispatcher,
                message,
                cancellationToken);

            return true;
        }

        return false;
    }

    private async ValueTask<bool> TryPublishAzureServiceBusMessage<TMessage>(
        Type messageType,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class, IMessage
    {
        var azureDestinationName = ResolveAzureDestinationName(messageType);

        if (azureDestinationName is not null)
        {
            var client = serviceBusClient
                ?? throw new InvalidOperationException(
                    "Azure Service Bus is not configured for the current service collection.");

            await SendMessageAsync(
                client,
                azureDestinationName,
                message,
                cancellationToken);

            return true;
        }

        return false;
    }

    private string? ResolveAzureDestinationName(Type messageType)
    {
        if (azureServiceBusConfiguration is not null &&
            azureServiceBusConfiguration.QueueNamesByMessageType.TryGetValue(
                messageType,
                out var queueName))
        {
            return queueName;
        }

        if (azureServiceBusConfiguration is not null &&
            azureServiceBusConfiguration.TopicNamesByMessageType.TryGetValue(
                messageType,
                out var topicName))
        {
            return topicName;
        }

        return null;
    }

    private async ValueTask SendMessageAsync<TMessage>(
        ServiceBusClient client,
        string destinationName,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : class
    {
        await using var sender = client.CreateSender(destinationName);
        var serviceBusMessage = new ServiceBusMessage(
            BinaryData.FromString(JsonSerializer.Serialize(message)));

        await sender.SendMessageAsync(serviceBusMessage, cancellationToken);
    }
}