using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Parsing;

internal static class MessageParser
{
    public static ITypeSymbol? FindPayloadType(
        Compilation compilation,
        INamedTypeSymbol? messageType)
    {
        if (messageType is null)
        {
            return null;
        }

        var messageDefinition = compilation.GetTypeByMetadataName(NetPubTypes.MessageType);
        if (messageDefinition is null)
        {
            return null;
        }

        for (var current = messageType; current is not null; current = current.BaseType)
        {
            if (SymbolEqualityComparer.Default.Equals(
                    current.OriginalDefinition,
                    messageDefinition))
            {
                return current.TypeArguments[0];
            }
        }

        return null;
    }

    public static string ToFullyQualifiedName(ITypeSymbol symbol) =>
        symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
