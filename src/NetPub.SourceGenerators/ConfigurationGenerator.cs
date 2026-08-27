using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Emitting;
using NetPub.SourceGenerators.Models;
using NetPub.SourceGenerators.Parsing;

namespace NetPub.SourceGenerators;

[Generator(LanguageNames.CSharp)]
public sealed class ConfigurationGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        RegisterConfiguration(
            context,
            NetPubTypes.QueueConfigurationAttribute,
            ConfigurationKind.Queue);
        RegisterConfiguration(
            context,
            NetPubTypes.TopicConfigurationAttribute,
            ConfigurationKind.Topic);
        RegisterConfiguration(
            context,
            NetPubTypes.SubscriberConfigurationAttribute,
            ConfigurationKind.Subscription);
    }

    private static void RegisterConfiguration(
        IncrementalGeneratorInitializationContext context,
        string attributeMetadataName,
        ConfigurationKind kind)
    {
        var configurations = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                attributeMetadataName,
                static (node, _) => node is TypeDeclarationSyntax,
                (syntaxContext, cancellationToken) =>
                    ConfigurationParser.Parse(syntaxContext, kind, cancellationToken));

        context.RegisterSourceOutput(configurations, static (productionContext, result) =>
            Execute(productionContext, result));
    }

    private static void Execute(
        SourceProductionContext context,
        GenerationResult<ConfigurationModel> result)
    {
        if (result.Diagnostic is not null)
        {
            context.ReportDiagnostic(result.Diagnostic.ToDiagnostic());
            return;
        }

        if (result.Model is null)
        {
            return;
        }

        context.AddSource(
            result.Model.Declaration.GetHintName(),
            ConfigurationEmitter.Emit(result.Model));
    }
}
