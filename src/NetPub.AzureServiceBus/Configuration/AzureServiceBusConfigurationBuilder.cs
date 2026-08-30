using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Shared;

namespace NetPub.AzureServiceBus.Configuration;

public sealed record AzureServiceBusConfigurationBuilder
{
    private readonly AzureServiceBusConfiguration _azureServiceBusConfiguration = new();
    private readonly IList<CreateQueueOptions> _queueConfigurations = new List<CreateQueueOptions>();
    private readonly IList<CreateTopicOptions> _topicConfigurations = new List<CreateTopicOptions>();
    private readonly IList<CreateSubscriptionOptions> _subscriptionConfigurations =
        new List<CreateSubscriptionOptions>();
    private readonly IList<ISubscriberConfiguration> _subscriberConfigurations =
        new List<ISubscriberConfiguration>();
    private readonly IDictionary<Type, CreateSubscriptionOptions>
        _topicSubscriptionsByMessageType = new Dictionary<Type, CreateSubscriptionOptions>();
    private readonly IDictionary<Type, string> _queueNamesByMessageType =
        new Dictionary<Type, string>();
    private readonly IDictionary<Type, string> _topicNamesByMessageType =
        new Dictionary<Type, string>();

    public void AddQueue<TMessage, TPayload>(
        Action<CreateQueueOptions> queueConfiguration)
        where TMessage : Message<TPayload> =>
        AddQueue(typeof(TMessage), queueConfiguration);

    public void AddQueue<TMessage>(
        Action<CreateQueueOptions> queueConfiguration)
        where TMessage : class, IMessage =>
        AddQueue(typeof(TMessage), queueConfiguration);

    private void AddQueue(
        Type messageType,
        Action<CreateQueueOptions> queueConfiguration)
    {
        ArgumentNullException.ThrowIfNull(queueConfiguration);

        EnsureMessageTypeHasNoTopic(messageType);

        if (_queueNamesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A queue is already registered for message type '{messageType.FullName}'.");
        }

        var queueOptions = new CreateQueueOptions(messageType.Name);
        queueConfiguration(queueOptions);

        _queueConfigurations.Add(queueOptions);
        _queueNamesByMessageType.Add(messageType, queueOptions.Name);
    }

    public void AddTopic<TMessage, TPayload>(
        Action<CreateTopicOptions> topicConfiguration)
        where TMessage : Message<TPayload> =>
        AddTopic(typeof(TMessage), topicConfiguration);

    public void AddTopic<TMessage>(
        Action<CreateTopicOptions> topicConfiguration)
        where TMessage : class, IMessage =>
        AddTopic(typeof(TMessage), topicConfiguration);

    private void AddTopic(
        Type messageType,
        Action<CreateTopicOptions> topicConfiguration)
    {
        ArgumentNullException.ThrowIfNull(topicConfiguration);

        EnsureMessageTypeHasNoQueue(messageType);

        if (_topicNamesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A topic is already registered for message type '{messageType.FullName}'.");
        }

        var topicOptions = new CreateTopicOptions(messageType.Name);
        topicConfiguration(topicOptions);

        _topicConfigurations.Add(topicOptions);
        _topicNamesByMessageType.Add(messageType, topicOptions.Name);
    }

    public void AddQueueSubscriber<TMessage, TPayload, TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        RegisterQueueSubscriber<TSubscriber>();

    public void AddQueueSubscriber<TSubscriber>()
        where TSubscriber : class, ISubscriberBase =>
        RegisterQueueSubscriber<TSubscriber>();

    public void AddSubscriber<TSubscriber>()
        where TSubscriber : class, ISubscriberBase =>
        AddSubscriber<TSubscriber>(null);

    public void AddSubscriber<TSubscriber>(
        Action<CreateSubscriptionOptions>? subscriptionConfiguration)
        where TSubscriber : class, ISubscriberBase
    {
        if (TSubscriber.GetTransport() == SubscriberTransport.Queue)
        {
            RegisterQueueSubscriber<TSubscriber>();
            return;
        }

        RegisterTopicSubscriber<TSubscriber>(
            TSubscriber.GetSubscriberCount(),
            subscriptionConfiguration);
    }

    public void AddTopicSubscriber<TMessage, TPayload, TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        AddTopicSubscriber<TMessage, TPayload, TSubscriber>(1);

    public void AddTopicSubscriber<TSubscriber>()
        where TSubscriber : class, ISubscriberBase =>
        AddTopicSubscriber<TSubscriber>(1);

    public void AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
        int subscriberCount)
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        RegisterTopicSubscriber<TSubscriber>(subscriberCount, null);

    public void AddTopicSubscriber<TSubscriber>(
        int subscriberCount)
        where TSubscriber : class, ISubscriberBase =>
        RegisterTopicSubscriber<TSubscriber>(subscriberCount, null);

    public void AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
        Action<CreateSubscriptionOptions> subscriptionConfiguration)
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
            subscriptionConfiguration,
            1);

    public void AddTopicSubscriber<TSubscriber>(
        Action<CreateSubscriptionOptions> subscriptionConfiguration)
        where TSubscriber : class, ISubscriberBase =>
        AddTopicSubscriber<TSubscriber>(
            subscriptionConfiguration,
            1);

    public void AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
        int subscriberCount,
        Action<CreateSubscriptionOptions> subscriptionConfiguration)
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriptionConfiguration);

        RegisterTopicSubscriber<TSubscriber>(
            subscriberCount,
            subscriptionConfiguration);
    }

    public void AddTopicSubscriber<TSubscriber>(
        int subscriberCount,
        Action<CreateSubscriptionOptions> subscriptionConfiguration)
        where TSubscriber : class, ISubscriberBase
    {
        ArgumentNullException.ThrowIfNull(subscriptionConfiguration);

        RegisterTopicSubscriber<TSubscriber>(
            subscriberCount,
            subscriptionConfiguration);
    }

    public void AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
        Action<CreateSubscriptionOptions> subscriptionConfiguration,
        int subscriberCount)
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload> =>
        AddTopicSubscriber<TMessage, TPayload, TSubscriber>(
            subscriberCount,
            subscriptionConfiguration);

    public void AddTopicSubscriber<TSubscriber>(
        Action<CreateSubscriptionOptions> subscriptionConfiguration,
        int subscriberCount)
        where TSubscriber : class, ISubscriberBase =>
        AddTopicSubscriber<TSubscriber>(
            subscriberCount,
            subscriptionConfiguration);

    internal AzureServiceBusConfiguration Build()
    {
        _azureServiceBusConfiguration.SubscriptionConfigurations = _subscriptionConfigurations;
        _azureServiceBusConfiguration.TopicConfigurations = _topicConfigurations;
        _azureServiceBusConfiguration.QueueConfigurations = _queueConfigurations;
        _azureServiceBusConfiguration.QueueNamesByMessageType = _queueNamesByMessageType;
        _azureServiceBusConfiguration.TopicNamesByMessageType = _topicNamesByMessageType;
        _azureServiceBusConfiguration.SubscriberConfigurations = _subscriberConfigurations;

        ValidateSubscriberConfigurations();
        return _azureServiceBusConfiguration;
    }

    private void ValidateSubscriberConfigurations()
    {
        foreach (var subscriberConfigurations in _subscriberConfigurations
                     .GroupBy(configuration => configuration.GetMessageType()))
        {
            EnsureSingleSubscriberTransport(subscriberConfigurations);

            var subscriberConfiguration = subscriberConfigurations.First();
            if (subscriberConfiguration.GetTransport() == SubscriberTransport.Queue)
            {
                ValidateQueueSubscriber(subscriberConfigurations.Key);
                continue;
            }

            ValidateTopicSubscriber(
                subscriberConfigurations.Key,
                subscriberConfiguration);
        }
    }

    private void ValidateQueueSubscriber(Type messageType)
    {
        if (!_queueNamesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"No queue is configured for message type '{messageType.FullName}'.");
        }
    }

    private void ValidateTopicSubscriber(
        Type messageType,
        ISubscriberConfiguration subscriberConfiguration)
    {
        if (!_topicNamesByMessageType.TryGetValue(messageType, out var topicName))
        {
            throw new InvalidOperationException(
                $"No topic is configured for message type '{messageType.FullName}'.");
        }

        var subscriptionConfiguration =
            subscriberConfiguration.GetSubscriptionConfiguration()
            ?? throw new InvalidOperationException(
                $"No subscription is configured for message type '{messageType.FullName}'.");
        subscriptionConfiguration.TopicName = topicName;
    }

    private void RegisterQueueSubscriber<TSubscriber>()
        where TSubscriber : class, ISubscriberBase
    {
        var registration = CreateSubscriberRegistration<TSubscriber>(
            SubscriberTransport.Queue,
            null,
            1);
        EnsureSubscriberRegistrationMatchesSubscriber<TSubscriber>(registration);
        EnsureSubscriberIsNotRegistered(registration);

        _subscriberConfigurations.Add(registration);
    }

    private void RegisterTopicSubscriber<TSubscriber>(
        int subscriberCount,
        Action<CreateSubscriptionOptions>? subscriptionConfiguration)
        where TSubscriber : class, ISubscriberBase
    {
        ValidateSubscriberCount(subscriberCount);
        var messageType = TSubscriber.GetMessageType();
        EnsureSubscriberIsNotRegistered(messageType, typeof(TSubscriber));

        var options = GetOrCreateTopicSubscription(messageType);
        subscriptionConfiguration?.Invoke(options);

        var registration = CreateSubscriberRegistration<TSubscriber>(
            SubscriberTransport.Topic,
            options,
            subscriberCount);
        EnsureSubscriberRegistrationMatchesSubscriber<TSubscriber>(registration);

        _subscriberConfigurations.Add(registration);
    }

    private static ISubscriberConfiguration CreateSubscriberRegistration<TSubscriber>(
        SubscriberTransport transport,
        CreateSubscriptionOptions? subscriptionConfiguration,
        int subscriberCount)
        where TSubscriber : class, ISubscriberBase =>
        TSubscriber.MakeSubscription(
                typeof(TSubscriber),
                transport,
                subscriptionConfiguration,
                subscriberCount)
            ?? throw new InvalidOperationException(
                $"Subscriber type '{typeof(TSubscriber).FullName}' returned a null registration.");

    private CreateSubscriptionOptions GetOrCreateTopicSubscription(Type messageType)
    {
        if (_topicSubscriptionsByMessageType.TryGetValue(
                messageType,
                out var subscriptionConfiguration))
        {
            return subscriptionConfiguration;
        }

        subscriptionConfiguration = new CreateSubscriptionOptions(
            GetTopicName(messageType),
            messageType.Name);
        _topicSubscriptionsByMessageType.Add(
            messageType,
            subscriptionConfiguration);
        _subscriptionConfigurations.Add(subscriptionConfiguration);

        return subscriptionConfiguration;
    }

    private string GetTopicName(Type messageType) =>
        _topicNamesByMessageType.TryGetValue(messageType, out var topicName)
            ? topicName
            : messageType.Name;

    private void EnsureSubscriberIsNotRegistered(
        ISubscriberConfiguration registration)
    {
        EnsureSubscriberIsNotRegistered(
            registration.GetMessageType(),
            registration.GetImplementationType());
    }

    private void EnsureSubscriberIsNotRegistered(
        Type messageType,
        Type subscriberType)
    {
        if (_subscriberConfigurations.Any(registration =>
                registration.GetMessageType() == messageType &&
                registration.GetImplementationType() == subscriberType))
        {
            throw new InvalidOperationException(
                $"Subscriber '{subscriberType.FullName}' is already registered for message type '{messageType.FullName}'.");
        }
    }

    private static void EnsureSubscriberRegistrationMatchesSubscriber<TSubscriber>(
        ISubscriberConfiguration registration)
        where TSubscriber : class, ISubscriberBase
    {
        if (registration.GetMessageType() != TSubscriber.GetMessageType() ||
            registration.GetImplementationType() != typeof(TSubscriber))
        {
            throw new InvalidOperationException(
                $"Subscriber registration did not create the expected registration for '{typeof(TSubscriber).FullName}'.");
        }
    }

    private void EnsureMessageTypeHasNoTopic(Type messageType)
    {
        if (_topicNamesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A topic is already registered for message type '{messageType.FullName}'.");
        }
    }

    private void EnsureMessageTypeHasNoQueue(Type messageType)
    {
        if (_queueNamesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A queue is already registered for message type '{messageType.FullName}'.");
        }
    }

    private static void EnsureSingleSubscriberTransport(
        IEnumerable<ISubscriberConfiguration> subscriberConfigurations)
    {
        var configurations = subscriberConfigurations.ToArray();
        if (configurations
            .Select(configuration => configuration.GetTransport())
            .Distinct()
            .Count() > 1)
        {
            var messageType = configurations[0].GetMessageType();
            throw new InvalidOperationException(
                $"Message type '{messageType.FullName}' cannot be registered with both a queue and a topic.");
        }
    }

    private static void ValidateSubscriberCount(int subscriberCount)
    {
        if (subscriberCount < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(subscriberCount),
                subscriberCount,
                "The subscriber count must be greater than zero.");
        }
    }
}
