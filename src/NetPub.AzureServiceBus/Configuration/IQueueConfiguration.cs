using Azure.Messaging.ServiceBus.Administration;

namespace NetPub.AzureServiceBus.Configuration;

/// <summary>
/// Configures the queue backing a message type.
/// </summary>
public interface IQueueConfiguration
{
    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    CreateQueueOptions Configure(CreateQueueOptions options);
}
