using Azure.Messaging.ServiceBus.Administration;
using NetPub.Contracts.Messaging;

namespace NetPub.AzureServiceBus.Configuration;

public sealed record AzureServiceBusConfigurationBuilder
{
    AzureServiceBusConfiguration _azureServiceBusConfiguration;

    public AzureServiceBusConfigurationBuilder()
    {
        _azureServiceBusConfiguration = new();
    }
    
    private IList<CreateQueueOptions> _queueConfigurations = new List<CreateQueueOptions>();
    private IList<CreateTopicOptions> _topicConfigurations = new List<CreateTopicOptions>();
    private IList<CreateSubscriptionOptions> _subscriptionConfigurations = new List<CreateSubscriptionOptions>();
    private IDictionary<Type, string> _queueNamesByMessageType = new Dictionary<Type, string>();
    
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
}