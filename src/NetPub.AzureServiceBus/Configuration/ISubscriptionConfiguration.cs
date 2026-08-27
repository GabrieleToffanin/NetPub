using Azure.Messaging.ServiceBus.Administration;

namespace NetPub.AzureServiceBus.Configuration;

/// <summary>
/// Configures the topic subscription of a subscriber.
/// </summary>
public interface ISubscriptionConfiguration
{
    static abstract Type GetSubscriberType();

    /// <summary>
    /// Configures and returns the supplied options instance.
    /// </summary>
    CreateSubscriptionOptions Configure(CreateSubscriptionOptions options);
}
