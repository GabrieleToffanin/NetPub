using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using NetPub.AzureServiceBus.Configuration;
using NetPub.Contracts.Messaging;
using System.Text.Json;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

public sealed class AzureServiceBusMessageDispatcher(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration configuration,
    IServiceScopeFactory serviceScopeFactory) : IMessageDispatcher, IHostedService
{
    private readonly IList<ServiceBusProcessor> _processors = new List<ServiceBusProcessor>();

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        CreateQueueProcessors();
        CreateTopicProcessors();
        await StartProcessorsAsync(cancellationToken);
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var processor in _processors)
        {
            await StopProcessorAsync(processor, cancellationToken);
        }

        _processors.Clear();
    }

    public async ValueTask DispatchAsync<TMessage, TPayload>(
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        var typedMessage = DeserializeMessage<TMessage>(message);
        using var scope = serviceScopeFactory.CreateScope();
        var subscribers = ResolveSubscribers<TMessage, TPayload>(scope);

        foreach (var subscriber in subscribers)
        {
            await subscriber.HandleAsync(typedMessage, cancellationToken);
        }
    }

    private void CreateQueueProcessors()
    {
        var registrationsByMessageType = configuration.SubscriberConfigurations
            .Where(IsQueueSubscriber)
            .GroupBy(GetMessageType);

        foreach (var registrations in registrationsByMessageType)
        {
            var registration = registrations.First();
            var queueName = GetQueueName(registration);
            var processor = serviceBusClient.CreateProcessor(
                queueName,
                CreateProcessorOptions());

            AddProcessor(processor, registration);
        }
    }

    private void CreateTopicProcessors()
    {
        var registrationsByMessageType = configuration.SubscriberConfigurations
            .Where(IsTopicSubscriber)
            .GroupBy(GetMessageType);

        foreach (var registrations in registrationsByMessageType)
        {
            var registration = registrations.First();
            var topicName = GetTopicName(registration);
            var subscriptionName = GetSubscriptionName(registration);
            var subscriberCount = GetSubscriberCount(registrations);
            var processor = serviceBusClient.CreateProcessor(
                topicName,
                subscriptionName,
                CreateProcessorOptions(subscriberCount));

            AddProcessor(processor, registration);
        }
    }

    private void AddProcessor(
        ServiceBusProcessor processor,
        ISubscriberConfiguration registration)
    {
        var dispatchableSubscription = GetDispatchableSubscription(registration);
        processor.ProcessMessageAsync += args =>
            ProcessMessageAsync(dispatchableSubscription, args);
        processor.ProcessErrorAsync += ProcessErrorAsync;
        _processors.Add(processor);
    }

    private async Task StartProcessorsAsync(CancellationToken cancellationToken)
    {
        foreach (var processor in _processors)
        {
            await processor.StartProcessingAsync(cancellationToken);
        }
    }

    private static async Task StopProcessorAsync(
        ServiceBusProcessor processor,
        CancellationToken cancellationToken)
    {
        await processor.StopProcessingAsync(cancellationToken);
        await processor.DisposeAsync();
    }

    private async Task ProcessMessageAsync(
        IDispatchableSubscription dispatchableSubscription,
        ProcessMessageEventArgs args)
    {
        try
        {
            await dispatchableSubscription.DispatchAsync(
                this,
                args.Message,
                args.CancellationToken);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken);
        }
        catch
        {
            await args.AbandonMessageAsync(
                args.Message,
                cancellationToken: args.CancellationToken);
            throw;
        }
    }

    private static Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        Console.WriteLine($"Error processing message: {args.Exception}");
        return Task.CompletedTask;
    }

    private static bool IsQueueSubscriber(ISubscriberConfiguration registration) =>
        registration.GetTransport() == SubscriberTransport.Queue;

    private static bool IsTopicSubscriber(ISubscriberConfiguration registration) =>
        registration.GetTransport() == SubscriberTransport.Topic;

    private static Type GetMessageType(ISubscriberConfiguration registration) =>
        registration.GetMessageType();

    private string GetQueueName(ISubscriberConfiguration registration)
    {
        if (configuration.QueueNamesByMessageType.TryGetValue(
                registration.GetMessageType(),
                out var queueName))
        {
            return queueName;
        }

        throw new InvalidOperationException(
            $"No queue is configured for message type '{registration.GetMessageType().FullName}'.");
    }

    private string GetTopicName(ISubscriberConfiguration registration)
    {
        if (configuration.TopicNamesByMessageType.TryGetValue(
                registration.GetMessageType(),
                out var topicName))
        {
            return topicName;
        }

        throw new InvalidOperationException(
            $"No topic is configured for message type '{registration.GetMessageType().FullName}'.");
    }

    private static string GetSubscriptionName(ISubscriberConfiguration registration)
    {
        var subscriptionConfiguration =
            registration.GetSubscriptionConfiguration()
            ?? throw new InvalidOperationException(
                $"No subscription is configured for message type '{registration.GetMessageType().FullName}'.");

        return subscriptionConfiguration.SubscriptionName;
    }

    private static int GetSubscriberCount(
        IEnumerable<ISubscriberConfiguration> registrations) =>
        registrations.Max(registration => registration.GetSubscriberCount());

    private static IDispatchableSubscription GetDispatchableSubscription(
        ISubscriberConfiguration registration) =>
        registration as IDispatchableSubscription
        ?? throw new InvalidOperationException(
            $"Subscriber configuration for message type '{registration.GetMessageType().FullName}' cannot dispatch messages.");

    private static ServiceBusProcessorOptions CreateProcessorOptions(
        int maxConcurrentCalls = 1) =>
        new()
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = maxConcurrentCalls
        };

    private static TMessage DeserializeMessage<TMessage>(ServiceBusReceivedMessage message)
    {
        try
        {
            return message.Body.ToObjectFromJson<TMessage>()
                ?? throw new InvalidOperationException(
                    $"The message body deserialized to null for message type '{typeof(TMessage).FullName}'.");
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException(
                $"The message body could not be deserialized as '{typeof(TMessage).FullName}'.",
                exception);
        }
    }

    private static IReadOnlyCollection<ISubscriber<TMessage, TPayload>> ResolveSubscribers<
        TMessage,
        TPayload>(IServiceScope scope)
        where TMessage : Message<TPayload>
    {
        var subscribers = scope.ServiceProvider
            .GetServices<ISubscriber<TMessage, TPayload>>()
            .ToArray();

        if (subscribers.Length == 0)
        {
            throw new InvalidOperationException(
                $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");
        }

        return subscribers;
    }
}
