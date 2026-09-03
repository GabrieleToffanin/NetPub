using System.Collections.ObjectModel;
using System.Text.Json;
using NetPub.Contracts.Resilience;
using NetPub.Contracts.Serialization;
using NetPub.RabbitMq.Subscribing;

namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// The immutable RabbitMQ topology produced by <see cref="RabbitMqConfigurationBuilder"/>.
/// </summary>
public sealed record RabbitMqConfiguration
{
    public static int DefaultPublishChannelCount { get; } = Math.Clamp(Environment.ProcessorCount, 1, 16);

    public IReadOnlyList<RabbitMqQueueOptions> QueueConfigurations { get; init; } = [];

    public IReadOnlyList<RabbitMqTopicOptions> TopicConfigurations { get; init; } = [];

    public IReadOnlyList<RabbitMqSubscriptionOptions> SubscriptionConfigurations { get; init; } = [];

    public IReadOnlyDictionary<Type, RabbitMqQueueOptions> QueuesByMessageType { get; init; } =
        ReadOnlyDictionary<Type, RabbitMqQueueOptions>.Empty;

    public IReadOnlyDictionary<Type, RabbitMqTopicOptions> TopicsByMessageType { get; init; } =
        ReadOnlyDictionary<Type, RabbitMqTopicOptions>.Empty;

    public IReadOnlyList<IRabbitMqSubscriberConfiguration> SubscriberConfigurations { get; init; } = [];

    /// <summary>
    /// Retry policies keyed by subscriber implementation type; subscribers without an entry fail fast.
    /// </summary>
    public IReadOnlyDictionary<Type, RetryPolicy> RetryPoliciesBySubscriberType { get; init; } =
        ReadOnlyDictionary<Type, RetryPolicy>.Empty;

    /// <summary>
    /// Maximum number of channels the publisher opens on the shared connection.
    /// </summary>
    public int PublishChannelCount { get; init; } = DefaultPublishChannelCount;

    /// <summary>
    /// The options used to serialize and deserialize message bodies. Native AOT applications
    /// must supply options whose resolver chain contains their <c>JsonSerializerContext</c>.
    /// </summary>
    public JsonSerializerOptions SerializerOptions { get; init; } = MessageSerializer.DefaultOptions;

    /// <summary>
    /// Resolves the exchange and routing key a message type is published with. Queue-bound
    /// messages go through the default exchange using the queue name as routing key.
    /// </summary>
    public bool TryGetDestination(Type messageType, out RabbitMqDestination destination)
    {
        if (QueuesByMessageType.TryGetValue(messageType, out var queue))
        {
            destination = new RabbitMqDestination(string.Empty, queue.Name);
            return true;
        }

        if (TopicsByMessageType.TryGetValue(messageType, out var topic))
        {
            destination = new RabbitMqDestination(topic.Name, string.Empty);
            return true;
        }

        destination = default;
        return false;
    }
}

/// <summary>
/// The exchange and routing key a message is published with.
/// </summary>
public readonly record struct RabbitMqDestination(string Exchange, string RoutingKey)
{
    /// <summary>
    /// The entity the message lands on: the queue for default-exchange publications, the exchange
    /// otherwise.
    /// </summary>
    public string Name => Exchange.Length == 0 ? RoutingKey : Exchange;
}