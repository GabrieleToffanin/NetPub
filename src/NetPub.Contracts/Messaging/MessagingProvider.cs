namespace NetPub.Contracts.Messaging;

/// <summary>
/// Represents the messaging platform serving a subscriber.
/// </summary>
public enum MessagingProvider
{
    AzureServiceBus,
    InMemory,
    RabbitMq
}
