namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Configures the RabbitMQ queue backing a message type.
/// </summary>
public interface IRabbitMqQueueConfiguration
{
    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    RabbitMqQueueOptions Configure(RabbitMqQueueOptions options);
}