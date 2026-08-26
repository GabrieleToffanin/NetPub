using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Configuration;

public sealed record AzureServiceBusConfigurationBuilder
{
    AzureServiceBusConfiguration _azureServiceBusConfiguration;

    public AzureServiceBusConfigurationBuilder()
    {
        _azureServiceBusConfiguration = new();
    }
    
    private readonly IList<CreateQueueOptions> _queueConfigurations = new List<CreateQueueOptions>();
    private readonly IList<CreateTopicOptions> _topicConfigurations = new List<CreateTopicOptions>();
    private readonly IList<CreateSubscriptionOptions> _subscriptionConfigurations = new List<CreateSubscriptionOptions>();
    private readonly IList<SubscriberRegistration> _subscriberConfigurations =
        new List<SubscriberRegistration>();
    private readonly IDictionary<Type, string> _queueNamesByMessageType = new Dictionary<Type, string>();
    
    public void AddQueue<TMessage, TPayload>(Action<CreateQueueOptions> queueConfiguration)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(queueConfiguration);

        if (_queueNamesByMessageType.ContainsKey(typeof(TMessage)))
        {
            throw new InvalidOperationException(
                $"A queue is already registered for message type '{typeof(TMessage).FullName}'.");
        }

        var queueOptions = new CreateQueueOptions(typeof(TMessage).Name);
        queueConfiguration(queueOptions);

        _queueConfigurations.Add(queueOptions);
        _queueNamesByMessageType.Add(typeof(TMessage), queueOptions.Name);
    }

    public void AddSubscriber<TMessage, TPayload, TSubscriber>()
        where TMessage : Message<TPayload>
        where TSubscriber : class, ISubscriber<TMessage, TPayload>
    {
        if (_subscriberConfigurations.Any(registration =>
                registration.MessageType == typeof(TMessage) &&
                registration.ImplementationType == typeof(TSubscriber)))
        {
            throw new InvalidOperationException(
                $"Subscriber '{typeof(TSubscriber).FullName}' is already registered for message type '{typeof(TMessage).FullName}'.");
        }

        _subscriberConfigurations.Add(
            SubscriberRegistration.Create<TMessage, TPayload, TSubscriber>());
    }
    
    public void AddTopic<TMessage, TPayload>(CreateTopicOptions topicConfiguration)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(topicConfiguration);
        _topicConfigurations.Add(topicConfiguration);
    }
    
    public void AddSubscription<TMessage, TPayload>(CreateSubscriptionOptions subscriptionConfiguration)
        where TMessage : Message<TPayload>
    {
        ArgumentNullException.ThrowIfNull(subscriptionConfiguration);
        _subscriptionConfigurations.Add(subscriptionConfiguration);
    }
    
    internal AzureServiceBusConfiguration Build()
    {
        _azureServiceBusConfiguration.SubscriptionConfigurations = _subscriptionConfigurations;
        _azureServiceBusConfiguration.TopicConfigurations = _topicConfigurations;
        _azureServiceBusConfiguration.QueueConfigurations = _queueConfigurations;
        _azureServiceBusConfiguration.QueueNamesByMessageType = _queueNamesByMessageType;
        _azureServiceBusConfiguration.SubscriberConfigurations = _subscriberConfigurations;

        foreach (var subscriberConfiguration in _subscriberConfigurations)
        {
            if (!_queueNamesByMessageType.ContainsKey(subscriberConfiguration.MessageType))
            {
                throw new InvalidOperationException(
                    $"No queue is configured for message type '{subscriberConfiguration.MessageType.FullName}'.");
            }
        }
        
        return _azureServiceBusConfiguration;
    }
}

public sealed record AzureServiceBusConfiguration
{
    public AzureServiceBusConfiguration()
    {
    }

    public IList<CreateQueueOptions> QueueConfigurations { get; internal set; } = new List<CreateQueueOptions>();
    public IList<CreateTopicOptions> TopicConfigurations { get; internal set; } = new List<CreateTopicOptions>();
    public IList<CreateSubscriptionOptions> SubscriptionConfigurations { get; internal set; } = new List<CreateSubscriptionOptions>();
    public IDictionary<Type, string> QueueNamesByMessageType { get; internal set; } =
        new Dictionary<Type, string>();
    internal IList<SubscriberRegistration> SubscriberConfigurations { get; set; } =
        Array.Empty<SubscriberRegistration>();
}