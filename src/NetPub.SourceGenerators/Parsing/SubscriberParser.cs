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

        var messageType = context.Attributes[0].AttributeClass?.TypeArguments[0];
        var payloadType = MessageParser.FindPayloadType(
            context.SemanticModel.Compilation,
            messageType as INamedTypeSymbol);
        if (payloadType is null || messageType is null)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.MessageMustDeriveFromMessage,
                symbol,
                declaration);
        }

        var resultType = MessageParser.FindResultType(
            context.SemanticModel.Compilation,
            messageType as INamedTypeSymbol);

        if (!ProviderParser.TryResolve(
                symbol,
                messageType,
                out var provider,
                messageHasResult: resultType is not null))
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.ProviderIsNotSupported,
                symbol,
                declaration);
        }

        if (resultType is not null && provider != ProviderKind.InMemory)
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.ResultRequiresInMemoryProvider,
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

        var retry = ParseRetryPolicy(symbol);
        if (retry is not null && !IsValid(retry))
        {
            return CreateDiagnostic(
                DiagnosticDescriptors.RetryPolicyIsInvalid,
                symbol,
                declaration);
        }

        return GenerationResult<SubscriberModel>.FromModel(
            new(
                DeclarationParser.Create(symbol),
                MessageParser.ToFullyQualifiedName(messageType),
                MessageParser.ToFullyQualifiedName(payloadType),
                GetTransportKind(symbol, provider),
                provider,
                subscriberCount,
                retry,
                resultType is null ? null : MessageParser.ToFullyQualifiedName(resultType)));
    }

    private static RetryPolicyModel? ParseRetryPolicy(INamedTypeSymbol symbol)
    {
        var attribute = AttributeParser.Find(symbol, NetPubTypes.RetryAttribute);
        if (attribute is null)
        {
            return null;
        }

        return new RetryPolicyModel(
            AttributeParser.GetConstructorInt32(attribute, 0) ?? 0,
            AttributeParser.GetNamedInt32(attribute, "InitialDelayMilliseconds")
                ?? RetryDefaults.InitialDelayMilliseconds,
            AttributeParser.GetNamedInt32(attribute, "MaxDelayMilliseconds")
                ?? RetryDefaults.MaxDelayMilliseconds);
    }

    private static bool IsValid(RetryPolicyModel retry) =>
        retry.MaxAttempts > 0 &&
        retry.InitialDelayMilliseconds >= 0 &&
        retry.MaxDelayMilliseconds >= retry.InitialDelayMilliseconds;

    /// <summary>
    /// Mirrors the defaults declared on <c>NetPub.Contracts.Messaging.RetryAttribute</c>.
    /// </summary>
    private static class RetryDefaults
    {
        public const int InitialDelayMilliseconds = 200;

        public const int MaxDelayMilliseconds = 30_000;
    }

    private static TransportKind GetTransportKind(INamedTypeSymbol symbol, ProviderKind provider)
    {
        if (provider == ProviderKind.InMemory)
        {
            return TransportKind.Memory;
        }

        return AttributeParser.GetInt32(symbol, NetPubTypes.TransportAttribute) switch
        {
            1 => TransportKind.Topic,
            _ => TransportKind.Queue
        };
    }

    private static GenerationResult<SubscriberModel> CreateDiagnostic(
        DiagnosticDescriptor descriptor,
        INamedTypeSymbol symbol,
        TypeDeclarationSyntax declaration) =>
        GenerationResult<SubscriberModel>.FromDiagnostic(
            DeclarationParser.CreateDiagnostic(descriptor, symbol, declaration));
}