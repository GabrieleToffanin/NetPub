using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Serialization;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Configuration;
using RabbitMQ.Client;

namespace NetPub.RabbitMq.Subscribing;

/// <summary>
/// Consumes one channel per subscribed message type and dispatches every delivery to the
/// subscribers registered for it.
/// </summary>
/// <remarks>
/// Deliveries are acknowledged only after every subscriber succeeded. Subscribers carrying a
/// <see cref="RetryPolicy"/> are retried in-process; once the policy is exhausted the delivery is
/// rejected without requeue so that the queue's dead letter exchange receives it. Other failures
/// are rejected honouring the <c>RequeueOnFailure</c> option of the entity.
/// </remarks>
public sealed partial class RabbitMqMessageDispatcher(
    RabbitMqConnectionAccessor connectionAccessor,
    RabbitMqConfiguration configuration,
    IServiceScopeFactory serviceScopeFactory,
    ILogger<RabbitMqMessageDispatcher>? logger = null)
    : IRabbitMqMessageDispatcher, IHostedService
{
    private readonly ILogger _logger = logger ?? NullLogger<RabbitMqMessageDispatcher>.Instance;

    private readonly IReadOnlyDictionary<Type, RetryPolicy> _retryPolicies =
        configuration.RetryPoliciesBySubscriberType;

    private readonly List<ActiveConsumer> _consumers = [];

    private RetryExecutor.RetryCallback? _onRetry;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var connection = await connectionAccessor.GetConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var consumer in DescribeConsumers())
        {
            await StartConsumerAsync(connection, consumer, cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        foreach (var consumer in _consumers)
        {
            if (consumer.Channel.IsOpen)
            {
                // Stop new deliveries first so in-flight handlers can still ack on an open channel.
                await consumer.Channel.BasicCancelAsync(consumer.ConsumerTag, noWait: false, cancellationToken)
                    .ConfigureAwait(false);
                await consumer.Channel.CloseAsync(cancellationToken).ConfigureAwait(false);
            }

            await consumer.Channel.DisposeAsync().ConfigureAwait(false);
        }

        _consumers.Clear();
    }

    public async ValueTask DispatchAsync<TMessage, TPayload>(
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        // The body is only valid until the consumer callback yields: deserialize before any await.
        var typedMessage = MessageSerializer.Deserialize<TMessage>(
            body.Span,
            configuration.SerializerOptions);

        await using var scope = serviceScopeFactory.CreateAsyncScope();
        var subscribers = scope.ServiceProvider
            .GetRequiredService<IEnumerable<IRabbitMqSubscriber<TMessage, TPayload>>>();

        // The default container materializes IEnumerable<T> as an array: iterate it without boxing.
        if (subscribers is IRabbitMqSubscriber<TMessage, TPayload>[] array)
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
        IRabbitMqSubscriber<TMessage, TPayload> subscriber,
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
        NetPubDiagnostics.RecordRetry(NetPubDiagnostics.RabbitMqSystem, subscriberType);
        LogRetrying(exception, subscriberType, attempts, delay);
    }

    private IEnumerable<ConsumerDescription> DescribeConsumers()
    {
        foreach (var subscribers in configuration.SubscriberConfigurations
                     .GroupBy(static subscriber => subscriber.GetMessageType()))
        {
            var registration = subscribers.First();
            var subscription = registration as IDispatchableRabbitMqSubscription
                ?? throw new InvalidOperationException(
                    $"Subscriber configuration for message type '{subscribers.Key.FullName}' cannot dispatch messages.");

            var concurrency = subscribers.Max(static subscriber => subscriber.GetSubscriberCount());

            yield return registration.GetTransport() == SubscriberTransport.Queue
                ? DescribeQueueConsumer(subscribers.Key, subscription, concurrency)
                : DescribeTopicConsumer(subscribers.Key, registration, subscription, concurrency);
        }
    }

    private ConsumerDescription DescribeQueueConsumer(
        Type messageType,
        IDispatchableRabbitMqSubscription subscription,
        int concurrency)
    {
        if (!configuration.QueuesByMessageType.TryGetValue(messageType, out var queue))
        {
            throw new InvalidOperationException(
                $"No queue is configured for message type '{messageType.FullName}'.");
        }

        return new ConsumerDescription(queue.Name, messageType, queue.RequeueOnFailure, concurrency, subscription);
    }

    private static ConsumerDescription DescribeTopicConsumer(
        Type messageType,
        IRabbitMqSubscriberConfiguration registration,
        IDispatchableRabbitMqSubscription subscription,
        int concurrency)
    {
        var options = registration.GetSubscriptionConfiguration()
            ?? throw new InvalidOperationException(
                $"No subscription is configured for message type '{messageType.FullName}'.");

        return new ConsumerDescription(options.Name, messageType, options.RequeueOnFailure, concurrency, subscription);
    }

    private async Task StartConsumerAsync(
        IConnection connection,
        ConsumerDescription description,
        CancellationToken cancellationToken)
    {
        var concurrency = checked((ushort)description.Concurrency);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: false,
            publisherConfirmationTrackingEnabled: false,
            consumerDispatchConcurrency: concurrency);

        var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken)
            .ConfigureAwait(false);

        try
        {
            await channel.BasicQosAsync(prefetchSize: 0, prefetchCount: concurrency, global: false, cancellationToken)
                .ConfigureAwait(false);

            var consumerTag = await channel.BasicConsumeAsync(
                    description.QueueName,
                    autoAck: false,
                    new DeliveryConsumer(channel, this, description),
                    cancellationToken)
                .ConfigureAwait(false);

            _consumers.Add(new ActiveConsumer(channel, consumerTag));
        }
        catch
        {
            await channel.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        ConsumerDescription description,
        ulong deliveryTag,
        ReadOnlyMemory<byte> body,
        CancellationToken cancellationToken)
    {
        using var activity = NetPubDiagnostics.StartProcessActivity(
            NetPubDiagnostics.RabbitMqSystem,
            description.QueueName,
            description.MessageType);
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;

        try
        {
            await description.Subscription.DispatchAsync(this, body, cancellationToken).ConfigureAwait(false);
            await channel.BasicAckAsync(deliveryTag, multiple: false, cancellationToken).ConfigureAwait(false);
            succeeded = true;
        }
        catch (RetryExhaustedException exception)
        {
            LogDeadLettering(exception, description.QueueName, exception.SubscriberType, exception.Attempts);
            await channel.BasicNackAsync(deliveryTag, multiple: false, requeue: false, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            LogProcessingError(exception, description.QueueName);
            await channel.BasicNackAsync(
                    deliveryTag,
                    multiple: false,
                    requeue: description.RequeueOnFailure,
                    cancellationToken)
                .ConfigureAwait(false);
        }
        finally
        {
            NetPubDiagnostics.RecordProcessed(
                NetPubDiagnostics.RabbitMqSystem,
                description.QueueName,
                description.MessageType,
                Stopwatch.GetElapsedTime(startedAt),
                succeeded);
        }
    }

    private static void ThrowNoSubscriber<TMessage>() =>
        throw new InvalidOperationException(
            $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Error processing a message from queue '{QueueName}'")]
    private partial void LogProcessingError(Exception exception, string queueName);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Subscriber '{SubscriberType}' failed (attempt {Attempts}); retrying in {Delay}")]
    private partial void LogRetrying(Exception exception, Type subscriberType, int attempts, TimeSpan delay);

    [LoggerMessage(
        Level = LogLevel.Error,
        Message = "Rejecting message from queue '{QueueName}' without requeue: subscriber '{SubscriberType}' failed {Attempts} time(s)")]
    private partial void LogDeadLettering(
        Exception exception,
        string queueName,
        Type subscriberType,
        int attempts);

    /// <summary>
    /// Receives deliveries with the raw AMQP arguments, avoiding the event args and delegate
    /// invocation of <see cref="RabbitMQ.Client.Events.AsyncEventingBasicConsumer"/>.
    /// </summary>
    private sealed class DeliveryConsumer(
        IChannel channel,
        RabbitMqMessageDispatcher dispatcher,
        ConsumerDescription description) : AsyncDefaultBasicConsumer(channel)
    {
        public override Task HandleBasicDeliverAsync(
            string consumerTag,
            ulong deliveryTag,
            bool redelivered,
            string exchange,
            string routingKey,
            IReadOnlyBasicProperties properties,
            ReadOnlyMemory<byte> body,
            CancellationToken cancellationToken = default) =>
            dispatcher.HandleDeliveryAsync(Channel, description, deliveryTag, body, cancellationToken);
    }

    private sealed record ConsumerDescription(
        string QueueName,
        Type MessageType,
        bool RequeueOnFailure,
        int Concurrency,
        IDispatchableRabbitMqSubscription Subscription);

    private sealed record ActiveConsumer(IChannel Channel, string ConsumerTag);
}