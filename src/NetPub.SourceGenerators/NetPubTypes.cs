namespace NetPub.SourceGenerators;

/// <summary>
/// Metadata names and namespaces of the runtime types the generators emit references to.
/// </summary>
internal static class NetPubTypes
{
    public const string ContractsNamespace = "NetPub.Contracts.Messaging";

    public const string TransportNamespace = "NetPub.Contracts.Shared";

    public const string PublishingNamespace = "NetPub.Publishing";

    public const string AzureServiceBusNamespace = "NetPub.AzureServiceBus";

    public const string AzureServiceBusSubscribingNamespace = AzureServiceBusNamespace + ".Subscribing";

    public const string AzureServiceBusConfigurationNamespace =
        AzureServiceBusNamespace + ".Configuration";

    public const string AdministrationNamespace = "Azure.Messaging.ServiceBus.Administration";

    public const string RabbitMqNamespace = "NetPub.RabbitMq";

    public const string RabbitMqSubscribingNamespace = RabbitMqNamespace + ".Subscribing";

    public const string RabbitMqConfigurationNamespace = RabbitMqNamespace + ".Configuration";

    public const string RabbitMqClientNamespace = "RabbitMQ.Client";

    public const string InMemoryNamespace = "NetPub.InMemory";

    public const string InMemorySubscribingNamespace = InMemoryNamespace + ".Subscribing";

    public const string InMemoryConfigurationNamespace = InMemoryNamespace + ".Configuration";

    public const string DependencyInjectionNamespace = "Microsoft.Extensions.DependencyInjection";

    public const string ServiceCollectionType = DependencyInjectionNamespace + ".IServiceCollection";

    public const string CodeAnalysisNamespace = "System.Diagnostics.CodeAnalysis";

    public const string HandlesMessageAttribute =
        ContractsNamespace + ".HandlesMessageAttribute`1";

    public const string TransportAttribute = ContractsNamespace + ".TransportAttribute";

    public const string ProviderAttribute = ContractsNamespace + ".ProviderAttribute";

    public const string SubscriberCountAttribute =
        ContractsNamespace + ".SubscriberCountAttribute";

    public const string RetryAttribute = ContractsNamespace + ".RetryAttribute";

    public const string ResilienceNamespace = "NetPub.Contracts.Resilience";

    public const string QueueConfigurationAttribute =
        ContractsNamespace + ".QueueConfigurationAttribute`1";

    public const string TopicConfigurationAttribute =
        ContractsNamespace + ".TopicConfigurationAttribute`1";

    public const string SubscriberConfigurationAttribute =
        ContractsNamespace + ".SubscriberConfigurationAttribute`1";

    public const string NetPubModuleAttribute = ContractsNamespace + ".NetPubModuleAttribute";

    public const string MessageType = ContractsNamespace + ".Message`1";

    public const string MessageWithResultType = ContractsNamespace + ".Message`2";
}