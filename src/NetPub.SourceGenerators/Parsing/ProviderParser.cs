using System;
using Microsoft.CodeAnalysis;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

/// <summary>
/// Resolves the messaging provider of a declaration: the <c>[Provider]</c> on the declaring
/// type wins, then the one on its message type, then the in-memory provider when the message
/// declares a result, then Azure Service Bus. A <c>[Transport(Memory)]</c> always forces the
/// in-memory provider.
/// </summary>
internal static class ProviderParser
{
    private const int MemoryTransportValue = 2;
    private const string HandlesMessageMetadataName = "HandlesMessageAttribute`1";

    public static bool TryResolve(
        INamedTypeSymbol declaringType,
        ITypeSymbol? messageType,
        out ProviderKind provider,
        bool messageHasResult = false)
    {
        var declaredProvider = AttributeParser.GetInt32(declaringType, NetPubTypes.ProviderAttribute)
            ?? (messageType is null
                ? null
                : AttributeParser.GetInt32(messageType, NetPubTypes.ProviderAttribute));

        if (declaredProvider is null)
        {
            // Only the in-memory provider can carry a result back, so it is the natural default
            // for a message declaring one: writing [Provider(InMemory)] would be pure ceremony.
            provider = messageHasResult ? ProviderKind.InMemory : ProviderKind.AzureServiceBus;
        }
        else if (Enum.IsDefined(typeof(ProviderKind), declaredProvider.Value))
        {
            provider = (ProviderKind)declaredProvider.Value;
        }
        else
        {
            provider = default;
            return false;
        }

        if (UsesMemoryTransport(declaringType) ||
            (messageType is not null && UsesMemoryTransport(messageType)))
        {
            provider = ProviderKind.InMemory;
        }

        return true;
    }

    public static bool UsesMemoryTransport(ITypeSymbol symbol) =>
        AttributeParser.GetInt32(symbol, NetPubTypes.TransportAttribute) == MemoryTransportValue;

    /// <summary>
    /// Finds the message type a subscriber handles through <c>[HandlesMessage&lt;T&gt;]</c>.
    /// </summary>
    public static ITypeSymbol? FindHandledMessageType(ITypeSymbol subscriberType)
    {
        foreach (var attribute in subscriberType.GetAttributes())
        {
            var attributeClass = attribute.AttributeClass;
            if (attributeClass is { IsGenericType: true, MetadataName: HandlesMessageMetadataName } &&
                attributeClass.ContainingNamespace.ToDisplayString() == NetPubTypes.ContractsNamespace)
            {
                return attributeClass.TypeArguments[0];
            }
        }

        return null;
    }
}