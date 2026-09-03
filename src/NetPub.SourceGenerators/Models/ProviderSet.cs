using System;

namespace NetPub.SourceGenerators.Models;

/// <summary>
/// The set of providers a module or an aggregated registration contributes to.
/// </summary>
[Flags]
internal enum ProviderSet
{
    None = 0,
    AzureServiceBus = 1,
    InMemory = 2,
    RabbitMq = 4
}

internal static class ProviderSetExtensions
{
    public static ProviderSet ToProviderSet(this ProviderKind provider) =>
        provider switch
        {
            ProviderKind.AzureServiceBus => ProviderSet.AzureServiceBus,
            ProviderKind.InMemory => ProviderSet.InMemory,
            ProviderKind.RabbitMq => ProviderSet.RabbitMq,
            _ => ProviderSet.None
        };

    public static bool Has(this ProviderSet providers, ProviderSet provider) =>
        (providers & provider) == provider;
}