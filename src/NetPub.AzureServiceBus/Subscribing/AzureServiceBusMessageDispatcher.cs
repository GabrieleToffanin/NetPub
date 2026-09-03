using System.Diagnostics;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetPub.AzureServiceBus.Configuration;
using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Serialization;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Subscribing;

/// <summary>
/// Runs one <see cref="ServiceBusProcessor"/> per subscribed message type and dispatches every
/// received message to the subscribers registered for it.
/// </summary>
/// <remarks>
/// Subscribers carrying a <see cref="RetryPolicy"/> are retried in-process while the message lock
/// is held; once the policy is exhausted the message is dead-lettered. Subscribers without a policy
/// abandon the message so that the broker redelivers it up to its <c>MaxDeliveryCount</c>.
/// </remarks>
public sealed partial class AzureServiceBusMessageDispatcher(
    ServiceBusClient serviceBusClient,
    AzureServiceBusConfiguration configuration,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<AzureServiceBusMessageDispatcher>? logger = null)
    : IMessageDispatcher, IHostedService
{
    private const string RetryExhaustedReason = "RetryExhausted";

    private readonly ILogger _logger =
        logger ?? NullLogger<AzureServiceBusMessageDispatcher>.Instance;

    private readonly IReadOnlyDictionary<Type, RetryPolicy> _retryPolicies =
        configuration.RetryPoliciesBySubscriberType;

    private readonly List<ServiceBusProcessor> _processors = [];

    private RetryExecutor.RetryCallback? _onRetry;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        CreateQueueProcessors();
        CreateTopicProcessors();

        foreach (var processor in _processors)
        {
            await processor.StartProcessingAsync(cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var processor in _processors)
        {
            await processor.StopProcessingAsync(cancellationToken).ConfigureAwait(false);
            await processor.DisposeAsync().ConfigureAwait(false);
        }

        _processors.Clear();
    }

    public async ValueTask DispatchAsync<TMessage, TPayload>(
        ServiceBusReceivedMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        var typedMessage = MessageSerializer.Deserialize<TMessage>(
            message.Body.ToMemory().Span,
            configuration.SerializerOptions);

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var subscribers = scope.ServiceProvider
            .GetRequiredService<IEnumerable<ISubscriber<TMessage, TPayload>>>();

        // The default container materializes IEnumerable<T> as an array: iterate it without boxing.
        if (subscribers is ISubscriber<TMessage, TPayload>[] array)
        {
            if (array.Length == 0)
            {
                ThrowNoSubscriber<TMessage>();
            }

            foreach (var subscriber in array)
            {
                await InvokeAsync(subscriber, typedMessage, cancellationToken).ConfigureAwait(false);
            }

            return;
        }

        var handled = false;
        foreach (var subscriber in subscribers)
        {
            handled = true;
            await InvokeAsync(subscriber, typedMessage, cancellationToken).ConfigureAwait(false);
        }

        if (!handled)
        {
            ThrowNoSubscriber<TMessage>();
        }
    }

    private ValueTask InvokeAsync<TMessage, TPayload>(
        ISubscriber<TMessage, TPayload> subscriber,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : Message<TPayload>
    {
        if (_retryPolicies.Count == 0 ||
            !_retryPolicies.TryGetValue(subscriber.GetType(), out var policy))
        {
            return subscriber.HandleAsync(message, cancellationToken);
        }

        return RetryExecutor.ExecuteAsync(
            static (state, token) => state.Subscriber.HandleAsync(state.Message, token),
            (Subscriber: subscriber, Message: message),
            policy,
            subscriber.GetType(),
            _onRetry ??= OnRetry,
            cancellationToken);
    }

    private void OnRetry(Type subscriberType, Exception exception, int attempts, TimeSpan delay)
    {
        NetPubDiagnostics.RecordRetry(NetPubDiagnostics.AzureServiceBusSystem, subscriberType);
        LogRetrying(exception, subscriberType, attempts, delay);
    }

    private void CreateQueueProcessors()
    {
        foreach (var subscribers in GroupSubscribersByMessageType(SubscriberTransport.Queue))
        {
            var entityPath = GetEntityName(configuration.QueueNamesByMessageType, subscribers.Key, "queue");
            var processor = serviceBusClient.CreateProcessor(
                entityPath,
                CreateProcessorOptions(GetConcurrency(subscribers)));

            AddProcessor(processor, entityPath, subscribers.First());
        }
    }

    private void CreateTopicProcessors()
    {
        foreach (var subscribers in GroupSubscribersByMessageType(SubscriberTransport.Topic))
        {
            var registration = subscribers.First();
            var topicName = GetEntityName(configuration.TopicNamesByMessageType, subscribers.Key, "topic");
            var processor = serviceBusClient.CreateProcessor(
                topicName,
                GetSubscriptionName(registration),
                CreateProcessorOptions(GetConcurrency(subscribers)));

            AddProcessor(processor, topicName, registration);
        }
    }

    private IEnumerable<IGrouping<Type, ISubscriberConfiguration>> GroupSubscribersByMessageType(
        SubscriberTransport transport) =>
        configuration.SubscriberConfigurations
            .Where(subscriber => subscriber.GetTransport() == transport)
            .GroupBy(static subscriber => subscriber.GetMessageType());

    private static int GetConcurrency(IEnumerable<ISubscriberConfiguration> subscribers) =>
        subscribers.Max(static subscriber => subscriber.GetSubscriberCount());

    private void AddProcessor(
        ServiceBusProcessor processor,
        string entityPath,
        ISubscriberConfiguration registration)
    {
        var subscription = registration as IDispatchableSubscription
            ?? throw new InvalidOperationException(
                $"Subscriber configuration for message type '{registration.GetMessageType().FullName}' cannot dispatch messages.");
        var binding = new ProcessorBinding(entityPath, registration.GetMessageType(), subscription);

        processor.ProcessMessageAsync += args => ProcessMessageAsync(binding, args);
        processor.ProcessErrorAsync += ProcessErrorAsync;
        _processors.Add(processor);
    }

    private async Task ProcessMessageAsync(ProcessorBinding binding, ProcessMessageEventArgs args)
    {
        using var activity = NetPubDiagnostics.StartProcessActivity(
            NetPubDiagnostics.AzureServiceBusSystem,
            binding.EntityPath,
            binding.MessageType);
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;

        try
        {
            await binding.Subscription.DispatchAsync(this, args.Message, args.CancellationToken)
                .ConfigureAwait(false);
            await args.CompleteMessageAsync(args.Message, args.CancellationToken)
                .ConfigureAwait(false);
            succeeded = true;
        }
        catch (RetryExhaustedException exception)
        {
            LogDeadLettering(exception, binding.EntityPath, exception.SubscriberType, exception.Attempts);
            await args.DeadLetterMessageAsync(
                    args.Message,
                    RetryExhaustedReason,
                    exception.InnerException?.Message ?? exception.Message,
                    args.CancellationToken)
                .ConfigureAwait(false);
        }
        catch
        {
            await args.AbandonMessageAsync(args.Message, cancellationToken: args.CancellationToken)
                .ConfigureAwait(false);
            throw;
        }
        finally
        {
            NetPubDiagnostics.RecordProcessed(
                NetPubDiagnostics.AzureServiceBusSystem,
                binding.EntityPath,
                binding.MessageType,
                Stopwatch.GetElapsedTime(startedAt),
                succeeded);
        }
    }

    private Task ProcessErrorAsync(ProcessErrorEventArgs args)
    {
        LogProcessingError(args.Exception, args.EntityPath, args.ErrorSource);

        return Task.CompletedTask;
    }

    private static string GetEntityName(
        IReadOnlyDictionary<Type, string> namesByMessageType,
        Type messageType,
        string entityKind) =>
        namesByMessageType.TryGetValue(messageType, out var name)
            ? name
            : throw new InvalidOperationException(
                $"No {entityKind} is configured for message type '{messageType.FullName}'.");

    private static string GetSubscriptionName(ISubscriberConfiguration registration) =>
        registration.GetSubscriptionConfiguration()?.SubscriptionName
        ?? throw new InvalidOperationException(
            $"No subscription is configured for message type '{registration.GetMessageType().FullName}'.");

    private static ServiceBusProcessorOptions CreateProcessorOptions(int maxConcurrentCalls) =>
        new()
        {
            AutoCompleteMessages = false,
            MaxConcurrentCalls = maxConcurrentCalls,
            PrefetchCount = maxConcurrentCalls
        };

    private static void ThrowNoSubscriber<TMessage>() =>
        throw new InvalidOperationException(
            $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Error processing messages from '{EntityPath}' ({ErrorSource})")]
    private partial void LogProcessingError(
        Exception exception,
        string entityPath,
        ServiceBusErrorSource errorSource);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Subscriber '{SubscriberType}' failed (attempt {Attempts}); retrying in {Delay}")]
    private partial void LogRetrying(Exception exception, Type subscriberType, int attempts, TimeSpan delay);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Dead-lettering message from '{EntityPath}': subscriber '{SubscriberType}' failed {Attempts} time(s)")]
    private partial void LogDeadLettering(
        Exception exception,
        string entityPath,
        Type subscriberType,
        int attempts);

    private sealed record ProcessorBinding(
        string EntityPath,
        Type MessageType,
        IDispatchableSubscription Subscription);
}