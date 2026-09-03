using Microsoft.CodeAnalysis;

namespace NetPub.SourceGenerators.Parsing;

internal static class AttributeParser
{
    public static AttributeData? Find(ITypeSymbol symbol, string attributeFullName)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == attributeFullName)
            {
                return attribute;
            }
        }

        return null;
    }

    public static int? GetInt32(ITypeSymbol symbol, string attributeFullName) =>
        GetConstructorInt32(Find(symbol, attributeFullName), 0);

    public static int? GetConstructorInt32(AttributeData? attribute, int index)
    {
        if (attribute is not null &&
            attribute.ConstructorArguments.Length > index &&
            attribute.ConstructorArguments[index].Value is int value)
        {
            return value;
        }

        return null;
    }

    public static int? GetNamedInt32(AttributeData? attribute, string name)
    {
        if (attribute is null)
        {
            return null;
        }

        foreach (var argument in attribute.NamedArguments)
        {
            if (argument.Key == name && argument.Value.Value is int value)
            {
                return value;
            }
        }

        return null;
    }
}