using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Subscribing;

namespace NetPub.AzureServiceBus.Configuration;

public sealed record AzureServiceBusConfiguration
{
    public IList<CreateQueueOptions> QueueConfigurations { get; internal set; } =
        new List<CreateQueueOptions>();

    public IList<CreateTopicOptions> TopicConfigurations { get; internal set; } =
        new List<CreateTopicOptions>();

    public IList<CreateSubscriptionOptions> SubscriptionConfigurations { get; internal set; } =
        new List<CreateSubscriptionOptions>();

    public IDictionary<Type, string> QueueNamesByMessageType { get; internal set; } =
        new Dictionary<Type, string>();

    public IDictionary<Type, string> TopicNamesByMessageType { get; internal set; } =
        new Dictionary<Type, string>();

    public IList<ISubscriberConfiguration> SubscriberConfigurations { get; internal set; } =
        Array.Empty<ISubscriberConfiguration>();
}
