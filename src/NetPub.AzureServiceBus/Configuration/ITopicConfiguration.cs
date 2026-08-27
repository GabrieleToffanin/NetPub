using Azure.Messaging.ServiceBus.Administration;

namespace NetPub.AzureServiceBus.Configuration;

/// <summary>
/// Configures the topic backing a message type.
/// </summary>
public interface ITopicConfiguration
{
    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    CreateTopicOptions Configure(CreateTopicOptions options);
}
