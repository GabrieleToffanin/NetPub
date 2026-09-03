using System.Collections.ObjectModel;
using System.Text.Json;
using NetPub.Contracts.Serialization;
using Azure.Messaging.ServiceBus.Administration;
using NetPub.AzureServiceBus.Subscribing;
using NetPub.Contracts.Resilience;

namespace NetPub.AzureServiceBus.Configuration;

/// <summary>
/// The immutable Azure Service Bus topology produced by
/// <see cref="AzureServiceBusConfigurationBuilder"/>.
/// </summary>
public sealed record AzureServiceBusConfiguration
{
    public IReadOnlyList<CreateQueueOptions> QueueConfigurations { get; init; } = [];

    public IReadOnlyList<CreateTopicOptions> TopicConfigurations { get; init; } = [];

    public IReadOnlyList<CreateSubscriptionOptions> SubscriptionConfigurations { get; init; } = [];

    public IReadOnlyDictionary<Type, string> QueueNamesByMessageType { get; init; } =
        ReadOnlyDictionary<Type, string>.Empty;

    public IReadOnlyDictionary<Type, string> TopicNamesByMessageType { get; init; } =
        ReadOnlyDictionary<Type, string>.Empty;

    public IReadOnlyList<ISubscriberConfiguration> SubscriberConfigurations { get; init; } = [];

    /// <summary>
    /// Retry policies keyed by subscriber implementation type; subscribers without an entry fail fast.
    /// </summary>
    public IReadOnlyDictionary<Type, RetryPolicy> RetryPoliciesBySubscriberType { get; init; } =
        ReadOnlyDictionary<Type, RetryPolicy>.Empty;

    /// <summary>
    /// The options used to serialize and deserialize message bodies. Native AOT applications
    /// must supply options whose resolver chain contains their <c>JsonSerializerContext</c>.
    /// </summary>
    public JsonSerializerOptions SerializerOptions { get; init; } = MessageSerializer.DefaultOptions;

    public bool TryGetDestinationName(Type messageType, out string destinationName) =>
        QueueNamesByMessageType.TryGetValue(messageType, out destinationName!) ||
        TopicNamesByMessageType.TryGetValue(messageType, out destinationName!);
}