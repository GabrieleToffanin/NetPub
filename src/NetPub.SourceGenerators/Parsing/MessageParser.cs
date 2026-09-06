using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Parsing;

internal static class MessageParser
{
    public static ITypeSymbol? FindPayloadType(
        Compilation compilation,
        INamedTypeSymbol? messageType) =>
        FindTypeArgument(compilation, messageType, NetPubTypes.MessageType, 0);

    /// <summary>
    /// The result type of a message deriving from <c>Message&lt;TPayload, TResult&gt;</c>, or
    /// <see langword="null"/> when the message has no result.
    /// </summary>
    public static ITypeSymbol? FindResultType(
        Compilation compilation,
        INamedTypeSymbol? messageType) =>
        FindTypeArgument(compilation, messageType, NetPubTypes.MessageWithResultType, 1);

    private static ITypeSymbol? FindTypeArgument(
        Compilation compilation,
        INamedTypeSymbol? messageType,
        string baseMetadataName,
        int typeArgumentIndex)
    {
        if (messageType is null)
        {
            return null;
        }

        var messageDefinition = compilation.GetTypeByMetadataName(baseMetadataName);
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
                return current.TypeArguments[typeArgumentIndex];
            }
        }

        return null;
    }

    public static string ToFullyQualifiedName(ITypeSymbol symbol) =>
        symbol.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
