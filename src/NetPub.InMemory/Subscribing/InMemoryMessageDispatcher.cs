using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using NetPub.Contracts.Diagnostics;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.InMemory.Configuration;

namespace NetPub.InMemory.Subscribing;

/// <summary>
/// Invokes every in-memory subscriber of a message inside a dedicated service scope, honouring the
/// <see cref="RetryPolicy"/> of each subscriber.
/// </summary>
public sealed partial class InMemoryMessageDispatcher(
    IServiceScopeFactory serviceScopeFactory,
    InMemoryConfiguration configuration,
    ILogger<InMemoryMessageDispatcher>? logger = null) : IInMemoryMessageDispatcher
{
    private readonly ILogger _logger = logger ?? NullLogger<InMemoryMessageDispatcher>.Instance;

    private readonly IReadOnlyDictionary<Type, RetryPolicy> _retryPolicies =
        configuration.RetryPoliciesBySubscriberType;

    private RetryExecutor.RetryCallback? _onRetry;

    public async ValueTask DispatchAsync<TMessage, TPayload>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(message);

        using var activity = NetPubDiagnostics.StartProcessActivity(
            NetPubDiagnostics.InMemorySystem,
            typeof(TMessage).Name,
            typeof(TMessage));
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;

        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var subscribers = scope.ServiceProvider
                .GetRequiredService<IEnumerable<IInMemorySubscriber<TMessage, TPayload>>>();

            // The default container materializes IEnumerable<T> as an array: iterate it without boxing.
            if (subscribers is IInMemorySubscriber<TMessage, TPayload>[] array)
            {
                if (array.Length == 0)
                {
                    ThrowNoSubscriber<TMessage>();
                }

                foreach (var subscriber in array)
                {
                    await InvokeAsync(subscriber, message, cancellationToken).ConfigureAwait(false);
                }
            }
            else
            {
                var handled = false;
                foreach (var subscriber in subscribers)
                {
                    handled = true;
                    await InvokeAsync(subscriber, message, cancellationToken).ConfigureAwait(false);
                }

                if (!handled)
                {
                    ThrowNoSubscriber<TMessage>();
                }
            }

            succeeded = true;
        }
        finally
        {
            NetPubDiagnostics.RecordProcessed(
                NetPubDiagnostics.InMemorySystem,
                typeof(TMessage).Name,
                typeof(TMessage),
                Stopwatch.GetElapsedTime(startedAt),
                succeeded);
        }
    }

    public async ValueTask<TResult> DispatchAsync<TMessage, TPayload, TResult>(
        TMessage message,
        CancellationToken cancellationToken = default)
        where TMessage : Message<TPayload, TResult>
    {
        ArgumentNullException.ThrowIfNull(message);

        using var activity = NetPubDiagnostics.StartProcessActivity(
            NetPubDiagnostics.InMemorySystem,
            typeof(TMessage).Name,
            typeof(TMessage));
        var startedAt = Stopwatch.GetTimestamp();
        var succeeded = false;

        try
        {
            await using var scope = serviceScopeFactory.CreateAsyncScope();
            var subscriber = scope.ServiceProvider
                .GetService<IInMemorySubscriber<TMessage, TPayload, TResult>>();
            if (subscriber is null)
            {
                ThrowNoSubscriber<TMessage>();
            }

            var result = await InvokeAsync<TMessage, TPayload, TResult>(
                    subscriber,
                    message,
                    cancellationToken)
                .ConfigureAwait(false);

            succeeded = true;

            return result;
        }
        finally
        {
            NetPubDiagnostics.RecordProcessed(
                NetPubDiagnostics.InMemorySystem,
                typeof(TMessage).Name,
                typeof(TMessage),
                Stopwatch.GetElapsedTime(startedAt),
                succeeded);
        }
    }

    private ValueTask InvokeAsync<TMessage, TPayload>(
        IInMemorySubscriber<TMessage, TPayload> subscriber,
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

    private ValueTask<TResult> InvokeAsync<TMessage, TPayload, TResult>(
        IInMemorySubscriber<TMessage, TPayload, TResult> subscriber,
        TMessage message,
        CancellationToken cancellationToken)
        where TMessage : Message<TPayload, TResult>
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
        NetPubDiagnostics.RecordRetry(NetPubDiagnostics.InMemorySystem, subscriberType);
        LogRetrying(exception, subscriberType, attempts, delay);
    }

    [DoesNotReturn]
    private static void ThrowNoSubscriber<TMessage>() =>
        throw new InvalidOperationException(
            $"No subscriber is registered for message type '{typeof(TMessage).FullName}'.");

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Subscriber '{SubscriberType}' failed (attempt {Attempts}); retrying in {Delay}")]
    private partial void LogRetrying(Exception exception, Type subscriberType, int attempts, TimeSpan delay);
}