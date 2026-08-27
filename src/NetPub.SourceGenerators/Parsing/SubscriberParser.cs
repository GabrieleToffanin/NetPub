using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using NetPub.SourceGenerators.Diagnostics;
using NetPub.SourceGenerators.Models;

namespace NetPub.SourceGenerators.Parsing;

internal static class SubscriberParser
{
    public static GenerationResult<SubscriberModel> Parse(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var symbol = (INamedTypeSymbol)context.TargetSymbol;
        var declaration = (TypeDeclarationSyntax)context.TargetNode;

        var declarationDiagnostic = DeclarationParser.Validate(symbol, declaration);
        if (declarationDiagnostic is not null)
        {
            return GenerationResult<SubscriberModel>.FromDiagnostic(declarationDiagnostic);
        }

        if (AttributeParser.GetInt32(symbol, NetPubTypes.ProviderAttribute) is { } provider &&
            provider != 0)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.ProviderIsNotSupported,
                symbol,
                declaration);
        }

        var payloadType = MessageParser.FindPayloadType(
            context.SemanticModel.Compilation,
            context.Attributes[0].AttributeClass?.TypeArguments[0] as INamedTypeSymbol);
        var messageType = context.Attributes[0].AttributeClass?.TypeArguments[0];
        if (payloadType is null || messageType is null)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.MessageMustDeriveFromMessage,
                symbol,
                declaration);
        }

        var subscriberCount =
            AttributeParser.GetInt32(symbol, NetPubTypes.SubscriberCountAttribute) ?? 1;
        if (subscriberCount < 1)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.SubscriberCountMustBePositive,
                symbol,
                declaration);
        }

        var transport = AttributeParser.GetInt32(symbol, NetPubTypes.TransportAttribute) == 1
            ? TransportKind.Topic
            : TransportKind.Queue;

        return GenerationResult<SubscriberModel>.FromModel(
            new SubscriberModel(
                DeclarationParser.Create(symbol),
                MessageParser.ToFullyQualifiedName(messageType),
                MessageParser.ToFullyQualifiedName(payloadType),
                transport,
                subscriberCount));
    }

    private static GenerationResult<SubscriberModel> CreateDiagnostic(
        DiagnosticDescriptor descriptor,
        INamedTypeSymbol symbol,
        TypeDeclarationSyntax declaration) =>
        GenerationResult<SubscriberModel>.FromDiagnostic(
            DeclarationParser.CreateDiagnostic(descriptor, symbol, declaration));
}
