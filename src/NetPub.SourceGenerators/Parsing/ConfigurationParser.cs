using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Diagnostics;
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

        var targetType = GetTargetTypeSymbol(context);
        if (!TryResolveProvider(symbol, kind, targetType, out var provider))
        {
            return GenerationResult<ConfigurationModel>.FromDiagnostic(
                DeclarationParser.CreateDiagnostic(
                    DiagnosticDescriptors.ProviderIsNotSupported,
                    symbol,
                    declaration));
        }

        if (provider == ProviderKind.InMemory)
        {
            return GenerationResult<ConfigurationModel>.FromDiagnostic(
                DeclarationParser.CreateDiagnostic(
                    DiagnosticDescriptors.ConfigurationRequiresRemoteProvider,
                    symbol,
                    declaration));
        }

        return GenerationResult<ConfigurationModel>.FromModel(
            new ConfigurationModel(
                DeclarationParser.Create(symbol),
                kind,
                provider,
                targetType is null ? null : MessageParser.ToFullyQualifiedName(targetType)));
    }

    public static ITypeSymbol? GetTargetTypeSymbol(GeneratorAttributeSyntaxContext context) =>
        context.Attributes[0].AttributeClass?.TypeArguments[0];

    /// <summary>
    /// Entity configurations inherit the provider of their message; subscription configurations
    /// inherit the provider of their subscriber, which in turn may inherit it from its message.
    /// </summary>
    public static bool TryResolveProvider(
        INamedTypeSymbol symbol,
        ConfigurationKind kind,
        ITypeSymbol? targetType,
        out ProviderKind provider)
    {
        if (kind != ConfigurationKind.Subscription || targetType is null)
        {
            return ProviderParser.TryResolve(symbol, targetType, out provider);
        }

        if (AttributeParser.GetInt32(symbol, NetPubTypes.ProviderAttribute) is not null)
        {
            return ProviderParser.TryResolve(symbol, null, out provider);
        }

        if (targetType is INamedTypeSymbol subscriberType)
        {
            return ProviderParser.TryResolve(
                subscriberType,
                ProviderParser.FindHandledMessageType(subscriberType),
                out provider);
        }

        provider = ProviderKind.AzureServiceBus;
        return true;
    }
}