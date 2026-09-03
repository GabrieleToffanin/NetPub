namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Describes the exchange that fans a message type out to its subscriptions.
/// </summary>
public sealed class RabbitMqTopicOptions(string name)
{
    private string _name = ValidateName(name);
    private string _exchangeType = RabbitMQ.Client.ExchangeType.Fanout;

    /// <summary>
    /// The exchange name.
    /// </summary>
    public string Name
    {
        get => _name;
        set => _name = ValidateName(value);
    }

    /// <summary>
    /// The exchange type; defaults to <c>fanout</c>. Use <c>topic</c> or <c>direct</c> together
    /// with <see cref="RabbitMqSubscriptionOptions.RoutingKey"/> to filter deliveries.
    /// </summary>
    public string ExchangeType
    {
        get => _exchangeType;
        set => _exchangeType = ValidateName(value);
    }

    public bool Durable { get; set; } = true;

    public bool AutoDelete { get; set; }

    public IDictionary<string, object?> Arguments { get; } =
        new Dictionary<string, object?>(StringComparer.Ordinal);

    private static string ValidateName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);

        return value;
    }
}
