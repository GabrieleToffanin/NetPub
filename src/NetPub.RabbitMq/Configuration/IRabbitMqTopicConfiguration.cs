namespace NetPub.RabbitMq.Configuration;

/// <summary>
/// Configures the RabbitMQ exchange backing a message type.
/// </summary>
public interface IRabbitMqTopicConfiguration
{
    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    RabbitMqTopicOptions Configure(RabbitMqTopicOptions options);
}