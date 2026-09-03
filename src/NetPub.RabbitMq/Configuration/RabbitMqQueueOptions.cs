namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Describes a RabbitMQ queue that receives messages through the default exchange.
/// </summary>
public sealed class RabbitMqQueueOptions(string name)
{
    private string _name = ValidateName(name);

    /// <summary>
    /// The queue name; it is also the routing key used when publishing.
    /// </summary>
    public string Name
    {
        get => _name;
        set => _name = ValidateName(value);
    }

    public bool Durable { get; set; } = true;

    public bool Exclusive { get; set; }

    public bool AutoDelete { get; set; }

    /// <summary>
    /// Optional broker arguments such as <c>x-message-ttl</c> or <c>x-dead-letter-exchange</c>.
    /// </summary>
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
