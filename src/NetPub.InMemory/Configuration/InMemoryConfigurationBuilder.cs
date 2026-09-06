using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.InMemory.Subscribing;

namespace NetPub.InMemory.Configuration;

public sealed class InMemoryConfigurationBuilder
{
    private const DynamicallyAccessedMemberTypes SubscriberMembers =
        DynamicallyAccessedMemberTypes.PublicConstructors;

    private readonly List<IInMemorySubscriberConfiguration> _subscribers = [];
    private readonly Dictionary<Type, RetryPolicy> _retryPoliciesBySubscriberType = [];

    public void AddSubscriber<
        TMessage,
        TPayload,
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, IInMemorySubscriber<TMessage, TPayload> =>
        AddSubscriber<TSubscriber>();

    /// <summary>
    /// Registers the single subscriber returning <typeparamref name="TResult"/> for
    /// <typeparamref name="TMessage"/>.
    /// </summary>
    public void AddSubscriber<
        TMessage,
        TPayload,
        TResult,
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>()
        where TMessage : Message<TPayload, TResult>
        where TSubscriber : class, IInMemorySubscriber<TMessage, TPayload, TResult> =>
        AddSubscriber<TSubscriber>();

    public void AddSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>()
        where TSubscriber : class, IInMemorySubscriberBase
    {
        var registration = TSubscriber.MakeSubscription(typeof(TSubscriber))
            ?? throw new InvalidOperationException(
                $"Subscriber type '{typeof(TSubscriber).FullName}' returned a null registration.");

        EnsureRegistrationMatchesSubscriber<TSubscriber>(registration);
        EnsureSubscriberIsNotRegistered(registration);

        _subscribers.Add(registration);
        if (TSubscriber.GetRetryPolicy() is { } retryPolicy)
        {
            _retryPoliciesBySubscriberType[typeof(TSubscriber)] = retryPolicy;
        }
    }

    internal InMemoryConfiguration Build()
    {
        var subscriptions = new Dictionary<Type, IDispatchableInMemorySubscription>();
        var requests = new Dictionary<Type, IDispatchableInMemoryRequest>();

        foreach (var group in _subscribers.GroupBy(static subscriber => subscriber.GetMessageType()))
        {
            var registrations = group.ToArray();
            var registration = registrations[0];

            if (registration is IDispatchableInMemoryRequest request)
            {
                EnsureSingleSubscriber(group.Key, registrations.Length);
                requests.Add(group.Key, request);
            }

            subscriptions.Add(
                group.Key,
                registration as IDispatchableInMemorySubscription
                    ?? throw new InvalidOperationException(
                        $"Subscriber configuration for message type '{group.Key.FullName}' cannot dispatch messages."));
        }

        return new()
        {
            SubscriberConfigurations = [.. _subscribers],
            RetryPoliciesBySubscriberType = _retryPoliciesBySubscriberType.ToFrozenDictionary(),
            SubscriptionsByMessageType = subscriptions.ToFrozenDictionary(),
            RequestsByMessageType = requests.ToFrozenDictionary()
        };
    }

    /// <summary>
    /// A message carrying a result can only have one subscriber: the result has a single caller.
    /// </summary>
    private static void EnsureSingleSubscriber(Type messageType, int subscriberCount)
    {
        if (subscriberCount > 1)
        {
            throw new InvalidOperationException(
                $"Message type '{messageType.FullName}' returns a result, so it must be handled by " +
                $"exactly one subscriber, but {subscriberCount} are registered.");
        }
    }

    private void EnsureSubscriberIsNotRegistered(IInMemorySubscriberConfiguration registration)
    {
        if (_subscribers.Any(existing =>
                existing.GetMessageType() == registration.GetMessageType() &&
                existing.GetImplementationType() == registration.GetImplementationType()))
        {
            throw new InvalidOperationException(
                $"Subscriber '{registration.GetImplementationType().FullName}' is already registered " +
                $"for message type '{registration.GetMessageType().FullName}'.");
        }
    }

    private static void EnsureRegistrationMatchesSubscriber<TSubscriber>(
        IInMemorySubscriberConfiguration registration)
        where TSubscriber : class, IInMemorySubscriberBase
    {
        if (registration.GetMessageType() != TSubscriber.GetMessageType() ||
            registration.GetImplementationType() != typeof(TSubscriber))
        {
            throw new InvalidOperationException(
                $"Subscriber registration did not create the expected registration for " +
                $"'{typeof(TSubscriber).FullName}'.");
        }
    }
}