using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using NetPub.Contracts.Messaging;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Serialization;
using NetPub.Contracts.Shared;
using NetPub.RabbitMq.Subscribing;

namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Collects queues, topics and subscribers and validates them into a
/// <see cref="RabbitMqConfiguration"/>.
/// </summary>
/// <remarks>
/// Entities registered through <see cref="AddQueue{TMessage}"/> and <see cref="AddTopic{TMessage}"/>
/// are explicit and win over the defaults requested by <see cref="EnsureQueue{TMessage}"/> and
/// <see cref="EnsureTopic{TMessage}"/>, regardless of the registration order. This lets several
/// generated modules contribute to the same builder without conflicts.
/// </remarks>
public sealed class RabbitMqConfigurationBuilder
{
    private const DynamicallyAccessedMemberTypes SubscriberMembers =
        DynamicallyAccessedMemberTypes.PublicConstructors;

    private readonly Dictionary<Type, RabbitMqQueueOptions> _queuesByMessageType = [];
    private readonly Dictionary<Type, RabbitMqTopicOptions> _topicsByMessageType = [];
    private readonly HashSet<Type> _defaultQueueMessageTypes = [];
    private readonly HashSet<Type> _defaultTopicMessageTypes = [];
    private readonly Dictionary<Type, RabbitMqSubscriptionOptions> _subscriptionsByMessageType = [];
    private readonly List<IRabbitMqSubscriberConfiguration> _subscribers = [];
    private readonly Dictionary<Type, RetryPolicy> _retryPoliciesBySubscriberType = [];
    private int _publishChannelCount = RabbitMqConfiguration.DefaultPublishChannelCount;
    private JsonSerializerOptions _serializerOptions = MessageSerializer.DefaultOptions;

    public void AddQueue<TMessage, TPayload>(Action<RabbitMqQueueOptions> configure)
        where TMessage : Message<TPayload> =>
        AddQueue(typeof(TMessage), configure);

    public void AddQueue<TMessage>(Action<RabbitMqQueueOptions> configure)
        where TMessage : class, IMessage =>
        AddQueue(typeof(TMessage), configure);

    /// <summary>
    /// Registers a queue named after <typeparamref name="TMessage"/> unless an entity is already
    /// configured for that message.
    /// </summary>
    public void EnsureQueue<TMessage>()
        where TMessage : class, IMessage =>
        _defaultQueueMessageTypes.Add(typeof(TMessage));

    public void AddTopic<TMessage, TPayload>(Action<RabbitMqTopicOptions> configure)
        where TMessage : Message<TPayload> =>
        AddTopic(typeof(TMessage), configure);

    public void AddTopic<TMessage>(Action<RabbitMqTopicOptions> configure)
        where TMessage : class, IMessage =>
        AddTopic(typeof(TMessage), configure);

    /// <summary>
    /// Registers an exchange named after <typeparamref name="TMessage"/> unless an entity is
    /// already configured for that message.
    /// </summary>
    public void EnsureTopic<TMessage>()
        where TMessage : class, IMessage =>
        _defaultTopicMessageTypes.Add(typeof(TMessage));

    /// <summary>
    /// Registers a subscriber using the transport and concurrency it declares.
    /// </summary>
    public void AddSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        Action<RabbitMqSubscriptionOptions>? subscriptionConfiguration = null)
        where TSubscriber : class, IRabbitMqSubscriberBase
    {
        if (TSubscriber.GetTransport() == SubscriberTransport.Queue)
        {
            RegisterQueueSubscriber<TSubscriber>(TSubscriber.GetSubscriberCount());
            return;
        }

        RegisterTopicSubscriber<TSubscriber>(
            TSubscriber.GetSubscriberCount(),
            subscriptionConfiguration);
    }

    public void AddQueueSubscriber<
        TMessage,
        TPayload,
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(int subscriberCount = 1)
        where TMessage : Message<TPayload>
        where TSubscriber : class, IRabbitMqSubscriber<TMessage, TPayload> =>
        RegisterQueueSubscriber<TSubscriber>(subscriberCount);

    public void AddQueueSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        int subscriberCount = 1)
        where TSubscriber : class, IRabbitMqSubscriberBase =>
        RegisterQueueSubscriber<TSubscriber>(subscriberCount);

    public void AddTopicSubscriber<
        TMessage,
        TPayload,
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        int subscriberCount = 1,
        Action<RabbitMqSubscriptionOptions>? subscriptionConfiguration = null)
        where TMessage : Message<TPayload>
        where TSubscriber : class, IRabbitMqSubscriber<TMessage, TPayload> =>
        RegisterTopicSubscriber<TSubscriber>(subscriberCount, subscriptionConfiguration);

    public void AddTopicSubscriber<
        TMessage,
        TPayload,
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        Action<RabbitMqSubscriptionOptions> subscriptionConfiguration,
        int subscriberCount = 1)
        where TMessage : Message<TPayload>
        where TSubscriber : class, IRabbitMqSubscriber<TMessage, TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriptionConfiguration);

        RegisterTopicSubscriber<TSubscriber>(subscriberCount, subscriptionConfiguration);
    }

    public void AddTopicSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        int subscriberCount = 1,
        Action<RabbitMqSubscriptionOptions>? subscriptionConfiguration = null)
        where TSubscriber : class, IRabbitMqSubscriberBase =>
        RegisterTopicSubscriber<TSubscriber>(subscriberCount, subscriptionConfiguration);

    public void AddTopicSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        Action<RabbitMqSubscriptionOptions> subscriptionConfiguration,
        int subscriberCount = 1)
        where TSubscriber : class, IRabbitMqSubscriberBase
    {
        ArgumentNullException.ThrowIfNull(subscriptionConfiguration);

        RegisterTopicSubscriber<TSubscriber>(subscriberCount, subscriptionConfiguration);
    }

    /// <summary>
    /// Sets how many channels the publisher may open concurrently. Channels are not thread safe,
    /// so this bounds the number of in-flight publications; defaults to the processor count.
    /// </summary>
    public void UsePublishChannels(int channelCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(channelCount, 1);

        _publishChannelCount = channelCount;
    }

    /// <summary>
    /// Overrides the options used to serialize message bodies.
    /// </summary>
    public void UseSerializerOptions(JsonSerializerOptions serializerOptions)
    {
        ArgumentNullException.ThrowIfNull(serializerOptions);

        _serializerOptions = serializerOptions;
    }

    internal RabbitMqConfiguration Build()
    {
        MaterializeDefaultEntities();
        ValidateSubscribers();

        return new RabbitMqConfiguration
        {
            QueueConfigurations = [.. _queuesByMessageType.Values],
            TopicConfigurations = [.. _topicsByMessageType.Values],
            SubscriptionConfigurations = [.. _subscriptionsByMessageType.Values],
            QueuesByMessageType = new Dictionary<Type, RabbitMqQueueOptions>(_queuesByMessageType),
            TopicsByMessageType = new Dictionary<Type, RabbitMqTopicOptions>(_topicsByMessageType),
            SubscriberConfigurations = [.. _subscribers],
            RetryPoliciesBySubscriberType = _retryPoliciesBySubscriberType.ToFrozenDictionary(),
            PublishChannelCount = _publishChannelCount,
            SerializerOptions = _serializerOptions
        };
    }

    private void AddQueue(Type messageType, Action<RabbitMqQueueOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        EnsureMessageTypeHasNoTopic(messageType);
        EnsureMessageTypeHasNoQueue(messageType);

        var options = new RabbitMqQueueOptions(messageType.Name);
        configure(options);
        _queuesByMessageType.Add(messageType, options);
    }

    private void AddTopic(Type messageType, Action<RabbitMqTopicOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        EnsureMessageTypeHasNoQueue(messageType);
        EnsureMessageTypeHasNoTopic(messageType);

        var options = new RabbitMqTopicOptions(messageType.Name);
        configure(options);
        _topicsByMessageType.Add(messageType, options);
    }

    private void MaterializeDefaultEntities()
    {
        foreach (var messageType in _defaultQueueMessageTypes)
        {
            EnsureMessageTypeHasNoTopic(messageType);
            _queuesByMessageType.TryAdd(messageType, new RabbitMqQueueOptions(messageType.Name));
        }

        foreach (var messageType in _defaultTopicMessageTypes)
        {
            EnsureMessageTypeHasNoQueue(messageType);
            _topicsByMessageType.TryAdd(messageType, new RabbitMqTopicOptions(messageType.Name));
        }
    }

    private void ValidateSubscribers()
    {
        foreach (var subscribersOfMessage in _subscribers.GroupBy(static subscriber =>
                     subscriber.GetMessageType()))
        {
            EnsureSingleSubscriberTransport(subscribersOfMessage);

            var representative = subscribersOfMessage.First();
            if (representative.GetTransport() == SubscriberTransport.Queue)
            {
                ValidateQueueSubscriber(subscribersOfMessage.Key);
                continue;
            }

            BindSubscriptionToTopic(subscribersOfMessage.Key, representative);
        }
    }

    private void ValidateQueueSubscriber(Type messageType)
    {
        if (!_queuesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"No queue is configured for message type '{messageType.FullName}'.");
        }
    }

    private void BindSubscriptionToTopic(Type messageType, IRabbitMqSubscriberConfiguration subscriber)
    {
        if (!_topicsByMessageType.TryGetValue(messageType, out var topic))
        {
            throw new InvalidOperationException(
                $"No topic is configured for message type '{messageType.FullName}'.");
        }

        var subscription = subscriber.GetSubscriptionConfiguration()
            ?? throw new InvalidOperationException(
                $"No subscription is configured for message type '{messageType.FullName}'.");
        subscription.TopicName = topic.Name;
    }

    private void RegisterQueueSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(int subscriberCount)
        where TSubscriber : class, IRabbitMqSubscriberBase
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(subscriberCount, 1);
        EnsureSubscriberIsNotRegistered(TSubscriber.GetMessageType(), typeof(TSubscriber));

        _subscribers.Add(
            CreateRegistration<TSubscriber>(SubscriberTransport.Queue, null, subscriberCount));
    }

    private void RegisterTopicSubscriber<[DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        int subscriberCount,
        Action<RabbitMqSubscriptionOptions>? subscriptionConfiguration)
        where TSubscriber : class, IRabbitMqSubscriberBase
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(subscriberCount, 1);

        var messageType = TSubscriber.GetMessageType();
        EnsureSubscriberIsNotRegistered(messageType, typeof(TSubscriber));

        var subscription = GetOrCreateSubscription(messageType);
        subscriptionConfiguration?.Invoke(subscription);

        _subscribers.Add(
            CreateRegistration<TSubscriber>(SubscriberTransport.Topic, subscription, subscriberCount));
    }

    private IRabbitMqSubscriberConfiguration CreateRegistration<
        [DynamicallyAccessedMembers(SubscriberMembers)] TSubscriber>(
        SubscriberTransport transport,
        RabbitMqSubscriptionOptions? subscription,
        int subscriberCount)
        where TSubscriber : class, IRabbitMqSubscriberBase
    {
        var registration = TSubscriber.MakeSubscription(
                typeof(TSubscriber),
                transport,
                subscription,
                subscriberCount)
            ?? throw new InvalidOperationException(
                $"Subscriber type '{typeof(TSubscriber).FullName}' returned a null registration.");

        if (registration.GetMessageType() != TSubscriber.GetMessageType() ||
            registration.GetImplementationType() != typeof(TSubscriber))
        {
            throw new InvalidOperationException(
                $"Subscriber registration did not create the expected registration for '{typeof(TSubscriber).FullName}'.");
        }

        if (TSubscriber.GetRetryPolicy() is { } retryPolicy)
        {
            _retryPoliciesBySubscriberType[typeof(TSubscriber)] = retryPolicy;
        }

        return registration;
    }

    private RabbitMqSubscriptionOptions GetOrCreateSubscription(Type messageType)
    {
        if (_subscriptionsByMessageType.TryGetValue(messageType, out var subscription))
        {
            return subscription;
        }

        // The topic name is provisional: Build() rebinds it once every topic is known.
        subscription = new RabbitMqSubscriptionOptions(messageType.Name, messageType.Name);
        _subscriptionsByMessageType.Add(messageType, subscription);

        return subscription;
    }

    private void EnsureSubscriberIsNotRegistered(Type messageType, Type subscriberType)
    {
        if (_subscribers.Any(subscriber =>
                subscriber.GetMessageType() == messageType &&
                subscriber.GetImplementationType() == subscriberType))
        {
            throw new InvalidOperationException(
                $"Subscriber '{subscriberType.FullName}' is already registered for message type '{messageType.FullName}'.");
        }
    }

    private void EnsureMessageTypeHasNoTopic(Type messageType)
    {
        if (_topicsByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A topic is already registered for message type '{messageType.FullName}'.");
        }
    }

    private void EnsureMessageTypeHasNoQueue(Type messageType)
    {
        if (_queuesByMessageType.ContainsKey(messageType))
        {
            throw new InvalidOperationException(
                $"A queue is already registered for message type '{messageType.FullName}'.");
        }
    }

    private static void EnsureSingleSubscriberTransport(
        IGrouping<Type, IRabbitMqSubscriberConfiguration> subscribersOfMessage)
    {
        var transports = subscribersOfMessage
            .Select(static subscriber => subscriber.GetTransport())
            .Distinct();

        if (transports.Skip(1).Any())
        {
            throw new InvalidOperationException(
                $"Message type '{subscribersOfMessage.Key.FullName}' cannot be registered with both a queue and a topic.");
        }
    }
}
