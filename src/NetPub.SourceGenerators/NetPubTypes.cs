namespace NetPub.SourceGenerators;

internal static class NetPubTypes
{
    public const string ContractsNamespace = "NetPub.Contracts.Messaging";

    public const string AzureServiceBusNamespace = "NetPub.AzureServiceBus";

    public const string TransportNamespace = "NetPub.Contracts.Shared";

    public const string SubscribingNamespace = "NetPub.AzureServiceBus.Subscribing";

    public const string InMemoryNamespace = "NetPub.InMemory";

    public const string InMemorySubscribingNamespace = InMemoryNamespace + ".Subscribing";

    public const string PublishingNamespace = "NetPub.Publishing";

    public const string ConfigurationNamespace = "NetPub.AzureServiceBus.Configuration";

    public const string AdministrationNamespace = "Azure.Messaging.ServiceBus.Administration";

    public const string HandlesMessageAttribute =
        ContractsNamespace + ".HandlesMessageAttribute`1";

    public const string TransportAttribute = ContractsNamespace + ".TransportAttribute";

    public const string ProviderAttribute = ContractsNamespace + ".ProviderAttribute";

    public const string SubscriberCountAttribute =
        ContractsNamespace + ".SubscriberCountAttribute";

    public const string QueueConfigurationAttribute =
        ContractsNamespace + ".QueueConfigurationAttribute`1";

    public const string TopicConfigurationAttribute =
        ContractsNamespace + ".TopicConfigurationAttribute`1";

    public const string SubscriberConfigurationAttribute =
        ContractsNamespace + ".SubscriberConfigurationAttribute`1";

    public const string MessageType = ContractsNamespace + ".Message`1";
}
