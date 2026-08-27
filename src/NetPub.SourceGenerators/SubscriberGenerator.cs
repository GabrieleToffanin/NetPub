using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Emitting;
using NetPub.SourceGenerators.Models;
using NetPub.SourceGenerators.Parsing;

namespace NetPub.SourceGenerators;

[Generator(LanguageNames.CSharp)]
public sealed class SubscriberGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        var subscribers = context.SyntaxProvider
            .ForAttributeWithMetadataName(
                NetPubTypes.HandlesMessageAttribute,
                static (node, _) => node is TypeDeclarationSyntax,
                static (syntaxContext, cancellationToken) =>
                    SubscriberParser.Parse(syntaxContext, cancellationToken));

        context.RegisterSourceOutput(subscribers, static (productionContext, result) =>
            Execute(productionContext, result));
    }

    private static void Execute(
        SourceProductionContext context,
        GenerationResult<SubscriberModel> result)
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
            SubscriberEmitter.Emit(result.Model));
    }
}
