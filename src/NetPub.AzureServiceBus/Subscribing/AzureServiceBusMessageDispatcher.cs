using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.Contracts.Messaging;
using System.Text.Json;

namespace NetPub.AzureServiceBus.Subscribing;

public sealed class AzureServiceBusMessageDispatcher(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration configuration,
    IServiceScopeFactory serviceScopeFactory) : IMessageDispatcher, IHostedService
{
    private readonly IList<ServiceBusProcessor> _processors = new List<ServiceBusProcessor>();

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        foreach (var registrations in configuration.SubscriberConfigurations
                     .GroupBy(registration => registration.MessageType))
        {
            var registration = registrations.First();

            if (!configuration.QueueNamesByMessageType.TryGetValue(
                    registration.MessageType,
                    out var queueName))
            {
                throw new InvalidOperationException(
                    $"No queue is configured for message type '{registration.MessageType.FullName}'.");
            }

            var processor = serviceBusClient.CreateProcessor(
                queueName,
                new ServiceBusProcessorOptions
                {
                    AutoCompleteMessages = false
                });

            processor.ProcessMessageAsync += args =>
                ProcessMessageAsync(registration, args);
            
            processor.ProcessErrorAsync += args =>
            {
                // Log the error or handle it as needed
                Console.WriteLine($"Error processing message: {args.Exception}");
                return Task.CompletedTask;
            };

            _processors.Add(processor);
        }

        foreach (var processor in _processors)
        {
            await processor.StartProcessingAsync(cancellationToken);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var processor in _processors)
        {
            await processor.StopProcessingAsync(cancellationToken);
            await processor.DisposeAsync();
        }

        _processors.Clear();
    }

    public async ValueTask DispatchAsync<TMessage, TPayload>(
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        TMessage? typedMessage;
        try
        {
            typedMessage = message.Body.ToObjectFromJson<TMessage>();
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The message body could not be deserialized as '{typeof(TMessage).FullName}'.",
                exception);
        }

        if (typedMessage is null)
        {
            throw new InvalidOperationException(
                $"The message body deserialized to null for message type '{typeof(TMessage).FullName}'.");
        }

        using var scope = serviceScopeFactory.CreateScope();
        var subscribers = scope.ServiceProvider
            .GetServices<ISubscriber<TMessage, TPayload>>()
            .ToArray();

        if (subscribers.Length == 0)
        {
            throw new InvalidOperationException(
                $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");
        }

        foreach (var subscriber in subscribers)
        {
            await subscriber.HandleAsync(typedMessage, cancellationToken);
        }
    }

    private async Task ProcessMessageAsync(
        SubscriberRegistration registration,
        ProcessMessageEventArgs args)
    {
        try
        {
            await registration.DispatchAsync(this, args.Message, args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch
        {
            await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken);
            throw;
        }
    }
}
