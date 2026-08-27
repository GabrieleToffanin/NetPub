using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

internal static class ConfigurationParser
{
    public static GenerationResult<ConfigurationModel> Parse(
        GeneratorAttributeSyntaxContext context,
        ConfigurationKind kind,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var declaration = (TypeDeclarationSyntax)context.TargetNode;

        var declarationDiagnostic = DeclarationParser.Validate(symbol, declaration);
        if (declarationDiagnostic is not null)
        {
            return GenerationResult<ConfigurationModel>.FromDiagnostic(declarationDiagnostic);
        }

        return GenerationResult<ConfigurationModel>.FromModel(
            new ConfigurationModel(
                DeclarationParser.Create(symbol),
                kind,
                GetTargetType(context)));
    }

    public static string? GetTargetType(GeneratorAttributeSyntaxContext context) =>
        context.Attributes[0].AttributeClass?.TypeArguments[0]
            .ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
}
