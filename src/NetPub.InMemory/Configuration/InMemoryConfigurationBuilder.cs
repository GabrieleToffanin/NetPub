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

    internal InMemoryConfiguration Build() =>
        new()
        {
            SubscriberConfigurations = [.. _subscribers],
            RetryPoliciesBySubscriberType = _retryPoliciesBySubscriberType.ToFrozenDictionary(),
            SubscriptionsByMessageType = _subscribers
                .GroupBy(static subscriber => subscriber.GetMessageType())
                .ToFrozenDictionary(
                    static group => group.Key,
                    static group => group.First() as IDispatchableInMemorySubscription
                        ?? throw new InvalidOperationException(
                            $"Subscriber configuration for message type '{group.Key.FullName}' cannot dispatch messages."))
        };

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