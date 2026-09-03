namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Configures the subscription queue of a RabbitMQ topic subscriber.
/// </summary>
public interface IRabbitMqSubscriptionConfiguration
{
    static abstract Type GetSubscriberType();

    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    RabbitMqSubscriptionOptions Configure(RabbitMqSubscriptionOptions options);
}