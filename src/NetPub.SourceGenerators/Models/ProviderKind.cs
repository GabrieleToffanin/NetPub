namespace NetPub.SourceGenerators.Models;

/// <summary>
/// Mirrors <c>NetPub.Contracts.Messaging.MessagingProvider</c>; the numeric values must match.
/// </summary>
internal enum ProviderKind
{
    AzureServiceBus = 0,
    InMemory = 1,
    RabbitMq = 2
}