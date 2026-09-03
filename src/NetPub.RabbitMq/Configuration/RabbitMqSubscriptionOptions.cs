namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Describes the queue bound to a topic exchange on behalf of a subscriber.
/// </summary>
public sealed class RabbitMqSubscriptionOptions(string topicName, string name)
{
    private string _topicName = ValidateName(topicName);
    private string _name = ValidateName(name);

    /// <summary>
    /// The exchange the subscription queue is bound to. The builder rebinds it to the configured
    /// topic name once every topic is known.
    /// </summary>
    public string TopicName
    {
        get => _topicName;
        set => _topicName = ValidateName(value);
    }

    /// <summary>
    /// The name of the queue that receives the subscription deliveries.
    /// </summary>
    public string Name
    {
        get => _name;
        set => _name = ValidateName(value);
    }

    /// <summary>
    /// The binding routing key; ignored by fanout exchanges.
    /// </summary>
    public string RoutingKey { get; set; } = string.Empty;

    public bool Durable { get; set; } = true;

    public bool Exclusive { get; set; }

    public bool AutoDelete { get; set; }

    public IDictionary<string, object?> Arguments { get; } =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    /// <summary>
    /// When <see langword="true"/>, messages whose handling failed are re-queued instead of being
    /// rejected. Rejected messages are dropped or routed to the configured dead-letter exchange.
    /// </summary>
    public bool RequeueOnFailure { get; set; }

    private static string ValidateName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value;
    }
}
