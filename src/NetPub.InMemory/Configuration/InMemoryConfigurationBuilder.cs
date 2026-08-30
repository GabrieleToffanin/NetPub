using NetPub.Contracts.Messaging;
using NetPub.InMemory.Subscribing;

namespace NetPub.InMemory.Configuration;

public sealed class InMemoryConfigurationBuilder
{
    private readonly IList<IInMemorySubscriberConfiguration> _subscriberConfigurations =
        new List<IInMemorySubscriberConfiguration>();

    public void AddSubscriber<TMessage, TPayload, TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, IInMemorySubscriber<TMessage, TPayload> =>
        AddSubscriber<TSubscriber>();

    public void AddSubscriber<TSubscriber>()
        where TSubscriber : class, IInMemorySubscriberBase
    {
        var registration = TSubscriber.MakeSubscription(typeof(TSubscriber))
            ?? throw new InvalidOperationException(
                $"Subscriber type '{typeof(TSubscriber).FullName}' returned a null registration.");

        EnsureSubscriberRegistrationMatchesSubscriber<TSubscriber>(registration);
        EnsureSubscriberIsNotRegistered(registration);

        _subscriberConfigurations.Add(registration);
    }

    internal InMemoryConfiguration Build() =>
        new()
        {
            SubscriberConfigurations = _subscriberConfigurations
        };

    private void EnsureSubscriberIsNotRegistered(
        IInMemorySubscriberConfiguration registration)
    {
        if (_subscriberConfigurations.Any(existing =>
                existing.GetMessageType() == registration.GetMessageType() &&
                existing.GetImplementationType() == registration.GetImplementationType()))
        {
            throw new InvalidOperationException(
                $"Subscriber '{registration.GetImplementationType().FullName}' is already registered " +
                $"for message type '{registration.GetMessageType().FullName}'.");
        }
    }

    private static void EnsureSubscriberRegistrationMatchesSubscriber<TSubscriber>(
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
