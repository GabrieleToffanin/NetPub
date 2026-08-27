using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Parsing;

internal static class AttributeParser
{
    public static int? GetInt32(INamedTypeSymbol symbol, string attributeFullName)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() != attributeFullName)
            {
                continue;
            }

            if (attribute.ConstructorArguments.Length > 0 &&
                attribute.ConstructorArguments[0].Value is int value)
            {
                return value;
            }
        }

        return null;
    }
}
